using UnityEngine;
using SkyGate.Core;

namespace SkyGate.World.Challenges
{
    /// <summary>
    /// NEW Challenge: WIND SANCTUARY (Capture the Zone / King of the Hill).
    /// Player must hold inside the luminous Turquoise-Gold Wind Circle until charge reaches 100%
    /// while defending against waves of sky enemies (with a 50% ambush reinforcement!).
    /// Stepping out slowly decays progress so player cannot simply kite far away.
    /// </summary>
    public class WindSanctuaryChallenge : MonoBehaviour, IRoomChallenge
    {
        private IslandNode island;
        private RoomController controller;
        private bool completed;
        private bool ambushSpawned;
        private float chargeProgress; // 0..100
        private float zoneRadius = 4.8f;
        private Vector3 zoneCenter;
        private GameObject zoneVisualRoot;
        private Renderer ringRenderer;
        private Renderer discRenderer;
        private Material ringMat;
        private Material discMat;
        private int lastReportedPercent = -1;
        private bool lastInside;
        private int lastAlive = -1;

        public string ObjectiveDescription => "TAHAN LINGKARAN ANGIN HINGGA 100% & KALAHKAN MUSUH!";
        public bool IsCompleted => completed;

        public void InitializeChallenge(IslandNode node, RoomController roomController)
        {
            island = node;
            controller = roomController;
            completed = false;
            ambushSpawned = false;
            chargeProgress = 0f;
            lastReportedPercent = -1;
            lastInside = false;
            lastAlive = -1;

            if (island != null)
            {
                zoneCenter = island.transform.position + new Vector3(0f, 0.08f, 1.5f);
                CreateZoneVisual();
            }
        }

        private void CreateZoneVisual()
        {
            CleanupVisual();
            if (island == null) return;

            Transform parent = island.GetOrCreateDynamicContentRoot();
            zoneVisualRoot = new GameObject("WindSanctuaryZoneVisual");
            zoneVisualRoot.transform.SetParent(parent, false);
            zoneVisualRoot.transform.position = zoneCenter;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            discMat = new Material(shader);
            ConfigureTranslucentMat(discMat, new Color(0.24f, 0.90f, 0.88f, 0.24f), new Color(0.20f, 0.85f, 0.92f) * 0.65f);

            ringMat = new Material(shader);
            ConfigureTranslucentMat(ringMat, new Color(0.98f, 0.82f, 0.34f, 0.72f), new Color(1.0f, 0.78f, 0.25f) * 1.15f);

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "SanctuaryGlowDisc";
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(zoneVisualRoot.transform, false);
            disc.transform.localScale = new Vector3(zoneRadius * 2f, 0.03f, zoneRadius * 2f);
            discRenderer = disc.GetComponent<Renderer>();
            discRenderer.sharedMaterial = discMat;

            // Outer glowing ring segments
            int segs = 16;
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = $"WindRingMarker_{i}";
                Destroy(post.GetComponent<Collider>());
                post.transform.SetParent(zoneVisualRoot.transform, false);
                post.transform.localPosition = new Vector3(Mathf.Cos(a) * zoneRadius, 0.14f, Mathf.Sin(a) * zoneRadius);
                post.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f);
                post.transform.localScale = new Vector3(0.26f, 0.22f, 1.35f);
                var r = post.GetComponent<Renderer>();
                r.sharedMaterial = ringMat;
                if (i == 0) ringRenderer = r;
            }
        }

        private static void ConfigureTranslucentMat(Material m, Color baseCol, Color emission)
        {
            m.color = baseCol;
            m.SetColor("_BaseColor", baseCol);
            m.SetFloat("_Surface", 1f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = 3000;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
        }

        public void TickChallenge()
        {
            if (completed || island == null) return;

            Transform player = controller != null ? controller.CachedPlayer : null;
            if (player == null)
            {
                GameObject pObj = GameObject.FindGameObjectWithTag("Player");
                if (pObj != null) player = pObj.transform;
            }

            bool isInside = false;
            if (player != null)
            {
                Vector2 pXZ = new Vector2(player.position.x, player.position.z);
                Vector2 zXZ = new Vector2(zoneCenter.x, zoneCenter.z);
                isInside = Vector2.Distance(pXZ, zXZ) <= zoneRadius + 0.35f;
            }

            if (chargeProgress < 100f)
            {
                if (isInside)
                    chargeProgress = Mathf.Min(100f, chargeProgress + 11.5f * Time.deltaTime);
                else
                    chargeProgress = Mathf.Max(0f, chargeProgress - 3.2f * Time.deltaTime);
            }

            // Animate zone ring spin & color shift (Aqua -> Sunlit Gold as it charges)
            if (zoneVisualRoot != null)
            {
                float spinSpeed = isInside ? 55f : 18f;
                zoneVisualRoot.transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f);
                float t = chargeProgress / 100f;
                if (discMat != null)
                {
                    Color c = Color.Lerp(new Color(0.24f, 0.90f, 0.88f, 0.24f), new Color(1.0f, 0.86f, 0.34f, 0.36f), t);
                    discMat.color = c;
                    discMat.SetColor("_BaseColor", c);
                }
            }

            // 50% Charge Ambush Wave!
            if (!ambushSpawned && chargeProgress >= 50f)
            {
                ambushSpawned = true;
                SpawnAmbushWave();
            }

            int pct = Mathf.RoundToInt(chargeProgress);
            int alive = island.GetAliveEnemyCount();

            if (pct != lastReportedPercent || isInside != lastInside || alive != lastAlive)
            {
                lastReportedPercent = pct;
                lastInside = isInside;
                lastAlive = alive;

                string label;
                if (chargeProgress < 100f)
                {
                    string tag = isInside ? "MENGISI..." : "MASUK KE LINGKARAN!";
                    label = $"LINGKARAN ANGIN: {pct}% ({tag})  •  MUSUH: {alive}";
                }
                else
                {
                    label = $"LINGKARAN PENUH 100%! KALAHKAN SISA MUSUH ({alive})";
                }

                int totalSteps = 100 + Mathf.Max(1, island.SpawnedEnemies.Count);
                int currentSteps = pct + Mathf.Max(0, island.SpawnedEnemies.Count - alive);
                GameEvents.RaiseObjectiveProgressUpdated(label, currentSteps, totalSteps);
            }

            if (chargeProgress >= 100f && alive == 0)
            {
                completed = true;
                if (zoneVisualRoot != null) zoneVisualRoot.SetActive(false);
            }
        }

        private void SpawnAmbushWave()
        {
            var cfg = island.ActivePCGConfig;
            if (cfg == null) return;

            GameEvents.RaiseCameraShake(0.14f, 0.22f);
            Vector3 c = island.transform.position;
            island.SpawnReinforcementEnemy(cfg.skySpritePrefab, cfg.skySpriteArchetype, c + new Vector3(-9.5f, 0f, 6.5f));
            island.SpawnReinforcementEnemy(cfg.breezeImpPrefab, cfg.breezeImpArchetype, c + new Vector3(9.5f, 0f, 6.5f));
        }

        public void ResetChallenge()
        {
            completed = false;
            ambushSpawned = false;
            chargeProgress = 0f;
            lastReportedPercent = -1;
            lastInside = false;
            lastAlive = -1;
            if (zoneVisualRoot != null) zoneVisualRoot.SetActive(true);
        }

        private void OnDestroy()
        {
            CleanupVisual();
        }

        private void CleanupVisual()
        {
            if (zoneVisualRoot != null)
            {
                if (Application.isPlaying) Destroy(zoneVisualRoot);
                else DestroyImmediate(zoneVisualRoot);
                zoneVisualRoot = null;
            }
        }
    }
}
