using System.Collections.Generic;
using UnityEngine;
using SkyGate.MathGate;

namespace SkyGate.World
{
    /// <summary>
    /// Generates a low-profile Ghibli-style bush perimeter following the circular/elliptical
    /// rim of an IslandNode, with invisible edge colliders so the player cannot fall off the
    /// island, while automatically leaving clean openings for bridges, MathGates, and entrances.
    /// </summary>
    [DisallowMultipleComponent]
    public class IslandPerimeterBorder : MonoBehaviour
    {
        [Header("Circular Perimeter Layout")]
        [SerializeField, Range(0.42f, 0.53f)] private float radiusRatio = 0.49f;
        [SerializeField] private float segmentSpacing = 1.15f;
        [SerializeField] private float colliderHeight = 1.65f;
        [SerializeField] private float colliderThickness = 0.85f;
        [SerializeField] private float bridgeClearanceRadius = 2.65f;
        [SerializeField] private float gateClearanceRadius = 2.85f;

        [Header("Bush Visuals (Low: ~1/3 to 1/2 Player Height)")]
        [SerializeField] private float minBushHeight = 0.55f;
        [SerializeField] private float maxBushHeight = 0.75f;

        private bool isBuilt;
        private Transform borderRoot;

        private struct BushTemplate
        {
            public Mesh mesh;
            public Material[] materials;
            public Quaternion localRotation;
            public Vector3 worldScale;
            public Vector3 worldBoundsSize;
        }

        private static readonly List<BushTemplate> sceneBushTemplates = new List<BushTemplate>();
        private static bool templatesScanned;

        private static Mesh fallbackFoliageMesh;
        private static Mesh fallbackFlowerMesh;
        private static Material fallbackFoliageMat;
        private static Material fallbackFlowerMat;

        private readonly Collider[] bridgeOverlapBuffer = new Collider[16];

        public void BuildPerimeterIfNeeded(IslandNode island = null)
        {
            if (isBuilt && borderRoot != null) return;

            if (island == null)
                island = GetComponent<IslandNode>();

            if (island == null) return;

            Transform existing = transform.Find("_PerimeterBushBorder");
            if (existing != null)
            {
                borderRoot = existing;
                isBuilt = true;
                return;
            }

            EnsureBushTemplates(island.transform);

            GameObject rootObj = new GameObject("_PerimeterBushBorder");
            rootObj.transform.SetParent(transform, false);
            borderRoot = rootObj.transform;

            int wallLayer = LayerMask.NameToLayer("Wall");
            if (wallLayer < 0) wallLayer = LayerMask.NameToLayer("Obstacle");
            if (wallLayer < 0) wallLayer = 0;

            int groundLayer = LayerMask.NameToLayer("Ground");
            int groundMask = groundLayer >= 0 ? (1 << groundLayer) : ~0;

            Vector2 size = island.ArenaSize;
            float rx = Mathf.Max(3f, size.x * radiusRatio);
            float rz = Mathf.Max(3f, size.y * radiusRatio);

            // Ramanujan ellipse circumference approximation to space bushes evenly along the curve
            float h = Mathf.Pow(rx - rz, 2f) / Mathf.Pow(rx + rz, 2f);
            float circumference = Mathf.PI * (rx + rz) * (1f + (3f * h) / (10f + Mathf.Sqrt(4f - 3f * h)));
            int segmentCount = Mathf.Max(16, Mathf.RoundToInt(circumference / segmentSpacing));
            float arcStep = circumference / segmentCount;

            System.Random rng = new System.Random(island.IslandId * 7919 + 31);

            for (int i = 0; i < segmentCount; i++)
            {
                float angle = (i / (float)segmentCount) * Mathf.PI * 2f;
                float cosA = Mathf.Cos(angle);
                float sinA = Mathf.Sin(angle);

                Vector3 localPos = new Vector3(rx * cosA, 0f, rz * sinA);

                // Outward normal of ellipse (x/rx^2, z/rz^2)
                Vector3 outwardLocal = new Vector3(cosA / rx, 0f, sinA / rz).normalized;
                Quaternion localRot = Quaternion.LookRotation(outwardLocal, Vector3.up);

                Vector3 worldPos = transform.TransformPoint(localPos);
                if (IsPassageOpening(island, worldPos, groundMask))
                    continue;

                CreateBushSegment(localPos, localRot, arcStep, wallLayer, rng, i);
            }

            isBuilt = true;
        }

        private bool IsPassageOpening(IslandNode island, Vector3 worldPos, int groundMask)
        {
            IReadOnlyList<MathGateDoor> doors = island.MathGateDoors;
            if (doors != null)
            {
                for (int i = 0; i < doors.Count; i++)
                {
                    if (doors[i] == null) continue;
                    Vector3 diff = doors[i].transform.position - worldPos;
                    diff.y = 0f;
                    if (diff.sqrMagnitude <= gateClearanceRadius * gateClearanceRadius)
                        return true;
                }
            }

            if (island.EntranceSpawnPoint != null && island.EntranceSpawnPoint != transform)
            {
                Vector3 diff = island.EntranceSpawnPoint.position - worldPos;
                diff.y = 0f;
                if (diff.sqrMagnitude <= bridgeClearanceRadius * bridgeClearanceRadius)
                    return true;
            }

            if (island.ExitBridgeAnchors != null)
            {
                for (int i = 0; i < island.ExitBridgeAnchors.Count; i++)
                {
                    if (island.ExitBridgeAnchors[i] == null) continue;
                    Vector3 diff = island.ExitBridgeAnchors[i].position - worldPos;
                    diff.y = 0f;
                    if (diff.sqrMagnitude <= bridgeClearanceRadius * bridgeClearanceRadius)
                        return true;
                }
            }

            int hits = Physics.OverlapSphereNonAlloc(
                worldPos + Vector3.up * 0.25f,
                bridgeClearanceRadius,
                bridgeOverlapBuffer,
                groundMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hits; i++)
            {
                Collider col = bridgeOverlapBuffer[i];
                if (col == null) continue;
                if (col.transform.IsChildOf(transform) || col.transform == transform)
                    continue;

                return true;
            }

            return false;
        }

        private void CreateBushSegment(
            Vector3 localPos,
            Quaternion localRot,
            float arcStep,
            int wallLayer,
            System.Random rng,
            int index)
        {
            GameObject seg = new GameObject($"BushBorder_{index}");
            seg.layer = wallLayer;
            seg.transform.SetParent(borderRoot, false);
            seg.transform.localPosition = localPos;
            seg.transform.localRotation = localRot;

            // Invisible tall collider so player (CharacterController stepOffset=0.45) cannot step/dodge over
            BoxCollider box = seg.AddComponent<BoxCollider>();
            box.size = new Vector3(arcStep + 0.35f, colliderHeight, colliderThickness);
            box.center = new Vector3(0f, colliderHeight * 0.5f, 0f);

            float targetHeight = Mathf.Lerp(minBushHeight, maxBushHeight, (float)rng.NextDouble());
            float targetWidth = arcStep * Mathf.Lerp(1.38f, 1.55f, (float)rng.NextDouble());
            float yawJitter = Mathf.Lerp(-22f, 22f, (float)rng.NextDouble());

            if (sceneBushTemplates.Count > 0)
            {
                BushTemplate tpl = sceneBushTemplates[rng.Next(0, sceneBushTemplates.Count)];

                GameObject visualPivot = new GameObject("BushVisual");
                visualPivot.transform.SetParent(seg.transform, false);
                visualPivot.transform.localPosition = new Vector3(0f, -0.04f, 0f);
                visualPivot.transform.localRotation = Quaternion.Euler(0f, yawJitter, 0f);

                GameObject meshObj = new GameObject("BushMesh");
                meshObj.transform.SetParent(visualPivot.transform, false);
                meshObj.transform.localRotation = tpl.localRotation;
                meshObj.transform.localScale = tpl.worldScale;

                MeshFilter mf = meshObj.AddComponent<MeshFilter>();
                mf.sharedMesh = tpl.mesh;

                MeshRenderer mr = meshObj.AddComponent<MeshRenderer>();
                mr.sharedMaterials = tpl.materials;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                mr.receiveShadows = true;

                // Normalize scale in visualPivot space using the template's exact world-space bounds
                float rawHeight = Mathf.Max(0.05f, tpl.worldBoundsSize.y);
                float rawWidth = Mathf.Max(0.05f, Mathf.Max(tpl.worldBoundsSize.x, tpl.worldBoundsSize.z));
                float scaleY = targetHeight / rawHeight;
                float scaleXZ = targetWidth / rawWidth;
                visualPivot.transform.localScale = new Vector3(scaleXZ, scaleY, scaleXZ * 0.90f);
            }
            else
            {
                GameObject visual = new GameObject("BushVisual");
                visual.transform.SetParent(seg.transform, false);
                visual.transform.localPosition = new Vector3(0f, -0.04f, 0f);
                visual.transform.localRotation = Quaternion.Euler(0f, yawJitter, 0f);
                visual.transform.localScale = new Vector3(targetWidth * 0.65f, targetHeight, 0.9f);

                MeshFilter mf = visual.AddComponent<MeshFilter>();
                mf.sharedMesh = fallbackFoliageMesh;
                MeshRenderer mr = visual.AddComponent<MeshRenderer>();
                mr.sharedMaterial = fallbackFoliageMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                mr.receiveShadows = true;

                if ((index & 1) == 0 && fallbackFlowerMesh != null)
                {
                    GameObject flowers = new GameObject("BushBlossoms");
                    flowers.transform.SetParent(visual.transform, false);
                    MeshFilter fmf = flowers.AddComponent<MeshFilter>();
                    fmf.sharedMesh = fallbackFlowerMesh;
                    MeshRenderer fmr = flowers.AddComponent<MeshRenderer>();
                    fmr.sharedMaterial = fallbackFlowerMat;
                    fmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }

        private static void EnsureBushTemplates(Transform islandTransform)
        {
            if (!templatesScanned || sceneBushTemplates.Count == 0)
            {
                templatesScanned = true;
                sceneBushTemplates.Clear();

                MeshRenderer[] renderers = islandTransform.GetComponentsInChildren<MeshRenderer>(true);
                if (renderers == null || renderers.Length == 0)
                    renderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);

                HashSet<Mesh> seenMeshes = new HashSet<Mesh>();
                for (int i = 0; i < renderers.Length; i++)
                {
                    MeshRenderer mr = renderers[i];
                    if (mr == null) continue;

                    string n = mr.gameObject.name;
                    if (!n.Contains("Bush_Common")) continue;

                    MeshFilter mf = mr.GetComponent<MeshFilter>();
                    if (mf == null || mf.sharedMesh == null) continue;
                    if (!seenMeshes.Add(mf.sharedMesh)) continue;

                    // Use the template MeshRenderer's actual world-space bounds & lossyScale so FBX unit scaling is exact
                    Vector3 worldSize = mr.bounds.size;
                    if (worldSize.y < 0.01f) continue;

                    sceneBushTemplates.Add(new BushTemplate
                    {
                        mesh = mf.sharedMesh,
                        materials = mr.sharedMaterials,
                        localRotation = mr.transform.localRotation,
                        worldScale = mr.transform.lossyScale,
                        worldBoundsSize = worldSize
                    });
                }
            }

            if (sceneBushTemplates.Count == 0)
            {
                if (fallbackFoliageMesh == null)
                    fallbackFoliageMesh = BuildBushClusterMesh();
                if (fallbackFlowerMesh == null)
                    fallbackFlowerMesh = BuildFlowerDotsMesh();
                if (fallbackFoliageMat == null)
                {
                    fallbackFoliageMat = FindExistingMaterial("MAT_Ghibli_IvyGreen")
                        ?? FindExistingMaterial("MAT_Nature_Leaves_Generic")
                        ?? CreateFallbackLitMaterial("MAT_RuntimeBushFoliage", new Color(0.24f, 0.58f, 0.28f, 1f), 0.15f);
                }
                if (fallbackFlowerMat == null)
                {
                    fallbackFlowerMat = FindExistingMaterial("MAT_Ghibli_FlowerPink")
                        ?? CreateFallbackLitMaterial("MAT_RuntimeBushBlossom", new Color(0.98f, 0.78f, 0.84f, 1f), 0.1f);
                }
            }
        }

        private static Material FindExistingMaterial(string matName)
        {
            Material[] loaded = Resources.FindObjectsOfTypeAll<Material>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].name == matName)
                    return loaded[i];
            }
            return null;
        }

        private static Material CreateFallbackLitMaterial(string name, Color color, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(shader) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private static Mesh BuildBushClusterMesh()
        {
            Vector3[] centers =
            {
                new Vector3( 0.00f, 0.48f,  0.00f),
                new Vector3(-0.48f, 0.38f,  0.05f),
                new Vector3( 0.48f, 0.40f, -0.04f),
                new Vector3(-0.24f, 0.54f, -0.14f),
                new Vector3( 0.24f, 0.52f,  0.14f),
            };
            Vector3[] radii =
            {
                new Vector3(0.46f, 0.48f, 0.42f),
                new Vector3(0.36f, 0.38f, 0.35f),
                new Vector3(0.36f, 0.40f, 0.35f),
                new Vector3(0.32f, 0.38f, 0.30f),
                new Vector3(0.32f, 0.36f, 0.30f),
            };

            return CombineEllipsoids("ProceduralLowBush", centers, radii, 8, 6);
        }

        private static Mesh BuildFlowerDotsMesh()
        {
            Vector3[] centers =
            {
                new Vector3(-0.34f, 0.72f,  0.12f),
                new Vector3( 0.05f, 0.88f, -0.08f),
                new Vector3( 0.36f, 0.70f,  0.10f),
            };
            Vector3[] radii =
            {
                new Vector3(0.08f, 0.07f, 0.08f),
                new Vector3(0.09f, 0.07f, 0.09f),
                new Vector3(0.08f, 0.07f, 0.08f),
            };

            return CombineEllipsoids("ProceduralBushBlossoms", centers, radii, 6, 4);
        }

        private static Mesh CombineEllipsoids(string meshName, Vector3[] centers, Vector3[] radii, int lonSegs, int latSegs)
        {
            List<Vector3> verts = new List<Vector3>();
            List<Vector3> norms = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> tris = new List<int>();

            for (int c = 0; c < centers.Length; c++)
            {
                int baseIdx = verts.Count;
                Vector3 center = centers[c];
                Vector3 rad = radii[c];

                for (int lat = 0; lat <= latSegs; lat++)
                {
                    float v = (float)lat / latSegs;
                    float phi = v * Mathf.PI;
                    float sinPhi = Mathf.Sin(phi);
                    float cosPhi = Mathf.Cos(phi);

                    for (int lon = 0; lon <= lonSegs; lon++)
                    {
                        float u = (float)lon / lonSegs;
                        float theta = u * Mathf.PI * 2f;
                        Vector3 unit = new Vector3(
                            sinPhi * Mathf.Cos(theta),
                            cosPhi,
                            sinPhi * Mathf.Sin(theta));

                        Vector3 pos = center + Vector3.Scale(unit, rad);
                        if (pos.y < 0f) pos.y = 0f;
                        verts.Add(pos);
                        norms.Add(unit.normalized);
                        uvs.Add(new Vector2(u, v));
                    }
                }

                int stride = lonSegs + 1;
                for (int lat = 0; lat < latSegs; lat++)
                {
                    for (int lon = 0; lon < lonSegs; lon++)
                    {
                        int a = baseIdx + lat * stride + lon;
                        int b = a + stride;
                        int d = a + 1;
                        int e = b + 1;

                        tris.Add(a);
                        tris.Add(b);
                        tris.Add(d);

                        tris.Add(d);
                        tris.Add(b);
                        tris.Add(e);
                    }
                }
            }

            Mesh m = new Mesh { name = meshName };
            m.SetVertices(verts);
            m.SetNormals(norms);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
