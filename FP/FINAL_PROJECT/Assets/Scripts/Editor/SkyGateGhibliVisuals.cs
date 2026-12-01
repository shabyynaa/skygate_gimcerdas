#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SkyGate.Core;
using SkyGate.World;

namespace SkyGate.EditorTools
{
    /// <summary>
    /// Cozy Studio Ghibli Sky Garden environment & stylized character prefab visual builders
    /// (100% dungeon-free: sakura & golden trees, ivory-gold floral arches, warm timber bridges,
    /// Sky Mage hero, Crystal Slime, Storm Cloud Wisp, Gale Bird, Blossom Golem, Celestial Zephyr Boss).
    /// </summary>
    public static class SkyGateGhibliVisuals
    {
        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }

        private static int GetObstacleLayer()
        {
            int layer = LayerMask.NameToLayer("Obstacle");
            return layer >= 0 ? layer : 0;
        }

        private static Material MakeMat(string assetPath, Shader shader, Color color, float smoothness, Texture2D tex = null, Color? emission = null, float metallic = 0f, bool alphaClip = false)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (shader != null)
            {
                mat.shader = shader;
            }

            mat.color = color;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.mainTexture = tex;
            mat.SetTexture("_BaseMap", tex);
            if (alphaClip)
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.35f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetFloat("_Cull", 0f);
            }
            else
            {
                mat.SetFloat("_AlphaClip", 0f);
                mat.DisableKeyword("_ALPHATEST_ON");
            }
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
            }

            if (color.a < 0.99f && !alphaClip)
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = 3000;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void RegisterGhibliMaterials(Dictionary<string, Material> dict, Shader urpLit)
        {
            // Generate all hand-painted Studio Ghibli textures (meadow + normal, water ripples, wood grain, marble, sakura/gold/autumn leaf atlases)
            SkyGateGhibliTextureGen.EnsureAllPaintedTextures();

            const string dir = "Assets/Art/Environment/GhibliPainted";
            Texture2D meadowTex    = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_MeadowGround.png");
            Texture2D meadowNorm   = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_MeadowNormal.png");
            Texture2D waterTex     = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_WaterRipple.png");
            Texture2D woodTex      = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_WoodPlank.png");
            Texture2D marbleTex    = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_MarbleGrain.png");
            Texture2D sakuraTex    = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_SakuraLeaves.png");
            Texture2D goldenTex    = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_GoldenLeaves.png");
            Texture2D autumnTex    = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_AutumnLeaves.png");
            Texture2D sakuraTwTex  = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_SakuraTwisted.png");
            Texture2D goldenTwTex  = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_GoldenTwisted.png");
            Texture2D autumnTwTex  = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_AutumnTwisted.png");

            Texture2D barkTwistTex  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/StylizedNature/Textures/Bark_TwistedTree.png");
            Texture2D barkTwistNorm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/StylizedNature/Textures/Bark_TwistedTree_Normal.png");
            Texture2D greenTwTex    = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_Ghibli_GreenTwisted.png");

            // Semi-Realistic Studio Ghibli Painterly Ground + Normal Map (6.8x6.8 tiling — soft gouache brushstrokes!)
            Material meadowMat = MakeMat("Assets/Materials/MAT_Ghibli_MeadowBase.mat", urpLit, Color.white, 0.08f, meadowTex);
            meadowMat.mainTextureScale = new Vector2(6.8f, 6.8f);
            meadowMat.SetTextureScale("_BaseMap", new Vector2(6.8f, 6.8f));
            if (meadowNorm != null)
            {
                meadowMat.EnableKeyword("_NORMALMAP");
                meadowMat.SetTexture("_BumpMap", meadowNorm);
                meadowMat.SetTextureScale("_BumpMap", new Vector2(6.8f, 6.8f));
                meadowMat.SetFloat("_BumpScale", 0.85f);
            }
            EditorUtility.SetDirty(meadowMat);
            dict["MeadowBase"] = meadowMat;

            dict["NatureLeavesTwisted"] = MakeMat("Assets/Materials/MAT_Nature_Leaves_TwistedGreen.mat", urpLit, Color.white, 0.10f, greenTwTex, null, 0f, true);

            dict["MeadowSunlit"]    = MakeMat("Assets/Materials/MAT_Ghibli_MeadowSunlit.mat", urpLit, Hex("#8AD056"), 0.08f, meadowTex);
            dict["GrassBladeLight"] = MakeMat("Assets/Materials/MAT_Ghibli_GrassBladeLight.mat", urpLit, Hex("#88CE50"), 0.10f);
            dict["GrassBladeRich"]  = MakeMat("Assets/Materials/MAT_Ghibli_GrassBladeRich.mat", urpLit, Hex("#4C9B36"), 0.10f);
            dict["SteppingCream"]   = MakeMat("Assets/Materials/MAT_Ghibli_SteppingCream.mat", urpLit, Hex("#EFE5CE"), 0.18f, marbleTex);
            dict["FlowerPink"]      = MakeMat("Assets/Materials/MAT_Ghibli_FlowerPink.mat", urpLit, Hex("#FF94C2"), 0.15f, null, Hex("#FF78B4") * 0.12f);
            dict["FlowerWhite"]     = MakeMat("Assets/Materials/MAT_Ghibli_FlowerWhite.mat", urpLit, Hex("#FFFDF2"), 0.15f, null, Hex("#FFF8DC") * 0.12f);
            dict["FlowerYellow"]    = MakeMat("Assets/Materials/MAT_Ghibli_FlowerYellow.mat", urpLit, Hex("#FFE156"), 0.16f, null, Hex("#FFD036") * 0.14f);
            dict["FlowerLavender"]  = MakeMat("Assets/Materials/MAT_Ghibli_FlowerLavender.mat", urpLit, Hex("#C79BFF"), 0.15f, null, Hex("#B47EFF") * 0.12f);
            dict["TreeTrunkDark"]   = MakeMat("Assets/Materials/MAT_Ghibli_TreeTrunkDark.mat", urpLit, Color.white, 0.14f, barkTwistTex);
            if (barkTwistNorm != null)
            {
                dict["TreeTrunkDark"].EnableKeyword("_NORMALMAP");
                dict["TreeTrunkDark"].SetTexture("_BumpMap", barkTwistNorm);
                dict["TreeTrunkDark"].SetFloat("_BumpScale", 0.85f);
                EditorUtility.SetDirty(dict["TreeTrunkDark"]);
            }

            // Hand-Painted Watercolor Tree Canopies (Real Alpha-Cutout Double-Sided Leaf Clusters!)
            dict["SakuraLeaves"]   = MakeMat("Assets/Materials/MAT_Ghibli_SakuraLeaves.mat", urpLit, Color.white, 0.12f, sakuraTex,   Hex("#FF9AC4") * 0.14f, 0f, true);
            dict["GoldenLeaves"]   = MakeMat("Assets/Materials/MAT_Ghibli_GoldenLeaves.mat", urpLit, Color.white, 0.14f, goldenTex,   Hex("#FFB703") * 0.16f, 0f, true);
            dict["AutumnLeaves"]   = MakeMat("Assets/Materials/MAT_Ghibli_AutumnLeaves.mat", urpLit, Color.white, 0.12f, autumnTex,   Hex("#FF6B35") * 0.12f, 0f, true);
            dict["SakuraTwisted"]  = MakeMat("Assets/Materials/MAT_Ghibli_SakuraTwisted.mat", urpLit, Color.white, 0.12f, sakuraTwTex, Hex("#FF9AC4") * 0.14f, 0f, true);
            dict["GoldenTwisted"]  = MakeMat("Assets/Materials/MAT_Ghibli_GoldenTwisted.mat", urpLit, Color.white, 0.14f, goldenTwTex, Hex("#FFB703") * 0.16f, 0f, true);
            dict["AutumnTwisted"]  = MakeMat("Assets/Materials/MAT_Ghibli_AutumnTwisted.mat", urpLit, Color.white, 0.12f, autumnTwTex, Hex("#FF6B35") * 0.12f, 0f, true);

            // Textured Marble, Warm Cedar Wood & Flowing Rippled Water
            dict["IvoryMarble"] = MakeMat("Assets/Materials/MAT_Ghibli_IvoryMarble.mat", urpLit, Color.white, 0.30f, marbleTex);
            dict["WarmTimber"]  = MakeMat("Assets/Materials/MAT_Ghibli_WarmTimber.mat", urpLit, Color.white, 0.20f, woodTex);
            dict["DarkTimber"]  = MakeMat("Assets/Materials/MAT_Ghibli_DarkTimber.mat", urpLit, Hex("#A8866C"), 0.16f, woodTex);
            dict["GardenLantern"] = MakeMat("Assets/Materials/MAT_Ghibli_LanternGlow.mat", urpLit, Hex("#FFE082"), 0.65f, null, Hex("#FFB703") * 1.65f);
            dict["SakuraPetalSolid"] = MakeMat("Assets/Materials/MAT_Ghibli_SakuraSolid.mat", urpLit, Hex("#FFA3CB"), 0.18f, null, Hex("#FF85BA") * 0.18f);
            dict["IvyGreen"] = MakeMat("Assets/Materials/MAT_Ghibli_IvyGreen.mat", urpLit, Hex("#4BB84E"), 0.14f);

            Material pondMat = MakeMat("Assets/Materials/MAT_Ghibli_PondAzure.mat", urpLit, new Color(0.85f, 0.98f, 1.0f, 0.88f), 0.86f, waterTex, Hex("#38D6E8") * 0.35f);
            pondMat.mainTextureScale = new Vector2(2.2f, 2.2f);
            pondMat.SetTextureScale("_BaseMap", new Vector2(2.2f, 2.2f));
            EditorUtility.SetDirty(pondMat);
            dict["PondAzure"] = pondMat;

            dict["AmberCrystal"] = MakeMat("Assets/Materials/MAT_Ghibli_AmberCrystal.mat", urpLit, Hex("#FFA630"), 0.80f, null, Hex("#FF8C1A") * 0.95f);

            // Also upgrade Waterfall to use the rippling water texture!
            if (dict.TryGetValue("Waterfall", out Material wfMat) && wfMat != null && waterTex != null)
            {
                wfMat.mainTexture = waterTex;
                wfMat.SetTexture("_BaseMap", waterTex);
                wfMat.mainTextureScale = new Vector2(1.5f, 2.5f);
                wfMat.SetTextureScale("_BaseMap", new Vector2(1.5f, 2.5f));
                EditorUtility.SetDirty(wfMat);
            }

            // Neutral Mystic Portal Curtains (NO Safe/Risk color spoiler!)
            dict["PortalAqua"] = MakeMat("Assets/Materials/MAT_Ghibli_PortalAqua.mat", urpLit, new Color(0.36f, 0.90f, 0.88f, 0.68f), 0.55f, null, Hex("#4CE8E0") * 0.85f);
            dict["PortalBlossom"] = MakeMat("Assets/Materials/MAT_Ghibli_PortalBlossom.mat", urpLit, new Color(0.98f, 0.72f, 0.48f, 0.68f), 0.55f, null, Hex("#FFB366") * 0.85f);

            // Stylized Character Palette (Sky Mage + Elemental Sky Creatures + Celestial Zephyr)
            Texture2D skyMageTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/TEX_SkyMage_Ghibli.png");
            dict["SkyMagePalette"] = MakeMat("Assets/Materials/MAT_Char_SkyMagePalette.mat", urpLit, Color.white, 0.24f, skyMageTex);
            dict["TealCloak"] = MakeMat("Assets/Materials/MAT_Char_TealCloak.mat", urpLit, Hex("#2BB5B0"), 0.22f);
            dict["CreamTunic"] = MakeMat("Assets/Materials/MAT_Char_CreamTunic.mat", urpLit, Hex("#FAF2DE"), 0.18f);
            dict["ChestnutHair"] = MakeMat("Assets/Materials/MAT_Char_ChestnutHair.mat", urpLit, Hex("#7D4F32"), 0.22f);
            dict["SkinPeach"] = MakeMat("Assets/Materials/MAT_Char_SkinPeach.mat", urpLit, Hex("#FFE0C4"), 0.18f);
            dict["DarkEye"] = MakeMat("Assets/Materials/MAT_Char_DarkEye.mat", urpLit, Hex("#1E1B2E"), 0.75f);
            dict["BlushPink"] = MakeMat("Assets/Materials/MAT_Char_BlushPink.mat", urpLit, Hex("#FF9BB5"), 0.20f);
            dict["StaffCrystal"] = MakeMat("Assets/Materials/MAT_Char_StaffCrystal.mat", urpLit, Hex("#5CF2FF"), 0.85f, null, Hex("#3CE8FF") * 1.35f);

            dict["SlimeAmethyst"] = MakeMat("Assets/Materials/MAT_Char_SlimeAmethyst.mat", urpLit, new Color(0.76f, 0.55f, 1.0f, 0.92f), 0.85f, null, Hex("#A875FF") * 0.35f);
            dict["SlimeCrystal"] = MakeMat("Assets/Materials/MAT_Char_SlimeCrystal.mat", urpLit, Hex("#8AF8FF"), 0.88f, null, Hex("#5CEBFF") * 0.95f);
            dict["CloudLavender"] = MakeMat("Assets/Materials/MAT_Char_CloudLavender.mat", urpLit, Hex("#9F9BC7"), 0.12f, null, Hex("#7B76B0") * 0.12f);
            dict["GaleTeal"] = MakeMat("Assets/Materials/MAT_Char_GaleTeal.mat", urpLit, Hex("#28C7BE"), 0.32f);
            dict["GaleCoral"] = MakeMat("Assets/Materials/MAT_Char_GaleCoral.mat", urpLit, Hex("#FF7D6E"), 0.28f);
            dict["BlossomStone"] = MakeMat("Assets/Materials/MAT_Char_BlossomStone.mat", urpLit, Hex("#D9C9A9"), 0.16f);
            dict["MossEmerald"] = MakeMat("Assets/Materials/MAT_Char_MossEmerald.mat", urpLit, Hex("#6FD142"), 0.14f);
            dict["CelestialWhite"] = MakeMat("Assets/Materials/MAT_Char_CelestialWhite.mat", urpLit, Hex("#FFFBF0"), 0.35f, null, Hex("#FFF4D2") * 0.22f);
            dict["CelestialAzure"] = MakeMat("Assets/Materials/MAT_Char_CelestialAzure.mat", urpLit, Hex("#59B8FF"), 0.45f, null, Hex("#48B5FF") * 0.55f);
        }

        private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public static GameObject InstantiateKenneyProp(string fileName, Transform parent, Vector3 localPos, Vector3 localScale, float yaw, Material primaryMat = null, Material secondaryMat = null)
        {
            string fullPath = $"Assets/Art/Environment/KenneyNature/{fileName}";
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
            if (src == null) return null;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            if (PrefabUtility.IsPartOfAnyPrefab(inst))
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (Collider c in inst.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = localScale;

            if (primaryMat != null || secondaryMat != null)
            {
                foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] sm = r.sharedMaterials;
                    Material[] updated = new Material[sm.Length];
                    for (int i = 0; i < sm.Length; i++)
                    {
                        string mn = sm[i] != null ? sm[i].name.ToLowerInvariant() : "";
                        bool isWoodOrStem = mn.Contains("wood") || mn.Contains("bark") || mn.Contains("trunk") || mn.Contains("dirt") || mn.Contains("stem") || mn.Contains("leaf") || mn.Contains("grass");
                        if (mn.Contains("flower") || mn.Contains("petal") || mn.Contains("red") || mn.Contains("yellow") || mn.Contains("purple"))
                            updated[i] = primaryMat != null ? primaryMat : sm[i];
                        else if (mn.Contains("wood") || mn.Contains("bark") || mn.Contains("trunk"))
                            updated[i] = secondaryMat != null ? secondaryMat : (primaryMat ?? sm[i]);
                        else if (isWoodOrStem && secondaryMat != null)
                            updated[i] = secondaryMat;
                        else
                            updated[i] = primaryMat != null ? primaryMat : sm[i];
                    }
                    r.sharedMaterials = updated;
                }
            }
            return inst;
        }

        public static GameObject InstantiateStylizedNature(string fileName, Transform parent, Vector3 localPos, Vector3 localScale, float yaw, Dictionary<string, Material> mats, Material leafOverride = null, Material barkOverride = null)
        {
            string fullPath = $"Assets/Art/Environment/StylizedNature/FBX/{fileName}";
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
            if (src == null) return null;

            // Wrap in a pivot so Blender's native root transform (scale 100, rot -90 X) is preserved!
            GameObject pivot = new GameObject(System.IO.Path.GetFileNameWithoutExtension(fileName));
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = localPos;
            pivot.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            pivot.transform.localScale = localScale;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            if (PrefabUtility.IsPartOfAnyPrefab(inst))
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (Collider c in inst.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(c);

            // Preserve inst's native Blender localRotation (-90,0,0) and localScale (100,100,100)!
            Vector3 nativeScale = inst.transform.localScale;
            Quaternion nativeRot = inst.transform.localRotation;
            inst.transform.SetParent(pivot.transform, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = nativeRot;
            inst.transform.localScale = nativeScale;

            foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
            {
                Material[] sm = r.sharedMaterials;
                Material[] updated = new Material[sm.Length];
                for (int i = 0; i < sm.Length; i++)
                {
                    string mn = sm[i] != null ? sm[i].name.ToLowerInvariant() : "";
                    if (mn.Contains("bark") || mn.Contains("trunk") || mn.Contains("wood"))
                        updated[i] = barkOverride != null ? barkOverride : (mats.ContainsKey("NatureBark") ? mats["NatureBark"] : sm[i]);
                    else if (mn.Contains("flower"))
                        updated[i] = mats.ContainsKey("NatureFlowers") ? mats["NatureFlowers"] : sm[i];
                    else if (mn.Contains("grass") || mn.Contains("stem"))
                        updated[i] = mats.ContainsKey("NatureGrass") ? mats["NatureGrass"] : sm[i];
                    else if (mn.Contains("path"))
                        updated[i] = mats.ContainsKey("NaturePathRocks") ? mats["NaturePathRocks"] : sm[i];
                    else if (mn.Contains("rock"))
                        updated[i] = leafOverride != null ? leafOverride : (mats.ContainsKey("NatureRockMossy") ? mats["NatureRockMossy"] : sm[i]);
                    else if (leafOverride != null)
                        updated[i] = leafOverride;
                    else if (mn.Contains("twisted"))
                        updated[i] = mats.ContainsKey("NatureLeavesTwisted") ? mats["NatureLeavesTwisted"] : sm[i];
                    else if (mn.Contains("normaltree"))
                        updated[i] = mats.ContainsKey("NatureLeaves") ? mats["NatureLeaves"] : sm[i];
                    else if (mn.Contains("leaf") || mn.Contains("leaves") || mn.Contains("bush") || mn.Contains("fern") || mn.Contains("clover"))
                        updated[i] = mats.ContainsKey("NatureLeavesGeneric") ? mats["NatureLeavesGeneric"] : sm[i];
                    else
                        updated[i] = mats.ContainsKey("NatureGrass") ? mats["NatureGrass"] : sm[i];
                }
                r.sharedMaterials = updated;
            }
            return pivot;
        }

        public static GameObject CreateThemedTree(string fbxPath, Transform parent, Vector3 localPos, float scale, float yaw, Material barkMat, Material leafMat, Dictionary<string, Material> allMats = null)
        {
            // Semi-Realistic Branched Studio Ghibli Trees (Quaternius StylizedNature CommonTree & TwistedTree
            // with Normal-Mapped Bark & Hand-Painted Watercolor Sakura / Golden / Autumn Leaf Clusters!)
            bool useTwisted = ((Mathf.Abs(Mathf.RoundToInt(yaw)) / 30) % 2 == 1);
            string[] commonPool  = { "CommonTree_1.fbx", "CommonTree_2.fbx", "CommonTree_3.fbx", "CommonTree_4.fbx" };
            string[] twistedPool = { "TwistedTree_1.fbx", "TwistedTree_2.fbx", "TwistedTree_3.fbx", "TwistedTree_4.fbx" };
            int idx = Mathf.Abs(Mathf.RoundToInt(yaw)) % 4;
            string chosenFile = useTwisted ? twistedPool[idx] : commonPool[idx];

            Material resolvedLeaf = leafMat;
            Material resolvedBark = barkMat;
            if (useTwisted && allMats != null && leafMat != null)
            {
                string ln = leafMat.name;
                if (ln.Contains("Sakura") && allMats.ContainsKey("SakuraTwisted")) resolvedLeaf = allMats["SakuraTwisted"];
                else if (ln.Contains("Golden") && allMats.ContainsKey("GoldenTwisted")) resolvedLeaf = allMats["GoldenTwisted"];
                else if (ln.Contains("Autumn") && allMats.ContainsKey("AutumnTwisted")) resolvedLeaf = allMats["AutumnTwisted"];
                if (allMats.ContainsKey("TreeTrunkDark")) resolvedBark = allMats["TreeTrunkDark"];
            }
            else if (!useTwisted && allMats != null && allMats.ContainsKey("NatureBark"))
            {
                resolvedBark = allMats["NatureBark"];
            }

            string fullPath = $"Assets/Art/Environment/StylizedNature/FBX/{chosenFile}";
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
            if (src != null)
            {
                // TwistedTree raw height is ~16.7m vs CommonTree ~7.3m; normalize so both are majestic ~8-10m Ghibli trees!
                float normScale = useTwisted ? (scale * 0.54f) : (scale * 1.18f);
                // Compensate for IslandVisualArch horizontal scale (1.82x on 40m islands) so canopies stay natural & round
                bool insideArch = parent != null && parent.name == "IslandVisualArch";
                Vector3 pivotScale = insideArch
                    ? new Vector3(normScale * 0.62f, normScale * 1.05f, normScale * 0.62f)
                    : Vector3.one * normScale;

                GameObject pivot = new GameObject("GhibliPainterlyTree");
                pivot.layer = GetObstacleLayer();
                pivot.transform.SetParent(parent, false);
                pivot.transform.localPosition = localPos;
                pivot.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                pivot.transform.localScale = pivotScale;

                // Solid trunk collider so the player & projectiles cannot walk/clip through trees (canopy stays open overhead)
                CapsuleCollider trunkCol = pivot.AddComponent<CapsuleCollider>();
                trunkCol.direction = 1; // Y-axis
                trunkCol.radius = useTwisted ? 0.72f : 0.42f;
                trunkCol.height = useTwisted ? 7.2f : 4.8f;
                trunkCol.center = new Vector3(0f, trunkCol.height * 0.5f, 0f);

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                if (PrefabUtility.IsPartOfAnyPrefab(inst))
                    PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (Collider c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);

                // Preserve inst's native Blender (-90,0,0) & (100,100,100) transform!
                Vector3 nativeScale = inst.transform.localScale;
                Quaternion nativeRot = inst.transform.localRotation;
                inst.transform.SetParent(pivot.transform, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = nativeRot;
                inst.transform.localScale = nativeScale;

                foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] sm = r.sharedMaterials;
                    Material[] updated = new Material[sm.Length];
                    for (int i = 0; i < sm.Length; i++)
                    {
                        string mn = sm[i] != null ? sm[i].name.ToLowerInvariant() : "";
                        bool isBark = mn.Contains("bark") || mn.Contains("trunk") || mn.Contains("wood");
                        updated[i] = isBark ? resolvedBark : resolvedLeaf;
                    }
                    r.sharedMaterials = updated;
                }
                return pivot;
            }

            // Fallback
            GameObject tree = new GameObject("GhibliBlossomTree");
            tree.transform.SetParent(parent, false);
            tree.transform.localPosition = localPos;
            tree.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            tree.transform.localScale = Vector3.one * scale;
            Part(PrimitiveType.Cylinder, "TrunkBase", tree.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.68f, 1.45f, 0.68f), resolvedBark);
            Part(PrimitiveType.Sphere, "CanopyCenter", tree.transform, new Vector3(0f, 3.85f, 0f), new Vector3(2.85f, 2.15f, 2.85f), resolvedLeaf);
            return tree;
        }

        /// <summary>
        /// Carpets an IslandVisualArch with a Semi-Realistic Studio Ghibli Painterly Meadow:
        /// textured mossy stepping stones, flowing rippled turquoise stream with lily pads & mossy boulders,
        /// 220+ feathered multi-blade grass tufts, ferns, clovers, 110 watercolor wildflowers, 14 flowering bushes,
        /// and 6 gnarled normal-mapped Sakura Pink (left) & Golden (right) branched trees!
        /// Note: IslandVisualArch is horizontally scaled ~1.82x on 40m islands, so local X/Z scales compensate!
        /// </summary>
        public static void PopulateLushGhibliMeadow(Transform visualArch, Dictionary<string, Material> mats)
        {
            // 1. Warm textured mossy garden stepping stones (Quaternius RockPath_Round with PathRocks_Diffuse!)
            Vector3[] stepPositions = {
                new Vector3(-0.35f, 0.03f, -8.8f), new Vector3( 0.45f, 0.03f, -7.2f), new Vector3(-0.20f, 0.03f, -5.5f),
                new Vector3( 1.95f, 0.03f, -3.1f), new Vector3( 3.15f, 0.03f, -1.8f), new Vector3( 2.35f, 0.03f, -0.4f),
                new Vector3(-1.85f, 0.03f,  3.2f), new Vector3(-2.60f, 0.03f,  5.6f), new Vector3(-3.10f, 0.03f,  8.2f),
                new Vector3( 1.85f, 0.03f,  3.2f), new Vector3( 2.60f, 0.03f,  5.6f), new Vector3( 3.10f, 0.03f,  8.2f)
            };
            string[] rockPaths = { "RockPath_Round_Wide.fbx", "RockPath_Round_Small_1.fbx", "RockPath_Round_Small_2.fbx", "RockPath_Round_Small_3.fbx" };
            for (int i = 0; i < stepPositions.Length; i++)
            {
                GameObject st = InstantiateStylizedNature(
                    rockPaths[i % rockPaths.Length],
                    visualArch,
                    stepPositions[i],
                    new Vector3(0.62f, 1.45f, 0.62f),
                    i * 41f + 15f,
                    mats);
                if (st != null) st.name = $"PainterlySteppingStone_{i}";
            }

            // 2. Flowing Rippled Turquoise Garden Stream curving across right meadow edge into the waterfall!
            Vector3[] streamPts = {
                new Vector3( 6.4f, 0.025f,  4.4f),
                new Vector3( 7.6f, 0.025f,  2.8f),
                new Vector3( 8.8f, 0.025f,  1.2f),
                new Vector3(10.1f, 0.025f,  0.2f),
                new Vector3(11.1f, 0.025f,  0.0f)
            };
            for (int s = 0; s < streamPts.Length; s++)
            {
                GameObject seg = Part(PrimitiveType.Cylinder, $"MeadowStreamSeg_{s}", visualArch, streamPts[s], new Vector3(2.45f, 0.04f, 2.85f), mats["PondAzure"], new Vector3(0f, -35f + s * 10f, 0f));
                seg.AddComponent<UVWaterfallScroller>();
                if (s % 2 == 0)
                    InstantiateKenneyProp("lily_small.fbx", visualArch, streamPts[s] + new Vector3(-0.35f, 0.04f, 0.2f), new Vector3(0.85f, 1.0f, 0.85f), s * 70f, mats["GrassBladeRich"], mats["FlowerPink"]);
            }
            // Textured mossy river boulders lining the stream bank
            Vector3[] bankRocks = {
                new Vector3(5.6f, -0.06f, 4.9f), new Vector3(7.1f, -0.06f, 4.1f),
                new Vector3(6.8f, -0.06f, 1.9f), new Vector3(8.5f, -0.06f, 2.4f),
                new Vector3(9.4f, -0.06f,-0.8f), new Vector3(9.8f, -0.06f, 1.4f)
            };
            for (int r = 0; r < bankRocks.Length; r++)
            {
                string rk = (r % 2 == 0) ? "Rock_Medium_1.fbx" : "Rock_Medium_3.fbx";
                GameObject rockObj = InstantiateStylizedNature(rk, visualArch, bankRocks[r], new Vector3(0.28f, 0.42f, 0.28f), r * 55f, mats, mats["NatureRockMossy"]);
                if (rockObj != null)
                {
                    rockObj.layer = GetObstacleLayer();
                    SphereCollider rCol = rockObj.AddComponent<SphereCollider>();
                    rCol.radius = 1.30f;
                    rCol.center = new Vector3(0f, 0.72f, 0f);
                }
            }

            // 3. Dense Semi-Realistic Painterly Grass Blades, Ferns, Clovers & Watercolor Wildflowers!
            System.Random rng = new System.Random(202607);

            // 220 feathered multi-blade grass tufts (Grass_Common_Short & Grass_Common_Tall with painterly Grass.png!)
            for (int i = 0; i < 220; i++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float t = (float)rng.NextDouble();
                float radius = (i < 65) ? Mathf.Lerp(1.8f, 6.2f, t) : Mathf.Lerp(5.4f, 10.6f, t);
                float gx = Mathf.Cos(angle) * radius;
                float gz = Mathf.Sin(angle) * radius;

                if (gx > 5.4f && Mathf.Abs(gz - 1.5f) < 3.4f) continue;
                if (Mathf.Abs(gz) > 9.2f && Mathf.Abs(gx) < 5.0f) continue;
                // Keep immediate hero spawn spot uncluttered
                if (Mathf.Abs(gx) < 1.3f && Mathf.Abs(gz + 3.2f) < 1.3f) continue;

                bool tall = radius > 5.8f && (i % 2 == 0);
                string gFile = tall ? "Grass_Common_Tall.fbx" : "Grass_Common_Short.fbx";
                float hxz = radius < 5.5f ? (0.58f + (float)rng.NextDouble() * 0.28f) : (0.72f + (float)rng.NextDouble() * 0.42f);
                float hy  = radius < 5.5f ? (0.36f + (float)rng.NextDouble() * 0.16f) : (0.48f + (float)rng.NextDouble() * 0.28f);
                InstantiateStylizedNature(
                    gFile,
                    visualArch,
                    new Vector3(gx, -0.02f, gz),
                    new Vector3(hxz, hy, hxz),
                    (float)(rng.NextDouble() * 360.0),
                    mats);
            }

            // 40 lush Forest Ferns & Clover clusters framing the meadow & tree roots
            for (int i = 0; i < 40; i++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float radius = Mathf.Lerp(5.8f, 10.4f, (float)rng.NextDouble());
                float fx = Mathf.Cos(angle) * radius;
                float fz = Mathf.Sin(angle) * radius;
                if (fx > 5.4f && Mathf.Abs(fz - 1.5f) < 3.4f) continue;
                if (Mathf.Abs(fz) > 9.2f && Mathf.Abs(fx) < 5.0f) continue;

                bool isFern = (i % 2 == 0);
                string fFile = isFern ? "Fern_1.fbx" : "Clover_1.fbx";
                Vector3 fScale = isFern
                    ? new Vector3(0.09f + (float)rng.NextDouble() * 0.04f, 0.20f + (float)rng.NextDouble() * 0.09f, 0.09f + (float)rng.NextDouble() * 0.04f)
                    : new Vector3(0.55f + (float)rng.NextDouble() * 0.25f, 0.42f + (float)rng.NextDouble() * 0.20f, 0.55f + (float)rng.NextDouble() * 0.25f);
                InstantiateStylizedNature(fFile, visualArch, new Vector3(fx, -0.02f, fz), fScale, (float)(rng.NextDouble() * 360.0), mats);
            }

            // 110 hand-painted watercolor wildflower sprays (Flower_3_Group & Flower_4_Group with Flowers.png!)
            for (int i = 0; i < 110; i++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float radius = Mathf.Lerp(1.9f, 10.3f, (float)rng.NextDouble());
                float fx = Mathf.Cos(angle) * radius;
                float fz = Mathf.Sin(angle) * radius;

                if (fx > 5.4f && Mathf.Abs(fz - 1.5f) < 3.4f) continue;
                if (Mathf.Abs(fz) > 9.2f && Mathf.Abs(fx) < 4.8f) continue;

                string flFile = (i % 2 == 0) ? "Flower_3_Group.fbx" : "Flower_4_Group.fbx";
                float hxz = 0.34f + (float)rng.NextDouble() * 0.22f;
                float hy  = 0.28f + (float)rng.NextDouble() * 0.16f;
                InstantiateStylizedNature(flFile, visualArch, new Vector3(fx, -0.02f, fz), new Vector3(hxz, hy, hxz), (float)(rng.NextDouble() * 360.0), mats);
            }

            // 4. Lush Leafy Flowering Bushes hugging tree trunks & meadow borders
            Vector3[] bushSpots = {
                new Vector3(-9.4f, -0.02f,  6.2f), new Vector3(-9.8f, -0.02f,  1.8f), new Vector3(-9.2f, -0.02f, -4.2f),
                new Vector3( 9.4f, -0.02f,  6.4f), new Vector3( 9.2f, -0.02f, -4.6f), new Vector3( 6.8f, -0.02f, -8.4f),
                new Vector3(-6.8f, -0.02f, -8.4f), new Vector3(-7.4f, -0.02f,  8.6f), new Vector3( 7.4f, -0.02f,  8.6f),
                new Vector3(-8.0f, -0.02f, -1.6f), new Vector3( 8.2f, -0.02f, -2.0f), new Vector3( 0.0f, -0.02f,  9.5f),
                new Vector3(-6.4f, -0.02f,  4.8f), new Vector3( 6.2f, -0.02f,  6.2f)
            };
            for (int b = 0; b < bushSpots.Length; b++)
            {
                string bFile = (b % 3 == 0) ? "Bush_Common.fbx" : "Bush_Common_Flowers.fbx";
                float bs = 0.44f + (b % 2) * 0.16f;
                InstantiateStylizedNature(bFile, visualArch, bushSpots[b], new Vector3(bs, bs * 1.48f, bs), b * 48f, mats);
            }

            // 5. Majestic Gnarled Semi-Realistic Ghibli Trees framing the arena in player view!
            //    Blooming Watercolor SAKURA on Left, Sunlit GOLDEN on Right!
            CreateThemedTree("", visualArch, new Vector3(-8.4f, 0f,  5.6f), 1.05f,  25f, mats["NatureBark"], mats["SakuraLeaves"], mats);
            CreateThemedTree("", visualArch, new Vector3(-8.6f, 0f, -0.4f), 0.96f,  95f, mats["TreeTrunkDark"], mats["SakuraLeaves"], mats);
            CreateThemedTree("", visualArch, new Vector3(-7.4f, 0f, -6.2f), 0.88f, 185f, mats["NatureBark"], mats["SakuraLeaves"], mats);
            CreateThemedTree("", visualArch, new Vector3( 8.4f, 0f,  5.8f), 1.05f, 155f, mats["NatureBark"], mats["GoldenLeaves"], mats);
            CreateThemedTree("", visualArch, new Vector3( 8.8f, 0f, -2.6f), 0.94f, 215f, mats["TreeTrunkDark"], mats["GoldenLeaves"], mats);
            CreateThemedTree("", visualArch, new Vector3( 7.4f, 0f, -6.4f), 0.86f,  45f, mats["NatureBark"], mats["GoldenLeaves"], mats);
        }

        /// <summary>
        /// Sets up URP ACES Filmic Tonemapping + Soft Warm Ghibli Bloom + Color Grading + Floating Sakura Petals VFX.
        /// </summary>
        public static void SetupGhibliPostProcessingAndVFX(Dictionary<string, Material> mats)
        {
            // 1. Global URP Volume with ACES Filmic Tonemapping + Soft Sunlit Bloom + Warm Color Grading
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/GhibliPostProcessProfile.asset");
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, "Assets/Settings/GhibliPostProcessProfile.asset");
            }
            profile.components.Clear();

            Tonemapping tm = profile.Add<Tonemapping>(true);
            tm.mode.overrideState = true;
            tm.mode.value = TonemappingMode.ACES;

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.92f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.38f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.68f;
            bloom.tint.overrideState = true;
            bloom.tint.value = Hex("#FFF2D8");

            ColorAdjustments ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.overrideState = true;
            ca.postExposure.value = 0.14f;
            ca.contrast.overrideState = true;
            ca.contrast.value = 10f;
            ca.saturation.overrideState = true;
            ca.saturation.value = 14f;

            Vignette vig = profile.Add<Vignette>(true);
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.16f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.48f;

            EditorUtility.SetDirty(profile);

            GameObject volObj = new GameObject("GhibliPostProcessVolume");
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;

            // 2. Drifting Pink Sakura Petals & Sunlit Pollen Particle System over the archipelago
            GameObject petalObj = new GameObject("GhibliSakuraPetalsVFX");
            petalObj.transform.position = new Vector3(0f, 14f, 65f);
            ParticleSystem ps = petalObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(8f, 14f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startColor = new ParticleSystem.MinMaxGradient(Hex("#FFB8D8"), Hex("#FFF2B8"));
            main.maxParticles = 240;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.06f;

            var emission = ps.emission;
            emission.rateOverTime = 24f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(110f, 12f, 185f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.8f, -0.3f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-90f * Mathf.Deg2Rad, 90f * Mathf.Deg2Rad);

            var psr = petalObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null && mats.ContainsKey("SakuraPetalSolid"))
            {
                psr.sharedMaterial = mats["SakuraPetalSolid"];
            }
        }

        public static GameObject BuildGardenLanternPost(Transform parent, Vector3 localPos, float yaw, Dictionary<string, Material> mats, bool addPointLight = false)
        {
            GameObject root = new GameObject("GardenLanternPost");
            root.layer = GetObstacleLayer();
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            CapsuleCollider postCol = root.AddComponent<CapsuleCollider>();
            postCol.radius = 0.16f;
            postCol.height = 2.1f;
            postCol.center = new Vector3(0f, 1.05f, 0f);

            Part(PrimitiveType.Cylinder, "PostShaft", root.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.16f, 1.05f, 0.16f), mats["WarmTimber"]);
            Part(PrimitiveType.Cube, "CrossArm", root.transform, new Vector3(0f, 2.02f, 0.30f), new Vector3(0.12f, 0.12f, 0.72f), mats["DarkTimber"]);
            Part(PrimitiveType.Cylinder, "LanternCap", root.transform, new Vector3(0f, 1.86f, 0.56f), new Vector3(0.32f, 0.06f, 0.32f), mats["GoldTrim"]);
            Part(PrimitiveType.Sphere, "LanternBulb", root.transform, new Vector3(0f, 1.66f, 0.56f), new Vector3(0.28f, 0.34f, 0.28f), mats["GardenLantern"]);

            if (addPointLight)
            {
                GameObject lObj = new GameObject("LanternLight");
                lObj.transform.SetParent(root.transform, false);
                lObj.transform.localPosition = new Vector3(0f, 1.66f, 0.56f);
                Light l = lObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = Hex("#FFD275");
                l.intensity = 1.6f;
                l.range = 7.5f;
                l.shadows = LightShadows.None;
            }
            return root;
        }

        public static void BuildGhibliWoodenBridgeTemplate(Transform tileTemplate, Dictionary<string, Material> mats)
        {
            // Warm cedar timber planks deck
            Part(PrimitiveType.Cube, "TimberDeckBase", tileTemplate, new Vector3(0f, -0.08f, 0f), new Vector3(4.25f, 0.20f, 3.92f), mats["DarkTimber"]);
            for (int p = -2; p <= 2; p++)
            {
                Part(PrimitiveType.Cube, $"WoodPlank_{p}", tileTemplate, new Vector3(0f, 0.03f, p * 0.76f), new Vector3(4.10f, 0.08f, 0.66f), mats["WarmTimber"]);
            }

            // Wooden side railings & posts + subtle gold trim
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * 2.02f;
                Part(PrimitiveType.Cube, "TopRail", tileTemplate, new Vector3(x, 0.92f, 0f), new Vector3(0.18f, 0.14f, 3.95f), mats["WarmTimber"]);
                Part(PrimitiveType.Cube, "MidRail", tileTemplate, new Vector3(x, 0.50f, 0f), new Vector3(0.12f, 0.10f, 3.95f), mats["DarkTimber"]);
                foreach (float zPost in new[] { -1.75f, 0f, 1.75f })
                {
                    Part(PrimitiveType.Cube, "RailPost", tileTemplate, new Vector3(x, 0.48f, zPost), new Vector3(0.20f, 1.02f, 0.20f), mats["DarkTimber"]);
                    Part(PrimitiveType.Sphere, "PostFinial", tileTemplate, new Vector3(x, 1.04f, zPost), new Vector3(0.18f, 0.16f, 0.18f), mats["GoldTrim"]);
                }
            }

            // Graceful wooden underside arch beam
            Part(PrimitiveType.Cube, "UnderArchBeam", tileTemplate, new Vector3(0f, -0.45f, 0f), new Vector3(3.75f, 0.52f, 3.85f), mats["DarkTimber"]);
        }

        public static void BuildGhibliGardenArchGateVisual(Transform gateRoot, Dictionary<string, Material> mats)
        {
            GameObject arch = new GameObject("FloralIvoryArch");
            arch.transform.SetParent(gateRoot, false);

            // Two sculpted Ivory-Marble columns with golden capitals & bases
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * 1.78f;
                Part(PrimitiveType.Cube, "ColumnPlinth", arch.transform, new Vector3(x, 0.22f, 0f), new Vector3(0.76f, 0.44f, 0.76f), mats["IvoryMarble"]);
                Part(PrimitiveType.Cylinder, "ColumnShaft", arch.transform, new Vector3(x, 1.85f, 0f), new Vector3(0.50f, 1.55f, 0.50f), mats["IvoryMarble"]);
                Part(PrimitiveType.Cylinder, "GoldRingBot", arch.transform, new Vector3(x, 0.52f, 0f), new Vector3(0.58f, 0.08f, 0.58f), mats["GoldTrim"]);
                Part(PrimitiveType.Cylinder, "GoldRingTop", arch.transform, new Vector3(x, 3.32f, 0f), new Vector3(0.62f, 0.10f, 0.62f), mats["GoldTrim"]);

                // Hanging garden lantern on outer side of each pillar
                Part(PrimitiveType.Cube, "LanternArm", arch.transform, new Vector3(x + side * 0.42f, 2.75f, 0f), new Vector3(0.55f, 0.08f, 0.08f), mats["GoldTrim"]);
                Part(PrimitiveType.Sphere, "HangingLantern", arch.transform, new Vector3(x + side * 0.64f, 2.50f, 0f), new Vector3(0.28f, 0.34f, 0.28f), mats["GardenLantern"]);

                // Solid pillar collider on each side column (center doorway stays wide open!)
                GameObject colObj = new GameObject(side < 0 ? "ArchPillarCollider_L" : "ArchPillarCollider_R");
                colObj.layer = GetObstacleLayer();
                colObj.transform.SetParent(arch.transform, false);
                colObj.transform.localPosition = new Vector3(x, 1.80f, 0f);
                BoxCollider bc = colObj.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.76f, 3.60f, 0.76f);
            }

            // Curved Ivory-Marble Archway Crown made of clean stepped arch voussoirs + gold trim
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                float angle = Mathf.Lerp(180f, 0f, t) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(angle) * 1.78f, 3.30f + Mathf.Sin(angle) * 1.05f, 0f);
                float rotZ = Mathf.Lerp(90f, -90f, t);
                Part(PrimitiveType.Cube, $"ArchSegment_{i}", arch.transform, pos, new Vector3(0.58f, 0.58f, 0.58f), mats["IvoryMarble"], new Vector3(0f, 0f, rotZ));
            }
            Part(PrimitiveType.Cube, "GoldKeystone", arch.transform, new Vector3(0f, 4.38f, 0f), new Vector3(0.70f, 0.38f, 0.68f), mats["GoldTrim"]);

            // Lush Climbing Ivy & Blooming Sakura Flower Clusters draped across the arch top
            Vector3[] vineClusters = {
                new Vector3(-1.75f, 3.45f, 0.22f), new Vector3(-1.25f, 4.05f, 0.22f), new Vector3(-0.55f, 4.35f, 0.25f),
                new Vector3( 0.55f, 4.35f, 0.25f), new Vector3( 1.25f, 4.05f, 0.22f), new Vector3( 1.75f, 3.45f, 0.22f),
                new Vector3(-1.75f, 3.45f,-0.22f), new Vector3( 1.75f, 3.45f,-0.22f), new Vector3( 0.00f, 4.52f,-0.22f)
            };
            for (int i = 0; i < vineClusters.Length; i++)
            {
                Part(PrimitiveType.Sphere, $"IvyCluster_{i}", arch.transform, vineClusters[i], new Vector3(0.58f, 0.44f, 0.45f), mats["IvyGreen"]);
                Part(PrimitiveType.Sphere, $"SakuraBlossom_{i}", arch.transform, vineClusters[i] + new Vector3(0f, 0.16f, (i % 2 == 0 ? 0.12f : -0.12f)), new Vector3(0.36f, 0.30f, 0.32f), mats["SakuraPetalSolid"]);
            }
        }

        public static void BuildGhibliBlossomPillarVisual(Transform pillarRoot, Dictionary<string, Material> mats, int obsLayer)
        {
            GameObject vis = new GameObject("BlossomObeliskVisual");
            vis.transform.SetParent(pillarRoot, false);

            // Warm sunlit garden obelisk with moss collar & blooming sakura flowers (ZERO dungeon look!)
            Part(PrimitiveType.Cylinder, "BasePlinth", vis.transform, new Vector3(0f, 0.22f, 0f), new Vector3(1.38f, 0.22f, 1.38f), mats["IvoryMarble"]);
            Part(PrimitiveType.Cylinder, "MossRim", vis.transform, new Vector3(0f, 0.46f, 0f), new Vector3(1.26f, 0.12f, 1.26f), mats["MossEmerald"]);
            Part(PrimitiveType.Cylinder, "StoneShaft", vis.transform, new Vector3(0f, 1.55f, 0f), new Vector3(0.95f, 1.15f, 0.95f), mats["BlossomStone"]);
            Part(PrimitiveType.Cylinder, "GoldBand", vis.transform, new Vector3(0f, 2.68f, 0f), new Vector3(1.06f, 0.09f, 1.06f), mats["GoldTrim"]);
            Part(PrimitiveType.Cylinder, "TopCap", vis.transform, new Vector3(0f, 2.86f, 0f), new Vector3(1.18f, 0.14f, 1.18f), mats["IvoryMarble"]);

            // Floating sunlit quartz crystal + sakura blossoms on top
            GameObject crystal = Part(PrimitiveType.Cube, "SunlitCrystal", vis.transform, new Vector3(0f, 3.35f, 0f), new Vector3(0.42f, 0.62f, 0.42f), mats["StaffCrystal"], new Vector3(25f, 45f, 25f));
            crystal.AddComponent<SimpleAmbientMotion>().Configure(new Vector3(0f, 55f, 0f), 0.10f, 2.2f);

            for (int f = 0; f < 4; f++)
            {
                float a = f * 90f * Mathf.Deg2Rad;
                Part(PrimitiveType.Sphere, $"PillarFlower_{f}", vis.transform, new Vector3(Mathf.Cos(a) * 0.56f, 2.95f, Mathf.Sin(a) * 0.56f), new Vector3(0.32f, 0.24f, 0.32f), mats["SakuraPetalSolid"]);
            }

            foreach (Transform t in vis.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = obsLayer;
        }

        public static GameObject BuildGhibliSkyMageVisual(Transform playerRoot, Dictionary<string, Material> mats, RuntimeAnimatorController playerAc = null)
        {
            const string mageFbxPath = "Assets/Art/Characters/SkyMage/Mage.fbx";
            GameObject src = AssetDatabase.LoadAssetAtPath<GameObject>(mageFbxPath);
            if (src != null)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
                if (PrefabUtility.IsPartOfAnyPrefab(inst))
                    PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (Collider c in inst.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);

                inst.name = "HeroModel";
                inst.transform.SetParent(playerRoot, false);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.90f;

                // Apply our custom Studio Ghibli Sky Mage Turquoise/Cream/Gold/Chestnut palette texture!
                Material mageMat = mats.ContainsKey("SkyMagePalette") ? mats["SkyMagePalette"] : null;
                if (mageMat != null)
                {
                    foreach (Renderer r in inst.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] sm = r.sharedMaterials;
                        for (int i = 0; i < sm.Length; i++) sm[i] = mageMat;
                        r.sharedMaterials = sm;
                    }
                }

                // Cleanly wield 2H Wind Crystal Staff in right hand; hide overlapping wand & spellbooks
                Transform hatTr = null;
                Transform staffTr = null;
                foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "1H_Wand" || t.name == "Spellbook" || t.name == "Spellbook_open")
                        t.gameObject.SetActive(false);
                    else if (t.name == "2H_Staff")
                    {
                        t.gameObject.SetActive(true);
                        staffTr = t;
                    }
                    else if (t.name == "Mage_Hat")
                        hatTr = t;
                }

                // Add cute cream-and-gold adventurer feathers onto her Turquoise Sky Mage Hat (like concept art!)
                if (hatTr != null)
                {
                    Part(PrimitiveType.Capsule, "HatFeatherMain", hatTr, new Vector3(-0.34f, 0.34f, 0.16f), new Vector3(0.08f, 0.28f, 0.04f), mats["CreamTunic"], new Vector3(-12f, 18f, 34f));
                    Part(PrimitiveType.Capsule, "HatFeatherGold", hatTr, new Vector3(-0.26f, 0.28f, 0.20f), new Vector3(0.06f, 0.20f, 0.03f), mats["GoldTrim"], new Vector3(-8f, 12f, 48f));
                }

                // Add a shimmering glowing Wind Crystal aura gem right on the tip of 2H_Staff!
                if (staffTr != null)
                {
                    GameObject glow = Part(PrimitiveType.Cube, "WindCrystalAura", staffTr, new Vector3(0f, 1.38f, 0f), new Vector3(0.24f, 0.34f, 0.24f), mats["StaffCrystal"], new Vector3(20f, 45f, 18f));
                    glow.AddComponent<SimpleAmbientMotion>().Configure(new Vector3(0f, 75f, 0f), 0.04f, 2.8f);
                }

                // Wire Humanoid Animator with MageAvatar + AC_Player (Idle, Run, 3-Hit Combo, Dodge, Hit, Die!)
                Animator anim = inst.GetComponent<Animator>();
                if (anim == null) anim = inst.AddComponent<Animator>();
                anim.applyRootMotion = false;
                if (playerAc != null) anim.runtimeAnimatorController = playerAc;

                Avatar mageAvatar = null;
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(mageFbxPath))
                {
                    if (asset is Avatar av && av.isValid) { mageAvatar = av; break; }
                }
                if (mageAvatar != null) anim.avatar = mageAvatar;

                return inst;
            }

            // Fallback primitive model if Mage.fbx is missing
            GameObject root = new GameObject("HeroModel");
            root.transform.SetParent(playerRoot, false);
            root.transform.localPosition = Vector3.zero;
            Part(PrimitiveType.Capsule, "FallbackBody", root.transform, new Vector3(0f, 0.85f, 0f), new Vector3(0.55f, 0.85f, 0.55f), mats["TealCloak"]);
            return root;
        }

        public static GameObject BuildGhibliEnemyVisual(string enemyKey, Transform enemyRoot, Dictionary<string, Material> mats)
        {
            GameObject vis = new GameObject("ModelVisual");
            vis.transform.SetParent(enemyRoot, false);

            switch (enemyKey)
            {
                case "BreezeImp": // Redesigned -> CRYSTAL SLIME!
                {
                    Part(PrimitiveType.Sphere, "SlimeBody", vis.transform, new Vector3(0f, 0.52f, 0f), new Vector3(1.18f, 0.92f, 1.12f), mats["SlimeAmethyst"]);
                    Part(PrimitiveType.Sphere, "EyeL", vis.transform, new Vector3(-0.22f, 0.56f, 0.50f), new Vector3(0.14f, 0.16f, 0.08f), mats["DarkEye"]);
                    Part(PrimitiveType.Sphere, "EyeR", vis.transform, new Vector3( 0.22f, 0.56f, 0.50f), new Vector3(0.14f, 0.16f, 0.08f), mats["DarkEye"]);
                    Part(PrimitiveType.Sphere, "BlushL", vis.transform, new Vector3(-0.36f, 0.44f, 0.45f), new Vector3(0.14f, 0.08f, 0.06f), mats["BlushPink"]);
                    Part(PrimitiveType.Sphere, "BlushR", vis.transform, new Vector3( 0.36f, 0.44f, 0.45f), new Vector3(0.14f, 0.08f, 0.06f), mats["BlushPink"]);
                    // Faceted Quartz Crystal Crown
                    Part(PrimitiveType.Cube, "CrystalMid", vis.transform, new Vector3(0f, 1.12f, -0.04f), new Vector3(0.24f, 0.52f, 0.24f), mats["SlimeCrystal"], new Vector3(8f, 45f, 0f));
                    Part(PrimitiveType.Cube, "CrystalL", vis.transform, new Vector3(-0.24f, 0.98f, -0.02f), new Vector3(0.18f, 0.38f, 0.18f), mats["SlimeCrystal"], new Vector3(0f, 30f, 24f));
                    Part(PrimitiveType.Cube, "CrystalR", vis.transform, new Vector3( 0.24f, 0.98f, -0.02f), new Vector3(0.18f, 0.38f, 0.18f), mats["SlimeCrystal"], new Vector3(0f, 15f, -24f));
                    vis.AddComponent<StylizedCharacterMotion>().Configure(StylizedMotionArchetype.CrystalSlime);
                    break;
                }

                case "DuskWisp": // Redesigned -> STORM CLOUD WISP!
                {
                    vis.transform.localPosition = new Vector3(0f, 0.35f, 0f);
                    Part(PrimitiveType.Sphere, "CloudCore", vis.transform, new Vector3(0f, 0.92f, 0f), new Vector3(1.15f, 0.88f, 0.95f), mats["CloudLavender"]);
                    Part(PrimitiveType.Sphere, "PuffL", vis.transform, new Vector3(-0.52f, 0.80f, 0.05f), new Vector3(0.70f, 0.62f, 0.68f), mats["CloudLavender"]);
                    Part(PrimitiveType.Sphere, "PuffR", vis.transform, new Vector3( 0.52f, 0.80f, 0.05f), new Vector3(0.70f, 0.62f, 0.68f), mats["CloudLavender"]);
                    Part(PrimitiveType.Sphere, "PuffTop", vis.transform, new Vector3(0f, 1.32f, -0.05f), new Vector3(0.78f, 0.64f, 0.72f), mats["CloudLavender"]);
                    Part(PrimitiveType.Sphere, "EyeL", vis.transform, new Vector3(-0.22f, 0.94f, 0.44f), new Vector3(0.15f, 0.15f, 0.08f), mats["GardenLantern"]);
                    Part(PrimitiveType.Sphere, "EyeR", vis.transform, new Vector3( 0.22f, 0.94f, 0.44f), new Vector3(0.15f, 0.15f, 0.08f), mats["GardenLantern"]);

                    GameObject halo = new GameObject("LightningHalo");
                    halo.transform.SetParent(vis.transform, false);
                    halo.transform.localPosition = new Vector3(0f, 1.82f, 0f);
                    Part(PrimitiveType.Cylinder, "HaloRing", halo.transform, Vector3.zero, new Vector3(0.78f, 0.04f, 0.78f), mats["GoldTrim"]);
                    Part(PrimitiveType.Cube, "BoltSpark", halo.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.14f, 0.36f, 0.14f), mats["GardenLantern"], new Vector3(0f, 45f, 18f));
                    vis.AddComponent<StylizedCharacterMotion>().Configure(StylizedMotionArchetype.StormCloudWisp, halo: halo.transform);
                    break;
                }

                case "SkySprite": // Redesigned -> GALE BIRD!
                {
                    vis.transform.localPosition = new Vector3(0f, 0.55f, 0f);
                    Part(PrimitiveType.Capsule, "BirdBody", vis.transform, new Vector3(0f, 0.90f, 0f), new Vector3(0.54f, 0.56f, 0.68f), mats["GaleTeal"], new Vector3(68f, 0f, 0f));
                    Part(PrimitiveType.Sphere, "ChestCoral", vis.transform, new Vector3(0f, 0.96f, 0.24f), new Vector3(0.46f, 0.42f, 0.38f), mats["GaleCoral"]);
                    Part(PrimitiveType.Sphere, "BirdHead", vis.transform, new Vector3(0f, 1.24f, 0.24f), new Vector3(0.42f, 0.38f, 0.44f), mats["GaleTeal"]);
                    Part(PrimitiveType.Cube, "Beak", vis.transform, new Vector3(0f, 1.22f, 0.52f), new Vector3(0.12f, 0.10f, 0.26f), mats["GoldTrim"]);
                    Part(PrimitiveType.Sphere, "EyeL", vis.transform, new Vector3(-0.16f, 1.28f, 0.38f), new Vector3(0.08f, 0.08f, 0.08f), mats["DarkEye"]);
                    Part(PrimitiveType.Sphere, "EyeR", vis.transform, new Vector3( 0.16f, 1.28f, 0.38f), new Vector3(0.08f, 0.08f, 0.08f), mats["DarkEye"]);

                    GameObject wingL = new GameObject("WingL");
                    wingL.transform.SetParent(vis.transform, false);
                    wingL.transform.localPosition = new Vector3(-0.28f, 1.02f, 0f);
                    Part(PrimitiveType.Cube, "WingMeshL", wingL.transform, new Vector3(-0.56f, 0.06f, -0.05f), new Vector3(1.12f, 0.09f, 0.52f), mats["GaleTeal"]);
                    Part(PrimitiveType.Cube, "WingTipL", wingL.transform, new Vector3(-1.02f, 0.06f, -0.08f), new Vector3(0.36f, 0.08f, 0.44f), mats["GaleCoral"]);

                    GameObject wingR = new GameObject("WingR");
                    wingR.transform.SetParent(vis.transform, false);
                    wingR.transform.localPosition = new Vector3(0.28f, 1.02f, 0f);
                    Part(PrimitiveType.Cube, "WingMeshR", wingR.transform, new Vector3(0.56f, 0.06f, -0.05f), new Vector3(1.12f, 0.09f, 0.52f), mats["GaleTeal"]);
                    Part(PrimitiveType.Cube, "WingTipR", wingR.transform, new Vector3(1.02f, 0.06f, -0.08f), new Vector3(0.36f, 0.08f, 0.44f), mats["GaleCoral"]);

                    // Ribbon tail plumes
                    foreach (float rx in new[] { -0.16f, 0f, 0.16f })
                        Part(PrimitiveType.Cube, "TailRibbon", vis.transform, new Vector3(rx, 0.64f, -0.62f), new Vector3(0.12f, 0.06f, 0.92f), mats["GaleCoral"], new Vector3(-28f, rx * 40f, 0f));

                    vis.AddComponent<StylizedCharacterMotion>().Configure(StylizedMotionArchetype.GaleBird, wingL.transform, wingR.transform);
                    break;
                }

                case "CrystalGolem": // Redesigned -> BLOSSOM GOLEM!
                {
                    Part(PrimitiveType.Cube, "LegL", vis.transform, new Vector3(-0.42f, 0.45f, 0f), new Vector3(0.48f, 0.90f, 0.52f), mats["BlossomStone"]);
                    Part(PrimitiveType.Cube, "LegR", vis.transform, new Vector3( 0.42f, 0.45f, 0f), new Vector3(0.48f, 0.90f, 0.52f), mats["BlossomStone"]);
                    Part(PrimitiveType.Cube, "Torso", vis.transform, new Vector3(0f, 1.42f, 0f), new Vector3(1.48f, 1.18f, 0.98f), mats["BlossomStone"]);
                    Part(PrimitiveType.Cube, "MossMantle", vis.transform, new Vector3(0f, 1.98f, 0f), new Vector3(1.56f, 0.24f, 1.06f), mats["MossEmerald"]);
                    Part(PrimitiveType.Cube, "PrismHeart", vis.transform, new Vector3(0f, 1.48f, 0.50f), new Vector3(0.38f, 0.46f, 0.16f), mats["StaffCrystal"], new Vector3(0f, 0f, 45f));
                    Part(PrimitiveType.Cube, "Head", vis.transform, new Vector3(0f, 2.34f, 0.05f), new Vector3(0.76f, 0.58f, 0.70f), mats["BlossomStone"]);
                    Part(PrimitiveType.Sphere, "EyeL", vis.transform, new Vector3(-0.18f, 2.38f, 0.39f), new Vector3(0.11f, 0.11f, 0.08f), mats["DarkEye"]);
                    Part(PrimitiveType.Sphere, "EyeR", vis.transform, new Vector3( 0.18f, 2.38f, 0.39f), new Vector3(0.11f, 0.11f, 0.08f), mats["DarkEye"]);

                    foreach (float side in new[] { -1f, 1f })
                    {
                        Part(PrimitiveType.Cube, "Shoulder", vis.transform, new Vector3(side * 1.04f, 1.65f, 0f), new Vector3(0.58f, 0.62f, 0.62f), mats["MossEmerald"]);
                        Part(PrimitiveType.Cube, "Fist", vis.transform, new Vector3(side * 1.08f, 0.92f, 0.12f), new Vector3(0.52f, 0.88f, 0.54f), mats["BlossomStone"]);
                        Part(PrimitiveType.Sphere, "SakuraShoulderA", vis.transform, new Vector3(side * 1.12f, 2.04f, 0.10f), new Vector3(0.42f, 0.34f, 0.38f), mats["SakuraPetalSolid"]);
                        Part(PrimitiveType.Sphere, "SakuraShoulderB", vis.transform, new Vector3(side * 0.86f, 2.12f, -0.15f), new Vector3(0.32f, 0.28f, 0.32f), mats["SakuraPetalSolid"]);
                    }
                    vis.AddComponent<StylizedCharacterMotion>().Configure(StylizedMotionArchetype.BlossomGolem);
                    break;
                }

                default: // ZephyrGuardian Boss -> CELESTIAL ZEPHYR SKY BIRD GUARDIAN!
                {
                    vis.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                    Part(PrimitiveType.Capsule, "CelestialTorso", vis.transform, new Vector3(0f, 1.65f, 0f), new Vector3(1.12f, 1.15f, 0.96f), mats["CelestialWhite"]);
                    Part(PrimitiveType.Cube, "ChestCrestGold", vis.transform, new Vector3(0f, 1.95f, 0.45f), new Vector3(0.75f, 0.58f, 0.24f), mats["GoldTrim"]);
                    Part(PrimitiveType.Sphere, "BossHead", vis.transform, new Vector3(0f, 2.86f, 0.12f), new Vector3(0.84f, 0.78f, 0.88f), mats["CelestialWhite"]);
                    Part(PrimitiveType.Cube, "GoldenBeak", vis.transform, new Vector3(0f, 2.80f, 0.66f), new Vector3(0.24f, 0.20f, 0.46f), mats["GoldTrim"]);
                    Part(PrimitiveType.Sphere, "EyeL", vis.transform, new Vector3(-0.26f, 2.94f, 0.44f), new Vector3(0.14f, 0.14f, 0.12f), mats["StaffCrystal"]);
                    Part(PrimitiveType.Sphere, "EyeR", vis.transform, new Vector3( 0.26f, 2.94f, 0.44f), new Vector3(0.14f, 0.14f, 0.12f), mats["StaffCrystal"]);

                    // Crown Plumes
                    foreach (float side in new[] { -1f, 1f })
                        Part(PrimitiveType.Cube, "CrownPlume", vis.transform, new Vector3(side * 0.36f, 3.36f, -0.05f), new Vector3(0.20f, 0.78f, 0.28f), mats["CelestialAzure"], new Vector3(-22f, 0f, -side * 24f));

                    // Broad Sweeping Celestial Wings (White + Gold + Azure)
                    GameObject wingL = new GameObject("BossWingL");
                    wingL.transform.SetParent(vis.transform, false);
                    wingL.transform.localPosition = new Vector3(-0.62f, 2.15f, -0.15f);
                    Part(PrimitiveType.Cube, "PrimaryWingL", wingL.transform, new Vector3(-1.35f, 0.32f, -0.12f), new Vector3(2.75f, 0.18f, 1.05f), mats["CelestialWhite"], new Vector3(0f, 0f, 16f));
                    Part(PrimitiveType.Cube, "GoldTrimWingL", wingL.transform, new Vector3(-1.25f, 0.42f, 0.32f), new Vector3(2.55f, 0.14f, 0.28f), mats["GoldTrim"], new Vector3(0f, 0f, 16f));
                    Part(PrimitiveType.Cube, "AzureTipsL", wingL.transform, new Vector3(-2.35f, 0.56f, -0.22f), new Vector3(1.05f, 0.14f, 0.92f), mats["CelestialAzure"], new Vector3(0f, 0f, 20f));

                    GameObject wingR = new GameObject("BossWingR");
                    wingR.transform.SetParent(vis.transform, false);
                    wingR.transform.localPosition = new Vector3(0.62f, 2.15f, -0.15f);
                    Part(PrimitiveType.Cube, "PrimaryWingR", wingR.transform, new Vector3(1.35f, 0.32f, -0.12f), new Vector3(2.75f, 0.18f, 1.05f), mats["CelestialWhite"], new Vector3(0f, 0f, -16f));
                    Part(PrimitiveType.Cube, "GoldTrimWingR", wingR.transform, new Vector3(1.25f, 0.42f, 0.32f), new Vector3(2.55f, 0.14f, 0.28f), mats["GoldTrim"], new Vector3(0f, 0f, -16f));
                    Part(PrimitiveType.Cube, "AzureTipsR", wingR.transform, new Vector3(2.35f, 0.56f, -0.22f), new Vector3(1.05f, 0.14f, 0.92f), mats["CelestialAzure"], new Vector3(0f, 0f, -20f));

                    // Rotating Golden Wind Halo behind Boss
                    GameObject halo = new GameObject("CelestialWindRings");
                    halo.transform.SetParent(vis.transform, false);
                    halo.transform.localPosition = new Vector3(0f, 1.95f, -0.65f);
                    Part(PrimitiveType.Cylinder, "WindRingA", halo.transform, Vector3.zero, new Vector3(2.85f, 0.08f, 2.85f), mats["GoldTrim"], new Vector3(85f, 0f, 0f));
                    Part(PrimitiveType.Cylinder, "WindRingB", halo.transform, new Vector3(0f, -1.15f, 0.65f), new Vector3(2.10f, 0.06f, 2.10f), mats["CelestialAzure"]);

                    vis.AddComponent<StylizedCharacterMotion>().Configure(StylizedMotionArchetype.CelestialZephyrBoss, wingL.transform, wingR.transform, halo.transform);
                    break;
                }
            }

            return vis;
        }

        public static void DecorateThematicGhibliIsland(int islandId, Vector2 size, Transform parent, Dictionary<string, Material> mats)
        {
            float halfW = size.x * 0.5f;
            float halfL = size.y * 0.5f;

            if (islandId == 3)
            {
                // Stage 3 Left — AZURE SPRING SANCTUARY: Glowing Turquoise Pond + Sakura Trees on outer rim
                GameObject pond = Part(PrimitiveType.Cylinder, "AzureSpringPond", parent, new Vector3(-halfW * 0.58f, 0.03f, -2.5f), new Vector3(8.5f, 0.04f, 8.5f), mats["PondAzure"]);
                Part(PrimitiveType.Cylinder, "PondRim", parent, new Vector3(-halfW * 0.58f, 0.01f, -2.5f), new Vector3(9.4f, 0.04f, 9.4f), mats["IvoryMarble"]);
                CreateThemedTree("Assets/Art/Environment/StylizedNature/FBX/CommonTree_2.fbx", parent, new Vector3(-halfW * 0.82f, 0f, 6.5f), 1.15f, 30f, mats["NatureBark"], mats["SakuraLeaves"], mats);
                CreateThemedTree("Assets/Art/Environment/StylizedNature/FBX/CommonTree_4.fbx", parent, new Vector3(halfW * 0.80f, 0f, 8.5f), 1.05f, 145f, mats["NatureBark"], mats["SakuraLeaves"], mats);
            }
            else if (islandId == 4)
            {
                // Stage 3 Center — GOLDEN BLOSSOM SHRINE: Radiant Golden Trees + Floating Lanterns on rim
                CreateThemedTree("Assets/Art/Environment/StylizedNature/FBX/CommonTree_1.fbx", parent, new Vector3(-halfW * 0.82f, 0f, 4.5f), 1.25f, 20f, mats["NatureBark"], mats["GoldenLeaves"], mats);
                CreateThemedTree("Assets/Art/Environment/StylizedNature/FBX/CommonTree_3.fbx", parent, new Vector3( halfW * 0.82f, 0f, 4.5f), 1.25f, 160f, mats["NatureBark"], mats["GoldenLeaves"], mats);
                for (int i = 0; i < 6; i++)
                {
                    float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                    GameObject lantern = Part(PrimitiveType.Sphere, $"FloatingSkyLantern_{i}", parent, new Vector3(Mathf.Cos(a) * (halfW * 0.78f), 4.6f + (i % 2) * 1.1f, Mathf.Sin(a) * (halfL * 0.72f)), new Vector3(0.55f, 0.72f, 0.55f), mats["GardenLantern"]);
                    lantern.AddComponent<SimpleAmbientMotion>().Configure(new Vector3(0f, 20f, 0f), 0.35f, 1.6f + i * 0.2f);
                }
            }
            else if (islandId == 5)
            {
                // Stage 3 Right — AMBER WIND MEADOW: Coral-Autumn Trees + Glowing Amber Crystals on rim
                CreateThemedTree("Assets/Art/Environment/StylizedNature/FBX/CommonTree_1.fbx", parent, new Vector3(-halfW * 0.82f, 0f, 5.5f), 1.15f, 55f, mats["NatureBark"], mats["AutumnLeaves"], mats);
                CreateThemedTree("Assets/Art/Environment/StylizedNature/FBX/CommonTree_2.fbx", parent, new Vector3( halfW * 0.82f, 0f, 5.5f), 1.20f, 210f, mats["NatureBark"], mats["AutumnLeaves"], mats);
                for (int c = 0; c < 4; c++)
                {
                    float sx = c < 2 ? -halfW * 0.76f : halfW * 0.76f;
                    float sz = (c % 2 == 0) ? -4.5f : 11.0f;
                    GameObject cry = Part(PrimitiveType.Cube, $"AmberWindCrystal_{c}", parent, new Vector3(sx, 1.45f, sz), new Vector3(0.85f, 2.85f, 0.85f), mats["AmberCrystal"], new Vector3(8f, 35f * c, 10f));
                    cry.layer = GetObstacleLayer();
                    cry.AddComponent<BoxCollider>();
                }
            }
            else if (islandId == 6)
            {
                // Stage 4 Boss — OPEN-AIR IVORY-MARBLE & GOLD SUN PAVILION (ZERO DUNGEON FORTRESS!)
                GameObject pav = new GameObject("CelestialSunPavilion");
                pav.transform.SetParent(parent, false);
                float ringR = halfW * 0.84f;

                // 8 Graceful Ivory-Marble Columns arranged in an open sunlit garden colonnade (leaving South entrance wide open!)
                float[] colAngles = { -135f, -95f, -50f, -15f, 15f, 50f, 95f, 135f };
                for (int i = 0; i < colAngles.Length; i++)
                {
                    float rad = colAngles[i] * Mathf.Deg2Rad;
                    // Angle 0 = North (+Z), ±135 = South-West / South-East
                    float cx = Mathf.Sin(rad) * ringR;
                    float cz = Mathf.Cos(rad) * ringR;
                    Part(PrimitiveType.Cube, $"PavilionBase_{i}", pav.transform, new Vector3(cx, 0.35f, cz), new Vector3(1.45f, 0.70f, 1.45f), mats["IvoryMarble"]);
                    Part(PrimitiveType.Cylinder, $"PavilionCol_{i}", pav.transform, new Vector3(cx, 4.15f, cz), new Vector3(0.95f, 3.60f, 0.95f), mats["IvoryMarble"]);
                    Part(PrimitiveType.Cylinder, $"PavilionGoldCap_{i}", pav.transform, new Vector3(cx, 7.85f, cz), new Vector3(1.28f, 0.22f, 1.28f), mats["GoldTrim"]);

                    GameObject colGuard = new GameObject($"PavilionColCollider_{i}");
                    colGuard.layer = GetObstacleLayer();
                    colGuard.transform.SetParent(pav.transform, false);
                    colGuard.transform.localPosition = new Vector3(cx, 4.0f, cz);
                    CapsuleCollider cc = colGuard.AddComponent<CapsuleCollider>();
                    cc.radius = 0.72f;
                    cc.height = 8.0f;
                }

                // Seamless Golden & Ivory Sun Ring Crown floating gracefully above the northern pavilion arc
                int segs = 22;
                for (int s = 0; s < segs; s++)
                {
                    float deg = Mathf.Lerp(-135f, 135f, s / (float)(segs - 1));
                    float a = deg * Mathf.Deg2Rad;
                    float cx = Mathf.Sin(a) * ringR;
                    float cz = Mathf.Cos(a) * ringR;
                    Part(PrimitiveType.Cube, $"PavilionCrown_{s}", pav.transform, new Vector3(cx, 8.15f, cz), new Vector3(5.2f, 0.48f, 1.15f), mats["IvoryMarble"], new Vector3(0f, deg, 0f));
                    Part(PrimitiveType.Cube, $"PavilionGoldTrim_{s}", pav.transform, new Vector3(cx, 8.46f, cz), new Vector3(5.3f, 0.18f, 1.24f), mats["GoldTrim"], new Vector3(0f, deg, 0f));
                }

                // Lush Blooming Pink Sakura & Golden Trees framing the Boss Pavilion!
                CreateThemedTree("Assets/Art/Environment/StylizedNature/FBX/CommonTree_1.fbx", pav.transform, new Vector3(-halfW * 0.88f, 0f,  halfL * 0.56f), 1.35f, 25f, mats["NatureBark"], mats["SakuraLeaves"], mats);
                CreateThemedTree("Assets/Art/Environment/StylizedNature/FBX/CommonTree_3.fbx", pav.transform, new Vector3( halfW * 0.88f, 0f,  halfL * 0.56f), 1.35f, 155f, mats["NatureBark"], mats["SakuraLeaves"], mats);
                CreateThemedTree("Assets/Art/Environment/StylizedNature/FBX/CommonTree_2.fbx", pav.transform, new Vector3(-halfW * 0.90f, 0f, -halfL * 0.36f), 1.15f, 80f, mats["NatureBark"], mats["GoldenLeaves"], mats);
                CreateThemedTree("Assets/Art/Environment/StylizedNature/FBX/CommonTree_4.fbx", pav.transform, new Vector3( halfW * 0.90f, 0f, -halfL * 0.36f), 1.15f, 240f, mats["NatureBark"], mats["GoldenLeaves"], mats);
            }
        }
    }
}
#endif
