using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SkyGate.Core;
using SkyGate.Player;
using SkyGate.World;
using SkyGate.World.Challenges;
using SkyGate.World.Interactables;

namespace SkyGate.VFX
{
    /// <summary>
    /// Clear, Studio-Ghibli-styled world objective markers so the player never loses track of
    /// Sun Beacons, Storm Crystals, Rune Anchors, Wind Sanctuary zones, or the Victory Chest:
    /// - Tall soft glowing Sky-Beams visible over trees from anywhere on the island
    /// - Bobbing 3D diamond icons + crisp floating camera-facing labels ([E] / Destroy)
    /// - Clean 3D golden compass pointer orbiting near the player toward the nearest objective
    /// </summary>
    public class ObjectiveMarkerSystem : MonoBehaviour
    {
        private class MarkerEntry
        {
            public Transform target;
            public GameObject root;
            public Transform diamond;
            public Transform ring;
            public Transform labelCanvas;
            public TMP_Text labelText;
            public System.Func<bool> isActiveCheck;
            public Vector3 worldOffset;
        }

        private readonly List<MarkerEntry> markers = new List<MarkerEntry>();
        private IslandNode currentIsland;
        private Transform playerTransform;
        private Camera cachedCam;

        // 3D golden compass arrow hovering near player's feet pointing to nearest active objective
        private GameObject compassRoot;
        private Transform compassArrow;

        private Mesh diamondMesh;
        private Mesh arrowMesh;
        private Material matGoldBeam;
        private Material matGoldSolid;
        private Material matCyanBeam;
        private Material matCyanSolid;
        private Material matRoseBeam;
        private Material matRoseSolid;
        private Material matCompassArrow;

        private void Awake()
        {
            diamondMesh = BuildDiamondMesh();
            arrowMesh = BuildArrowMesh();
            CreateMaterials();
            BuildCompassPointer();
        }

        private void OnEnable()
        {
            GameEvents.OnRoomEntered += HandleRoomEntered;
            GameEvents.OnRoomClearedWithTime += HandleRoomCleared;
            GameEvents.OnRunStarted += HandleRunStarted;
        }

        private void OnDisable()
        {
            GameEvents.OnRoomEntered -= HandleRoomEntered;
            GameEvents.OnRoomClearedWithTime -= HandleRoomCleared;
            GameEvents.OnRunStarted -= HandleRunStarted;
        }

        private void Start()
        {
            CacheReferences();
            // If RoomEntered already fired before Start, discover active island immediately
            if (currentIsland == null)
            {
                var controllers = FindObjectsByType<RoomController>();
                foreach (var rc in controllers)
                {
                    if (rc != null && rc.HasEntered && !rc.IsCleared && rc.Island != null)
                    {
                        RebuildMarkersForIsland(rc.Island);
                        break;
                    }
                }
            }
        }

        private void HandleRunStarted(int seed, bool dda)
        {
            ClearMarkers();
            currentIsland = null;
        }

        private void HandleRoomEntered(IslandNode island)
        {
            RebuildMarkersForIsland(island);
        }

        private void HandleRoomCleared(IslandNode island, float clearTime)
        {
            if (island == currentIsland)
            {
                // Keep VictoryChest marker if Boss room, otherwise clear challenge markers
                if (island != null && island.EncounterType == IslandEncounterType.BossSanctum && island.VictoryChest != null)
                {
                    ClearMarkers();
                    AddMarker(
                        island.VictoryChest.transform,
                        new Vector3(0f, 0.2f, 0f),
                        "PETI KEMENANGAN [E]",
                        matGoldBeam, matGoldSolid,
                        () => island.VictoryChest != null && island.VictoryChest.gameObject.activeInHierarchy && island.VictoryChest.CanInteract
                    );
                }
                else
                {
                    ClearMarkers();
                }
            }
        }

        public void RebuildMarkersForIsland(IslandNode island)
        {
            ClearMarkers();
            currentIsland = island;
            if (island == null) return;

            // 1. Sun Beacons (Gold Sky-Beam + Diamond + "NYALAKAN BEACON [E]")
            if (island.SunBeacons != null)
            {
                foreach (var b in island.SunBeacons)
                {
                    if (b == null) continue;
                    SunBeacon beacon = b;
                    AddMarker(
                        beacon.transform,
                        Vector3.zero,
                        "NYALAKAN BEACON [E]",
                        matGoldBeam, matGoldSolid,
                        () => beacon != null && beacon.gameObject.activeInHierarchy && !beacon.IsLit
                    );
                }
            }

            // 2. Storm Crystals (Rose-Magenta Sky-Beam + Diamond + "HANCURKAN KRISTAL!")
            if (island.StormCrystals != null)
            {
                foreach (var c in island.StormCrystals)
                {
                    if (c == null) continue;
                    StormCrystal crystal = c;
                    AddMarker(
                        crystal.transform,
                        Vector3.zero,
                        "HANCURKAN KRISTAL!",
                        matRoseBeam, matRoseSolid,
                        () => crystal != null && crystal.gameObject.activeInHierarchy && !crystal.IsDestroyed
                    );
                }
            }

            // 3. Rune Anchors (Turquoise-Cyan Sky-Beam + Diamond + "AKTIFKAN RUNE [E]")
            if (island.RuneAnchors != null)
            {
                foreach (var a in island.RuneAnchors)
                {
                    if (a == null) continue;
                    RuneAnchor anchor = a;
                    AddMarker(
                        anchor.transform,
                        Vector3.zero,
                        "AKTIFKAN RUNE [E]",
                        matCyanBeam, matCyanSolid,
                        () => anchor != null && anchor.gameObject.activeInHierarchy && !anchor.IsActivated
                    );
                }
            }

            // 4. Wind Sanctuary Zone (Aqua-Gold floating diamond above zone center until completed)
            if (island.EncounterType == IslandEncounterType.WindSanctuary)
            {
                var windChallenge = FindAnyObjectByType<WindSanctuaryChallenge>();
                AddMarker(
                    island.transform,
                    new Vector3(0f, 0.08f, 1.5f),
                    "MASUK LINGKARAN ANGIN",
                    matCyanBeam, matGoldSolid,
                    () => windChallenge != null && !windChallenge.IsCompleted
                );
            }
        }

        private void Update()
        {
            CacheReferences();

            // Check if a newly spawned objective (e.g. Boss Phase 2 Storm Crystals!) appeared on currentIsland
            SyncDynamicObjectives();

            float t = Time.time;
            Transform nearestActiveTarget = null;
            Vector3 nearestPos = Vector3.zero;
            float nearestDistSq = float.MaxValue;

            for (int i = markers.Count - 1; i >= 0; i--)
            {
                var m = markers[i];
                if (m.target == null || m.root == null)
                {
                    if (m.root != null) Destroy(m.root);
                    markers.RemoveAt(i);
                    continue;
                }

                bool active = m.isActiveCheck == null || m.isActiveCheck();
                if (m.root.activeSelf != active)
                    m.root.SetActive(active);

                if (!active) continue;

                Vector3 worldBase = m.target.position + m.worldOffset;
                m.root.transform.position = worldBase;

                // Bobbing & spinning 3D diamond
                if (m.diamond != null)
                {
                    float bob = Mathf.Sin(t * 3.2f + i * 1.1f) * 0.28f;
                    m.diamond.localPosition = new Vector3(0f, 3.65f + bob, 0f);
                    m.diamond.Rotate(0f, 95f * Time.deltaTime, 0f, Space.Self);
                }

                // Pulsing ground highlight ring
                if (m.ring != null)
                {
                    float pulse = 1.0f + Mathf.Sin(t * 4.0f + i) * 0.14f;
                    m.ring.localScale = new Vector3(2.3f * pulse, 0.04f, 2.3f * pulse);
                }

                // Billboard world label facing camera
                if (m.labelCanvas != null && cachedCam != null)
                {
                    m.labelCanvas.rotation = Quaternion.LookRotation(m.labelCanvas.position - cachedCam.transform.position);
                    if (playerTransform != null && m.labelText != null)
                    {
                        float dist = Vector3.Distance(playerTransform.position, worldBase);
                        // Keep crisp readability at both near and far distance
                        float s = Mathf.Clamp(dist * 0.0014f, 0.014f, 0.026f);
                        m.labelCanvas.localScale = Vector3.one * s;
                    }
                }

                if (playerTransform != null)
                {
                    Vector3 delta = worldBase - playerTransform.position;
                    delta.y = 0f;
                    float dSq = delta.sqrMagnitude;
                    if (dSq < nearestDistSq)
                    {
                        nearestDistSq = dSq;
                        nearestActiveTarget = m.target;
                        nearestPos = worldBase;
                    }
                }
            }

            // Update 3D Golden Compass Arrow orbiting around the player toward nearest objective
            UpdateCompassPointer(nearestActiveTarget, nearestPos, nearestDistSq, t);
        }

        private void SyncDynamicObjectives()
        {
            if (currentIsland == null) return;
            // Ensure any StormCrystals spawned dynamically (like Boss Phase 2) get markers too
            if (currentIsland.StormCrystals != null)
            {
                foreach (var c in currentIsland.StormCrystals)
                {
                    if (c == null || c.IsDestroyed || !c.gameObject.activeInHierarchy) continue;
                    bool alreadyTracked = false;
                    for (int i = 0; i < markers.Count; i++)
                    {
                        if (markers[i].target == c.transform) { alreadyTracked = true; break; }
                    }
                    if (!alreadyTracked)
                    {
                        StormCrystal crystal = c;
                        AddMarker(
                            crystal.transform,
                            Vector3.zero,
                            "HANCURKAN KRISTAL!",
                            matRoseBeam, matRoseSolid,
                            () => crystal != null && crystal.gameObject.activeInHierarchy && !crystal.IsDestroyed
                        );
                    }
                }
            }
        }

        private void UpdateCompassPointer(Transform nearestTarget, Vector3 targetPos, float distSq, float t)
        {
            if (compassRoot == null) return;

            bool showCompass = playerTransform != null && nearestTarget != null && distSq > (3.2f * 3.2f);
            if (compassRoot.activeSelf != showCompass)
                compassRoot.SetActive(showCompass);

            if (!showCompass) return;

            Vector3 dir = targetPos - playerTransform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) return;
            dir.Normalize();

            float bob = Mathf.Sin(t * 4.5f) * 0.08f;
            Vector3 desiredPos = playerTransform.position + dir * 1.95f + Vector3.up * (0.48f + bob);
            compassRoot.transform.position = desiredPos;
            compassRoot.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);

            if (compassArrow != null)
            {
                float pulse = 1f + Mathf.Sin(t * 5.2f) * 0.08f;
                compassArrow.localScale = new Vector3(0.55f * pulse, 0.24f, 0.85f * pulse);
            }
        }

        private void AddMarker(Transform target, Vector3 offset, string label, Material beamMat, Material solidMat, System.Func<bool> isActiveCheck)
        {
            var root = new GameObject($"ObjectiveMarker_{target.name}");
            root.transform.SetParent(transform, false);
            root.transform.position = target.position + offset;

            // 1. Tall soft glowing Sky-Beam (13m tall — clearly visible over Sakura trees!)
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "SkyBeam";
            Destroy(beam.GetComponent<Collider>());
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 6.5f, 0f);
            beam.transform.localScale = new Vector3(0.32f, 6.5f, 0.32f);
            beam.GetComponent<Renderer>().sharedMaterial = beamMat;

            // 2. Pulsing glowing ground circle
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "GroundRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            ring.transform.localScale = new Vector3(2.3f, 0.04f, 2.3f);
            ring.GetComponent<Renderer>().sharedMaterial = beamMat;

            // 3. Spinning 3D Octahedron Waypoint Diamond hovering clearly above the object
            var dia = new GameObject("WaypointDiamond");
            dia.transform.SetParent(root.transform, false);
            dia.transform.localPosition = new Vector3(0f, 3.65f, 0f);
            dia.transform.localScale = new Vector3(0.58f, 0.88f, 0.58f);
            dia.AddComponent<MeshFilter>().sharedMesh = diamondMesh;
            dia.AddComponent<MeshRenderer>().sharedMaterial = solidMat;

            // 4. Crisp world-space Ghibli floating pill badge above diamond
            var canvasGo = new GameObject("MarkerLabelCanvas");
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 4.95f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.018f;

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = canvasGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360f, 52f);

            var bgGo = new GameObject("PillBG");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.11f, 0.16f, 0.22f, 0.84f);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(bgGo.transform, false);
            var tmp = txtGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1.0f, 0.94f, 0.68f, 1f);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(10f, 4f);
            txtRt.offsetMax = new Vector2(-10f, -4f);

            markers.Add(new MarkerEntry
            {
                target = target,
                root = root,
                diamond = dia.transform,
                ring = ring.transform,
                labelCanvas = canvasGo.transform,
                labelText = tmp,
                isActiveCheck = isActiveCheck,
                worldOffset = offset
            });
        }

        private void BuildCompassPointer()
        {
            compassRoot = new GameObject("GhibliObjectiveCompass3D");
            compassRoot.transform.SetParent(transform, false);

            var arrowGo = new GameObject("GoldenArrow");
            arrowGo.transform.SetParent(compassRoot.transform, false);
            arrowGo.transform.localScale = new Vector3(0.55f, 0.24f, 0.85f);
            arrowGo.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
            arrowGo.AddComponent<MeshRenderer>().sharedMaterial = matCompassArrow;
            compassArrow = arrowGo.transform;

            compassRoot.SetActive(false);
        }

        private void ClearMarkers()
        {
            for (int i = 0; i < markers.Count; i++)
            {
                if (markers[i].root != null)
                    Destroy(markers[i].root);
            }
            markers.Clear();
            if (compassRoot != null)
                compassRoot.SetActive(false);
        }

        private void CacheReferences()
        {
            if (cachedCam == null) cachedCam = Camera.main;
            if (playerTransform == null)
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) playerTransform = pc.transform;
            }
        }

        private void CreateMaterials()
        {
            matGoldBeam     = CreateBeamMat(new Color(1.00f, 0.86f, 0.34f, 0.32f), new Color(1.00f, 0.82f, 0.24f) * 1.45f);
            matGoldSolid    = CreateSolidGlowMat(new Color(1.00f, 0.88f, 0.38f, 1f), new Color(1.00f, 0.80f, 0.22f) * 1.35f);
            matCyanBeam     = CreateBeamMat(new Color(0.32f, 0.94f, 0.96f, 0.30f), new Color(0.24f, 0.88f, 0.96f) * 1.40f);
            matCyanSolid    = CreateSolidGlowMat(new Color(0.42f, 0.96f, 0.98f, 1f), new Color(0.26f, 0.88f, 0.96f) * 1.35f);
            matRoseBeam     = CreateBeamMat(new Color(1.00f, 0.38f, 0.62f, 0.32f), new Color(1.00f, 0.30f, 0.56f) * 1.45f);
            matRoseSolid    = CreateSolidGlowMat(new Color(1.00f, 0.44f, 0.68f, 1f), new Color(0.98f, 0.30f, 0.58f) * 1.35f);
            matCompassArrow = CreateSolidGlowMat(new Color(1.00f, 0.90f, 0.34f, 1f), new Color(1.00f, 0.78f, 0.18f) * 1.55f);
        }

        private static Material CreateBeamMat(Color baseCol, Color emission)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            m.color = baseCol;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.renderQueue = 3000;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            return m;
        }

        private static Material CreateSolidGlowMat(Color baseCol, Color emission)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(sh);
            m.color = baseCol;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            return m;
        }

        // Crisp 8-faced floating Octahedron Diamond
        private static Mesh BuildDiamondMesh()
        {
            var m = new Mesh { name = "WaypointDiamond" };
            Vector3 top = new Vector3(0f, 0.65f, 0f);
            Vector3 bot = new Vector3(0f, -0.65f, 0f);
            Vector3 f   = new Vector3(0f, 0f, 0.45f);
            Vector3 r   = new Vector3(0.45f, 0f, 0f);
            Vector3 b   = new Vector3(0f, 0f, -0.45f);
            Vector3 l   = new Vector3(-0.45f, 0f, 0f);

            m.vertices = new[] {
                top,f,r,  top,r,b,  top,b,l,  top,l,f,
                bot,r,f,  bot,b,r,  bot,l,b,  bot,f,l
            };
            int[] tris = new int[24];
            for (int i = 0; i < 24; i++) tris[i] = i;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // Crisp 3D chevron arrow pointing toward +Z
        private static Mesh BuildArrowMesh()
        {
            var m = new Mesh { name = "CompassArrow3D" };
            Vector3 tip  = new Vector3(0f, 0f, 0.72f);
            Vector3 wingL= new Vector3(-0.56f, 0f, -0.36f);
            Vector3 wingR= new Vector3( 0.56f, 0f, -0.36f);
            Vector3 notch= new Vector3(0f, 0f, -0.10f);
            Vector3 peak = new Vector3(0f, 0.30f, 0.05f);
            Vector3 keel = new Vector3(0f, -0.18f, 0.05f);

            m.vertices = new[] {
                peak, tip, wingR,  peak, wingR, notch,  peak, notch, wingL,  peak, wingL, tip,
                keel, wingR, tip,  keel, notch, wingR,  keel, wingL, notch,  keel, tip, wingL
            };
            int[] tris = new int[24];
            for (int i = 0; i < 24; i++) tris[i] = i;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
