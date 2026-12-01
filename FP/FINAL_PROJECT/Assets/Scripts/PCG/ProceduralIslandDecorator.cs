using System.Collections.Generic;
using UnityEngine;
using SkyGate.World;

namespace SkyGate.PCG
{
    /// <summary>
    /// Runtime Procedural Environment Decorator (PCG):
    /// Randomizes every island's trees (positions, rotations, scales, seasonal foliage colors),
    /// wildflowers, grass tufts, ferns, clovers, bushes, stepping stones, and meadow mood
    /// deterministically per runSeed — while keeping bridges, MathGates, stream, and center arena 100% clear!
    /// </summary>
    public static class ProceduralIslandDecorator
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private enum SeasonalPalette
        {
            SakuraSpring = 0,     // Blooming Sakura Pink dominant + warm cream/gold hints
            GoldenAutumn = 1,     // Sunlit Golden Ginkgo dominant + coral accents
            CoralSunset = 2,      // Autumn Coral-Red & Sunlit Gold canopy mix
            EmeraldBlossom = 3,   // Lush Watercolor Emerald-Green + Sakura Pink mix
            TwinContrast = 4      // One side Sakura/Coral, opposite side Gold/Emerald
        }

        public static void RandomizeIslandDecor(IslandNode island, PCGConfigSO config, System.Random rng, int runSeed)
        {
            if (island == null || config == null || rng == null) return;

            Transform visualArch = island.transform.Find("IslandVisualArch");
            if (visualArch == null) return;

            // 1. Pick seasonal palette for this island (guarantee Stage 1 visibly switches theme every Play!)
            int paletteCount = 5;
            int chosenIdx = rng.Next(0, paletteCount);
            if (island.Depth == 0)
            {
                int lastSeed = PlayerPrefs.GetInt("SkyGate_LastDecorSeed", -1);
                int lastPalette = PlayerPrefs.GetInt("SkyGate_LastStage0Palette", -1);
                if (runSeed != lastSeed && chosenIdx == lastPalette)
                {
                    chosenIdx = (chosenIdx + 1 + rng.Next(0, paletteCount - 1)) % paletteCount;
                }
                PlayerPrefs.SetInt("SkyGate_LastDecorSeed", runSeed);
                PlayerPrefs.SetInt("SkyGate_LastStage0Palette", chosenIdx);
            }
            SeasonalPalette palette = (SeasonalPalette)chosenIdx;

            // 2. Apply subtle tasteful Ghibli seasonal tint to ArenaGrassCrown via MaterialPropertyBlock
            Transform grassCrown = visualArch.Find("ArenaGrassCrown");
            if (grassCrown != null)
            {
                Renderer gr = grassCrown.GetComponent<Renderer>();
                if (gr != null)
                {
                    Color tint = GetMeadowTint(palette);
                    MaterialPropertyBlock mpb = new MaterialPropertyBlock();
                    gr.GetPropertyBlock(mpb);
                    mpb.SetColor(BaseColorId, tint);
                    mpb.SetColor(ColorId, tint);
                    gr.SetPropertyBlock(mpb);
                }
            }

            // Collect trees, bushes, flowers, grass, ferns, clovers, and stepping stones inside IslandVisualArch
            var trees = new List<Transform>();
            var bushes = new List<Transform>();
            var flowers = new List<Transform>();
            var grasses = new List<Transform>();
            var fernsAndClovers = new List<Transform>();
            var steppingStones = new List<Transform>();

            for (int i = 0; i < visualArch.childCount; i++)
            {
                Transform c = visualArch.GetChild(i);
                if (c == null) continue;
                string nm = c.name;
                if (nm == "GhibliPainterlyTree") trees.Add(c);
                else if (nm.StartsWith("Bush_Common")) bushes.Add(c);
                else if (nm.StartsWith("Flower_")) flowers.Add(c);
                else if (nm.StartsWith("Grass_Common")) grasses.Add(c);
                else if (nm.StartsWith("Fern_") || nm.StartsWith("Clover_")) fernsAndClovers.Add(c);
                else if (nm.StartsWith("PainterlySteppingStone")) steppingStones.Add(c);
            }

            // 3. Procedurally reposition, rotate, scale & re-theme ALL Trees around the meadow perimeter!
            var placedTreeCoords = new List<Vector2>();
            bool mirrorSides = rng.Next(0, 2) == 1;

            for (int t = 0; t < trees.Count; t++)
            {
                Transform tree = trees[t];
                Vector2 spot = PickSafePerimeterSpot(rng, 7.6f, 9.7f, 4.4f, placedTreeCoords, keepClearOfStream: true);
                placedTreeCoords.Add(spot);

                tree.localPosition = new Vector3(spot.x, 0f, spot.y);
                tree.localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);

                // Detect TwistedTree vs CommonTree from its CapsuleCollider radius (0.72 vs 0.42)
                CapsuleCollider cc = tree.GetComponent<CapsuleCollider>();
                bool isTwisted = cc != null && cc.radius > 0.55f;

                float baseNorm = isTwisted ? 0.54f : 1.18f;
                float randScale = 0.84f + (float)rng.NextDouble() * 0.34f; // organic 0.84x..1.18x height variety
                float norm = baseNorm * randScale;
                tree.localScale = new Vector3(norm * 0.62f, norm * 1.05f, norm * 0.62f);

                bool isLeftSide = mirrorSides ? (spot.x > 0f) : (spot.x < 0f);
                Material leafMat = PickTreeLeafMaterial(palette, isLeftSide, isTwisted, t, config, rng);
                if (leafMat != null)
                {
                    ApplyLeafMaterialToTree(tree, leafMat);
                }
            }

            // Also re-theme any extra thematic trees directly on the island (Stage 3 & Boss Pavilion)
            foreach (Transform tr in island.GetComponentsInChildren<Transform>(false))
            {
                if (tr.name == "GhibliPainterlyTree" && tr.parent != visualArch)
                {
                    CapsuleCollider cc = tr.GetComponent<CapsuleCollider>();
                    bool isTwisted = cc != null && cc.radius > 0.55f;
                    bool isLeftSide = mirrorSides ? (tr.localPosition.x > 0f) : (tr.localPosition.x < 0f);
                    Material leafMat = PickTreeLeafMaterial(palette, isLeftSide, isTwisted, tr.GetSiblingIndex(), config, rng);
                    if (leafMat != null)
                        ApplyLeafMaterialToTree(tr, leafMat);
                }
            }

            // 4. Procedurally scatter Flowering Bushes near outer rim & tree bases
            var placedBushes = new List<Vector2>();
            for (int b = 0; b < bushes.Count; b++)
            {
                Vector2 spot = PickSafePerimeterSpot(rng, 6.4f, 9.8f, 2.2f, placedBushes, keepClearOfStream: true);
                placedBushes.Add(spot);
                bushes[b].localPosition = new Vector3(spot.x, -0.02f, spot.y);
                bushes[b].localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                float bs = 0.42f + (float)rng.NextDouble() * 0.24f;
                bushes[b].localScale = new Vector3(bs, bs * 1.48f, bs);
            }

            // 5. Procedurally scatter Watercolor Wildflower Sprays across the meadow
            for (int f = 0; f < flowers.Count; f++)
            {
                Vector2 spot = PickSafeMeadowSpot(rng, 1.8f, 10.2f);
                flowers[f].localPosition = new Vector3(spot.x, -0.02f, spot.y);
                flowers[f].localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                float hxz = 0.34f + (float)rng.NextDouble() * 0.26f;
                float hy = 0.28f + (float)rng.NextDouble() * 0.18f;
                flowers[f].localScale = new Vector3(hxz, hy, hxz);
            }

            // 6. Procedurally scatter 3D Painterly Grass Tufts (fresh wind-swept patches every Play!)
            for (int g = 0; g < grasses.Count; g++)
            {
                float minR = (g < grasses.Count / 3) ? 1.8f : 5.2f;
                float maxR = (g < grasses.Count / 3) ? 6.2f : 10.5f;
                Vector2 spot = PickSafeMeadowSpot(rng, minR, maxR);
                grasses[g].localPosition = new Vector3(spot.x, -0.02f, spot.y);
                grasses[g].localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                float hxz = spot.magnitude < 5.5f ? (0.55f + (float)rng.NextDouble() * 0.30f) : (0.70f + (float)rng.NextDouble() * 0.45f);
                float hy = spot.magnitude < 5.5f ? (0.34f + (float)rng.NextDouble() * 0.18f) : (0.46f + (float)rng.NextDouble() * 0.30f);
                grasses[g].localScale = new Vector3(hxz, hy, hxz);
            }

            // 7. Procedurally scatter Forest Ferns & Clovers
            for (int k = 0; k < fernsAndClovers.Count; k++)
            {
                Vector2 spot = PickSafeMeadowSpot(rng, 5.2f, 10.3f);
                fernsAndClovers[k].localPosition = new Vector3(spot.x, -0.02f, spot.y);
                fernsAndClovers[k].localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
            }

            // 8. Gently vary stepping stone curve/rotation so the garden path feels newly laid each run
            float pathMirror = rng.Next(0, 2) == 1 ? -1f : 1f;
            float pathJitter = (float)(rng.NextDouble() * 0.9 - 0.45);
            for (int s = 0; s < steppingStones.Count; s++)
            {
                Vector3 lp = steppingStones[s].localPosition;
                float nx = Mathf.Clamp(lp.x * pathMirror + pathJitter * 0.4f, -4.6f, 4.6f);
                steppingStones[s].localPosition = new Vector3(nx, 0.03f, lp.z);
                steppingStones[s].localRotation = Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
            }
        }

        private static Vector2 PickSafePerimeterSpot(
            System.Random rng,
            float minR,
            float maxR,
            float minSpacing,
            List<Vector2> existing,
            bool keepClearOfStream)
        {
            for (int attempt = 0; attempt < 36; attempt++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = Mathf.Lerp(minR, maxR, (float)rng.NextDouble());
                float x = Mathf.Cos(angle) * r;
                float z = Mathf.Sin(angle) * r;

                // Keep North/South bridge & MathGate entrances wide open!
                if (Mathf.Abs(z) > 7.4f && Mathf.Abs(x) < 5.8f) continue;
                // Keep East/West Boss diagonal bridge landings open too
                if (Mathf.Abs(x) > 8.2f && z < -0.5f && z > -5.5f) continue;
                // Keep right-side turquoise stream clear
                if (keepClearOfStream && x > 4.6f && z > -2.0f && z < 5.6f) continue;

                Vector2 candidate = new Vector2(x, z);
                bool tooClose = false;
                for (int i = 0; i < existing.Count; i++)
                {
                    if (Vector2.Distance(candidate, existing[i]) < minSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (!tooClose) return candidate;
            }

            // Fallback safe side rim spot
            float side = (existing.Count % 2 == 0) ? -8.6f : 8.6f;
            float fz = -5.5f + (existing.Count * 2.4f) % 11.0f;
            return new Vector2(side, fz);
        }

        private static Vector2 PickSafeMeadowSpot(System.Random rng, float minR, float maxR)
        {
            for (int attempt = 0; attempt < 18; attempt++)
            {
                float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float r = Mathf.Lerp(minR, maxR, (float)rng.NextDouble());
                float x = Mathf.Cos(angle) * r;
                float z = Mathf.Sin(angle) * r;

                if (x > 5.0f && Mathf.Abs(z - 1.5f) < 3.4f) continue;
                if (Mathf.Abs(z) > 9.1f && Mathf.Abs(x) < 5.0f) continue;
                if (Mathf.Abs(x) < 1.4f && Mathf.Abs(z + 3.2f) < 1.4f) continue;

                return new Vector2(x, z);
            }
            return new Vector2(-4.5f, 2.0f);
        }

        private static Material PickTreeLeafMaterial(
            SeasonalPalette palette,
            bool isLeftSide,
            bool isTwisted,
            int index,
            PCGConfigSO cfg,
            System.Random rng)
        {
            Material sakura  = isTwisted ? cfg.sakuraTwistedMat  : cfg.sakuraLeavesMat;
            Material golden  = isTwisted ? cfg.goldenTwistedMat  : cfg.goldenLeavesMat;
            Material autumn  = isTwisted ? cfg.autumnTwistedMat  : cfg.autumnLeavesMat;
            Material emerald = isTwisted ? cfg.emeraldTwistedMat : cfg.emeraldLeavesMat;

            switch (palette)
            {
                case SeasonalPalette.SakuraSpring:
                    return (index % 3 == 2 && golden != null) ? golden : sakura;

                case SeasonalPalette.GoldenAutumn:
                    return (index % 3 == 2 && autumn != null) ? autumn : golden;

                case SeasonalPalette.CoralSunset:
                    return (index % 2 == 0) ? autumn : golden;

                case SeasonalPalette.EmeraldBlossom:
                    return (index % 2 == 0) ? emerald : sakura;

                default: // TwinContrast
                    if (rng.NextDouble() < 0.25) return emerald;
                    return isLeftSide ? sakura : golden;
            }
        }

        private static void ApplyLeafMaterialToTree(Transform treeRoot, Material leafMat)
        {
            foreach (Renderer r in treeRoot.GetComponentsInChildren<Renderer>(true))
            {
                Material[] sm = r.sharedMaterials;
                Material[] updated = new Material[sm.Length];
                for (int i = 0; i < sm.Length; i++)
                {
                    string mn = sm[i] != null ? sm[i].name.ToLowerInvariant() : "";
                    bool isBark = mn.Contains("bark") || mn.Contains("trunk") || mn.Contains("wood");
                    updated[i] = isBark ? sm[i] : leafMat;
                }
                r.sharedMaterials = updated;
            }
        }

        private static Color GetMeadowTint(SeasonalPalette palette)
        {
            switch (palette)
            {
                case SeasonalPalette.SakuraSpring:   return new Color(0.96f, 1.02f, 0.94f, 1f); // Fresh spring sakura meadow
                case SeasonalPalette.GoldenAutumn:   return new Color(1.06f, 0.98f, 0.84f, 1f); // Warm sunlit golden meadow
                case SeasonalPalette.CoralSunset:    return new Color(1.05f, 0.93f, 0.80f, 1f); // Cozy sunset autumn meadow
                case SeasonalPalette.EmeraldBlossom: return new Color(0.88f, 1.03f, 0.92f, 1f); // Deep dewy emerald grove
                default:                             return Color.white;
            }
        }
    }
}
