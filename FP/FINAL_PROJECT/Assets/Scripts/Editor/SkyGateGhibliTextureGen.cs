#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SkyGate.EditorTools
{
    /// <summary>
    /// Generates high-resolution semi-realistic Studio Ghibli painterly textures
    /// (meadow grass + normal map, recolored watercolor sakura/gold/autumn tree leaf atlases,
    /// flowing turquoise stream water, warm cedar wood grain, and veined ivory marble).
    /// </summary>
    public static class SkyGateGhibliTextureGen
    {
        private const string OutDir = "Assets/Art/Environment/GhibliPainted";

        public static void EnsureAllPaintedTextures()
        {
            if (!Directory.Exists(OutDir))
                Directory.CreateDirectory(OutDir);

            GeneratePainterlyMeadow(
                $"{OutDir}/TEX_Ghibli_MeadowGround.png",
                $"{OutDir}/TEX_Ghibli_MeadowNormal.png",
                512);

            GenerateWaterRipple($"{OutDir}/TEX_Ghibli_WaterRipple.png", 512);
            GenerateWoodGrain($"{OutDir}/TEX_Ghibli_WoodPlank.png", 512);
            GenerateIvoryMarble($"{OutDir}/TEX_Ghibli_MarbleGrain.png", 512);

            // Recolor Quaternius hand-painted watercolor leaf atlases into Sakura Pink, Sunlit Gold & Coral Autumn
            string srcNorm = "Assets/Art/Environment/StylizedNature/Textures/Leaves_NormalTree_C.png";
            string srcTwist = "Assets/Art/Environment/StylizedNature/Textures/Leaves_TwistedTree_C.png";

            RecolorLeafAtlas(srcNorm,  $"{OutDir}/TEX_Ghibli_SakuraLeaves.png",  Hex("#D96295"), Hex("#FFAACD"), Hex("#FFE8F2"));
            RecolorLeafAtlas(srcNorm,  $"{OutDir}/TEX_Ghibli_GoldenLeaves.png",  Hex("#C97C16"), Hex("#FFCC3B"), Hex("#FFF29C"));
            RecolorLeafAtlas(srcNorm,  $"{OutDir}/TEX_Ghibli_AutumnLeaves.png",  Hex("#B33A22"), Hex("#F4743B"), Hex("#FFC078"));

            RecolorLeafAtlas(srcTwist, $"{OutDir}/TEX_Ghibli_SakuraTwisted.png", Hex("#D96295"), Hex("#FFAACD"), Hex("#FFE8F2"));
            RecolorLeafAtlas(srcTwist, $"{OutDir}/TEX_Ghibli_GoldenTwisted.png", Hex("#C97C16"), Hex("#FFCC3B"), Hex("#FFF29C"));
            RecolorLeafAtlas(srcTwist, $"{OutDir}/TEX_Ghibli_AutumnTwisted.png", Hex("#B33A22"), Hex("#F4743B"), Hex("#FFC078"));
            RecolorLeafAtlas(srcTwist, $"{OutDir}/TEX_Ghibli_GreenTwisted.png",  Hex("#2F702B"), Hex("#64BA3E"), Hex("#B4EE68"));

            GenerateSkyMagePaletteTexture($"{OutDir}/TEX_SkyMage_Ghibli.png", 512);

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_MeadowGround.png", false, false);
            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_MeadowNormal.png", true, false);
            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_WaterRipple.png", false, false);
            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_WoodPlank.png", false, false);
            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_MarbleGrain.png", false, false);
            ConfigureTextureImport($"{OutDir}/TEX_SkyMage_Ghibli.png", false, false);

            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_SakuraLeaves.png", false, true);
            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_GoldenLeaves.png", false, true);
            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_AutumnLeaves.png", false, true);
            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_SakuraTwisted.png", false, true);
            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_GoldenTwisted.png", false, true);
            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_AutumnTwisted.png", false, true);
            ConfigureTextureImport($"{OutDir}/TEX_Ghibli_GreenTwisted.png", false, true);
        }

        private static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out Color c) ? c : Color.white;

        private static float TileableFbm(float u, float v, float scale, int octaves, float seed)
        {
            // Seamless periodic noise using 4-corner toroidal sampling approximation
            float sum = 0f;
            float amp = 0.5f;
            float freq = scale;
            float norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                float x = u * freq;
                float y = v * freq;
                float n00 = Mathf.PerlinNoise(x + seed, y + seed);
                float n10 = Mathf.PerlinNoise(x - freq + seed, y + seed);
                float n01 = Mathf.PerlinNoise(x + seed, y - freq + seed);
                float n11 = Mathf.PerlinNoise(x - freq + seed, y - freq + seed);
                float bx = u;
                float by = v;
                float nx0 = Mathf.Lerp(n00, n10, bx);
                float nx1 = Mathf.Lerp(n01, n11, bx);
                sum += Mathf.Lerp(nx0, nx1, by) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2f;
                seed += 19.37f;
            }
            return sum / Mathf.Max(0.001f, norm);
        }

        private static void GeneratePainterlyMeadow(string albedoPath, string normalPath, int size)
        {
            Color[] pixels = new Color[size * size];
            float[,] height = new float[size, size];

            Color deepMoss   = Hex("#2F6B28");
            Color richMeadow = Hex("#4E9634");
            Color sunlitLime = Hex("#7FC446");
            Color warmClover = Hex("#B2DE58");
            Color shadowFern = Hex("#265722");

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float macro = TileableFbm(u, v, 3f, 4, 11.2f);
                    float dapple = TileableFbm(u + macro * 0.06f, v - macro * 0.05f, 8f, 3, 47.5f);
                    float fine = TileableFbm(u * 1.3f, v * 0.8f, 24f, 2, 91.1f);

                    float h = macro * 0.45f + dapple * 0.35f + fine * 0.20f;
                    height[x, y] = h;

                    Color c = Color.Lerp(deepMoss, richMeadow, Mathf.SmoothStep(0.26f, 0.58f, macro));
                    c = Color.Lerp(c, sunlitLime, Mathf.SmoothStep(0.38f, 0.78f, dapple));
                    c = Color.Lerp(c, warmClover, Mathf.SmoothStep(0.58f, 0.88f, fine) * 0.65f);
                    if (macro < 0.38f)
                        c = Color.Lerp(c, shadowFern, (0.38f - macro) * 1.45f);

                    pixels[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            // Stamp 1,900 soft seamless Studio Ghibli gouache grass brushstrokes (creamy painterly flow, not speckled)
            System.Random rng = new System.Random(198804);
            Color[] strokePalette = {
                Hex("#3C7D2E"), Hex("#4E9636"), Hex("#64AE3E"),
                Hex("#88CA4C"), Hex("#AAD958"), Hex("#58A23A")
            };
            for (int s = 0; s < 1900; s++)
            {
                float cx = (float)(rng.NextDouble() * size);
                float cy = (float)(rng.NextDouble() * size);
                float angle = (float)((rng.NextDouble() - 0.5) * 0.95 + 1.15);
                float len = 10f + (float)rng.NextDouble() * 18f;
                float halfW = 1.8f + (float)rng.NextDouble() * 2.4f;
                Color sc = strokePalette[rng.Next(strokePalette.Length)];
                float alpha = 0.14f + (float)rng.NextDouble() * 0.18f;
                float hDelta = (sc.g > 0.62f) ? 0.08f : -0.06f;

                float dx = Mathf.Cos(angle);
                float dy = Mathf.Sin(angle);
                int steps = Mathf.CeilToInt(len);
                for (int k = 0; k <= steps; k++)
                {
                    float t = k / (float)steps;
                    float taper = Mathf.Sin(t * Mathf.PI);
                    float px = cx + dx * (t - 0.5f) * len;
                    float py = cy + dy * (t - 0.5f) * len;
                    int r = Mathf.Max(1, Mathf.CeilToInt(halfW * taper));
                    for (int oy = -r; oy <= r; oy++)
                    {
                        for (int ox = -r; ox <= r; ox++)
                        {
                            if (ox * ox + oy * oy > r * r) continue;
                            int ix = ((Mathf.RoundToInt(px) + ox) % size + size) % size;
                            int iy = ((Mathf.RoundToInt(py) + oy) % size + size) % size;
                            int idx = iy * size + ix;
                            pixels[idx] = Color.Lerp(pixels[idx], sc, alpha * taper);
                            height[ix, iy] = Mathf.Clamp01(height[ix, iy] + hDelta * taper * 0.55f);
                        }
                    }
                }
            }

            // Stamp 130 tiny painted wildflower flecks (cream, sunlit gold, soft pink) embedded in the meadow
            Color[] fleckPalette = { Hex("#FFFBE0"), Hex("#FFE46B"), Hex("#FFB4D4"), Hex("#E2C8FF") };
            for (int f = 0; f < 130; f++)
            {
                int fx = rng.Next(size);
                int fy = rng.Next(size);
                Color fc = fleckPalette[f % fleckPalette.Length];
                for (int oy = -1; oy <= 1; oy++)
                {
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        if (Mathf.Abs(ox) + Mathf.Abs(oy) > 1) continue;
                        int ix = (fx + ox + size) % size;
                        int iy = (fy + oy + size) % size;
                        pixels[iy * size + ix] = Color.Lerp(pixels[iy * size + ix], fc, (ox == 0 && oy == 0) ? 0.78f : 0.42f);
                        height[ix, iy] = Mathf.Clamp01(height[ix, iy] + 0.12f);
                    }
                }
            }

            Texture2D albedo = new Texture2D(size, size, TextureFormat.RGBA32, false);
            albedo.SetPixels(pixels);
            albedo.Apply();
            File.WriteAllBytes(albedoPath, albedo.EncodeToPNG());
            Object.DestroyImmediate(albedo);

            // Build crisp painterly normal map from meadow heightfield
            Texture2D normal = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float strength = 5.4f;
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;
                    float gx = (height[xp, y] - height[xm, y]) * strength;
                    float gy = (height[x, yp] - height[x, ym]) * strength;
                    Vector3 n = new Vector3(-gx, -gy, 1f).normalized;
                    normal.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }
            normal.Apply();
            File.WriteAllBytes(normalPath, normal.EncodeToPNG());
            Object.DestroyImmediate(normal);
        }

        private static void GenerateWaterRipple(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color deepAqua = Hex("#1F9AB8");
            Color midTurq  = Hex("#42C7DB");
            Color foam     = Hex("#E8FBFF");

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float flow = TileableFbm(u, v, 6f, 3, 23.4f);
                    float wave = Mathf.Sin((u * 12f + flow * 3.5f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float caustic = TileableFbm(u + flow * 0.1f, v, 14f, 2, 77.8f);

                    Color c = Color.Lerp(deepAqua, midTurq, flow);
                    float streak = Mathf.SmoothStep(0.68f, 0.90f, caustic * 0.65f + wave * 0.35f);
                    c = Color.Lerp(c, foam, streak * 0.72f);
                    tex.SetPixel(x, y, new Color(c.r, c.g, c.b, 0.88f));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateWoodGrain(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color darkWood = Hex("#7A4A24");
            Color midCedar = Hex("#A96E3B");
            Color warmLight = Hex("#C98E56");

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float grain = TileableFbm(u * 0.35f, v * 2.5f, 10f, 3, 5.1f);
                    float rings = Mathf.Sin((v * 22f + grain * 4.2f) * Mathf.PI) * 0.5f + 0.5f;
                    Color c = Color.Lerp(darkWood, midCedar, grain);
                    c = Color.Lerp(c, warmLight, rings * 0.35f);
                    // Subtle plank seam lines
                    float plank = (v * 6f) % 1f;
                    if (plank < 0.03f || plank > 0.97f) c *= 0.65f;
                    tex.SetPixel(x, y, new Color(c.r, c.g, c.b, 1f));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateIvoryMarble(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color baseIvory = Hex("#F5EFE2");
            Color warmVein  = Hex("#D8CEBC");
            Color sunlit    = Hex("#FFFDF8");

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float n = TileableFbm(u, v, 5f, 4, 31.7f);
                    float vein = Mathf.Abs(Mathf.Sin((u * 4f + v * 3f + n * 3.8f) * Mathf.PI));
                    Color c = Color.Lerp(warmVein, baseIvory, Mathf.SmoothStep(0.05f, 0.35f, vein));
                    c = Color.Lerp(c, sunlit, Mathf.SmoothStep(0.65f, 0.95f, n) * 0.55f);
                    tex.SetPixel(x, y, new Color(c.r, c.g, c.b, 1f));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void RecolorLeafAtlas(string sourceAssetPath, string outPath, Color shadowCol, Color midCol, Color tipCol)
        {
            if (!File.Exists(sourceAssetPath)) return;
            byte[] raw = File.ReadAllBytes(sourceAssetPath);
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(raw))
            {
                Object.DestroyImmediate(src);
                return;
            }

            Color[] pixels = src.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color p = pixels[i];
                if (p.a < 0.02f)
                {
                    // Bleed midCol into transparent pixels to prevent dark halo fringes on mipmaps
                    pixels[i] = new Color(midCol.r, midCol.g, midCol.b, 0f);
                    continue;
                }
                // Extract organic watercolor luminance from the original green leaf painting
                float lum = Mathf.Clamp01((p.r * 0.25f + p.g * 0.65f + p.b * 0.10f) * 1.45f);
                Color mapped = lum < 0.52f
                    ? Color.Lerp(shadowCol, midCol, lum / 0.52f)
                    : Color.Lerp(midCol, tipCol, (lum - 0.52f) / 0.48f);
                pixels[i] = new Color(mapped.r, mapped.g, mapped.b, p.a);
            }

            Texture2D dst = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            dst.SetPixels(pixels);
            dst.Apply();
            File.WriteAllBytes(outPath, dst.EncodeToPNG());
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(dst);
        }

        /// <summary>
        /// Generates a Studio Ghibli Sky Mage 8x4 gradient palette texture tailored to KayKit Adventurers Mage.fbx UVs:
        /// Turquoise-Teal Sky Cloak & Hat, Cream-Ivory Tunic, Sunlit Gold Trim & Belt, Warm Chestnut Hair & Boots,
        /// Polished Ivory Wind Staff & Glowing Sky-Cyan Crystal Orb!
        /// </summary>
        private static void GenerateSkyMagePaletteTexture(string outPath, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int cellW = size / 8;
            int cellH = size / 4;

            // Define (topColor, bottomColor) for each cell [rowFromTop 0..3, col 0..7]
            Color[,] topC = new Color[4, 8];
            Color[,] botC = new Color[4, 8];

            // Default clean pastel neutral fallback
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 8; c++)
                {
                    topC[r, c] = Hex("#E8DFCF");
                    botC[r, c] = Hex("#C6B89E");
                }

            // Row 0 (Top): Skin, Chestnut Hair, Eyes, Gold Trim, Cream Sleeves, Gold Hat Band/Belt, Brown Leather, Slate
            topC[0, 0] = Hex("#FFE6D2"); botC[0, 0] = Hex("#F2B892"); // (r0,c0) Soft Peach Face Skin
            topC[0, 1] = Hex("#AA6D44"); botC[0, 1] = Hex("#6B3D20"); // (r0,c1) Warm Chestnut-Brown Hair
            topC[0, 2] = Hex("#2B233D"); botC[0, 2] = Hex("#161124"); // (r0,c2) Expressive Dark Indigo-Ink Eyes
            topC[0, 3] = Hex("#FFE680"); botC[0, 3] = Hex("#DC9C20"); // (r0,c3) Radiant Sunlit Gold Trim & Hat Buckle
            topC[0, 4] = Hex("#FFF8E8"); botC[0, 4] = Hex("#E5D3AD"); // (r0,c4) Soft Cream Tunic Sleeves
            topC[0, 5] = Hex("#FFD862"); botC[0, 5] = Hex("#C98820"); // (r0,c5) Warm Gold Hat Band & Belt
            topC[0, 6] = Hex("#A86A42"); botC[0, 6] = Hex("#6E3E22"); // (r0,c6) Warm Leather Accent
            topC[0, 7] = Hex("#7A6A5C"); botC[0, 7] = Hex("#52453A"); // (r0,c7) Neutral Shadow

            // Row 1: Cream Tunic, Turquoise Hat, Turquoise Flowing Cloak, Gold Staff Collar, Slate, Ivory Staff Shaft, Brown, Turquoise Skirt Hem
            topC[1, 0] = Hex("#FDF5E2"); botC[1, 0] = Hex("#E0CCA4"); // (r1,c0) Cream-Ivory Adventurer Tunic
            topC[1, 1] = Hex("#3EDAD0"); botC[1, 1] = Hex("#1D9094"); // (r1,c1) Vibrant Turquoise-Teal Sky Mage Hat
            topC[1, 2] = Hex("#32CFC6"); botC[1, 2] = Hex("#187E86"); // (r1,c2) Flowing Turquoise-Teal Sky Cloak (Mage_Cape)
            topC[1, 3] = Hex("#FFE47A"); botC[1, 3] = Hex("#D69620"); // (r1,c3) Gold Staff Collar & Book Clasp
            topC[1, 4] = Hex("#4E656B"); botC[1, 4] = Hex("#33454A"); // (r1,c4) Shadow Accent
            topC[1, 5] = Hex("#FAF6EC"); botC[1, 5] = Hex("#D8CEBC"); // (r1,c5) Polished Ivory-White Wind Staff Shaft
            topC[1, 6] = Hex("#9E7A5B"); botC[1, 6] = Hex("#6D4E35"); // (r1,c6) Warm Wood Accent
            topC[1, 7] = Hex("#28B5AF"); botC[1, 7] = Hex("#156B72"); // (r1,c7) Turquoise-Teal Skirt Hem & Mantle Trim

            // Row 2: Book Pages, Teal Cover, Leather Satchel/Grip, Adventure Boots, Silver, Silver, Glowing Cyan Staff Orb, Peach Hands
            topC[2, 0] = Hex("#FFFDF6"); botC[2, 0] = Hex("#E2D8C4"); // (r2,c0) Cream Parchment
            topC[2, 1] = Hex("#36C9C0"); botC[2, 1] = Hex("#1B7D82"); // (r2,c1) Turquoise Book Cover
            topC[2, 2] = Hex("#C6894D"); botC[2, 2] = Hex("#875428"); // (r2,c2) Warm Leather Satchel & Staff Grip
            topC[2, 3] = Hex("#A8683C"); botC[2, 3] = Hex("#6B3C1E"); // (r2,c3) Chestnut-Brown Adventure Boots
            topC[2, 4] = Hex("#D8D2C6"); botC[2, 4] = Hex("#ABA394"); // (r2,c4) Soft Ivory Stone
            topC[2, 5] = Hex("#D8D2C6"); botC[2, 5] = Hex("#ABA394"); // (r2,c5) Soft Ivory Stone
            topC[2, 6] = Hex("#D8FFFF"); botC[2, 6] = Hex("#2CE6FF"); // (r2,c6) Luminous Sky-Cyan Wind Crystal Staff Orb
            topC[2, 7] = Hex("#FFE6D2"); botC[2, 7] = Hex("#F2B892"); // (r2,c7) Soft Peach Hands

            // Row 3 (Bottom accents)
            topC[3, 0] = Hex("#FFE278"); botC[3, 0] = Hex("#E29E26");
            topC[3, 1] = Hex("#D88542"); botC[3, 1] = Hex("#8F4E20");
            topC[3, 2] = Hex("#FFE074"); botC[3, 2] = Hex("#C98C26");
            topC[3, 3] = Hex("#5EB4C8"); botC[3, 3] = Hex("#2F758C");
            topC[3, 4] = Hex("#FF8E72"); botC[3, 4] = Hex("#D44E42");
            topC[3, 5] = Hex("#F2D9AA"); botC[3, 5] = Hex("#C4A16D");
            topC[3, 6] = Hex("#FFD8C2"); botC[3, 6] = Hex("#F09880");
            topC[3, 7] = Hex("#FFE4D0"); botC[3, 7] = Hex("#E5B298");

            for (int y = 0; y < size; y++)
            {
                int rowFromTop = Mathf.Clamp(3 - (y / cellH), 0, 3);
                float localV = (y % cellH) / (float)cellH; // 0 = bottom of cell, 1 = top of cell
                for (int x = 0; x < size; x++)
                {
                    int col = Mathf.Clamp(x / cellW, 0, 7);
                    float localU = (x % cellW) / (float)cellW;
                    // Smooth vertical painterly gradient + subtle soft highlight rim on right edge (matches KayKit UV style)
                    Color c = Color.Lerp(botC[rowFromTop, col], topC[rowFromTop, col], Mathf.SmoothStep(0f, 1f, localV));
                    if (localU > 0.84f && localU < 0.96f && localV > 0.12f && localV < 0.90f)
                        c = Color.Lerp(c, Color.white, 0.14f);
                    tex.SetPixel(x, y, new Color(c.r, c.g, c.b, 1f));
                }
            }
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureTextureImport(string assetPath, bool isNormalMap, bool hasAlpha)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            bool changed = false;
            if (isNormalMap && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                changed = true;
            }
            if (hasAlpha && !ti.alphaIsTransparency)
            {
                ti.alphaIsTransparency = true;
                changed = true;
            }
            if (ti.wrapMode != TextureWrapMode.Repeat && !hasAlpha)
            {
                ti.wrapMode = TextureWrapMode.Repeat;
                changed = true;
            }
            if (ti.maxTextureSize < 1024)
            {
                ti.maxTextureSize = 1024;
                changed = true;
            }
            if (changed) ti.SaveAndReimport();
        }
    }
}
#endif
