using System.Collections;
using UnityEngine;
using SkyGate.Core;
using SkyGate.EnemyAI;
using SkyGate.MathGate;
using SkyGate.Player;
using SkyGate.World;

namespace SkyGate.VFX
{
    /// <summary>
    /// Studio Ghibli Visual Effects Director:
    /// Spawns painterly emerald-gold slash arcs, breeze dodge rings, starlight hit bursts,
    /// rising spirit defeat poofs, MathGate light beams, island clear fountains,
    /// subtle meadow footstep puffs, and ambient drifting sakura petals & fireflies.
    /// </summary>
    public class GhibliVFXManager : MonoBehaviour
    {
        [Header("Atmosphere Settings")]
        [SerializeField] private bool enableAmbientParticles = true;
        [SerializeField] private bool enableFootstepPuffs = true;

        private Transform playerTransform;
        private CharacterController playerController;
        private float footstepTimer;

        private Material matSoftParticle;
        private Material matEmeraldGlow;
        private Material matGoldGlow;
        private Material matSakuraGlow;
        private Material matDustSoft;

        private Mesh crescentArcMesh;
        private Mesh smoothRingMesh;

        private ParticleSystem ambientSakuraPS;
        private ParticleSystem ambientFireflyPS;

        private void Awake()
        {
            CreateSharedMaterials();
            crescentArcMesh = BuildCrescentSlashMesh();
            smoothRingMesh = BuildSmoothRingMesh();
        }

        private void Start()
        {
            CachePlayer();
            if (enableAmbientParticles)
            {
                CreateAmbientSystems();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerAttackSwung += HandleAttackSwung;
            GameEvents.OnPlayerDodgeStarted += HandleDodgeStarted;
            GameEvents.OnEnemyDamaged += HandleEnemyDamaged;
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
            GameEvents.OnRoomClearedWithTime += HandleRoomCleared;
            GameEvents.OnMathGateChosen += HandleGateChosen;
            GameEvents.OnBossDefeated += HandleBossDefeated;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerAttackSwung -= HandleAttackSwung;
            GameEvents.OnPlayerDodgeStarted -= HandleDodgeStarted;
            GameEvents.OnEnemyDamaged -= HandleEnemyDamaged;
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
            GameEvents.OnRoomClearedWithTime -= HandleRoomCleared;
            GameEvents.OnMathGateChosen -= HandleGateChosen;
            GameEvents.OnBossDefeated -= HandleBossDefeated;
        }

        private void CachePlayer()
        {
            if (playerTransform != null) return;
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null)
            {
                playerTransform = pc.transform;
                playerController = pc.GetComponent<CharacterController>();
            }
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                CachePlayer();
                if (playerTransform == null) return;
            }

            // Keep ambient Ghibli sakura & fireflies centered gently around the player
            Vector3 anchor = playerTransform.position + Vector3.up * 4.5f;
            if (ambientSakuraPS != null) ambientSakuraPS.transform.position = anchor;
            if (ambientFireflyPS != null) ambientFireflyPS.transform.position = playerTransform.position + Vector3.up * 1.8f;

            // Subtle meadow dust puffs while running
            if (enableFootstepPuffs && playerController != null)
            {
                Vector3 horizVel = playerController.velocity;
                horizVel.y = 0f;
                if (playerController.isGrounded && horizVel.sqrMagnitude > 2.2f)
                {
                    footstepTimer -= Time.deltaTime;
                    if (footstepTimer <= 0f)
                    {
                        footstepTimer = 0.26f;
                        SpawnDustPuff(playerTransform.position + Vector3.up * 0.14f - playerTransform.forward * 0.35f);
                    }
                }
            }
        }

        // ==================== EVENT HANDLERS ====================

        private void HandleAttackSwung()
        {
            CachePlayer();
            if (playerTransform == null) return;

            // 1. Sweeping luminous emerald-gold crescent slash arc
            StartCoroutine(SlashArcRoutine(playerTransform.position + Vector3.up * 1.45f, playerTransform.rotation));

            // 2. Crisp burst of wind sparkles & drifting sakura petals forward
            Vector3 burstPos = playerTransform.position + Vector3.up * 1.45f + playerTransform.forward * 1.35f;
            SpawnSparkBurst(burstPos, new Color(0.42f, 0.96f, 0.86f), new Color(1.0f, 0.86f, 0.42f), 14, 5.2f, 0.34f);
        }

        private void HandleDodgeStarted()
        {
            CachePlayer();
            if (playerTransform == null) return;

            Vector3 footPos = playerTransform.position + Vector3.up * 0.22f;
            StartCoroutine(ExpandingRingRoutine(footPos, matEmeraldGlow, 0.6f, 3.2f, 0.34f));
            SpawnSparkBurst(playerTransform.position + Vector3.up * 1.1f, new Color(0.55f, 0.96f, 0.98f), new Color(0.99f, 0.72f, 0.84f), 18, 6.0f, 0.42f);
        }

        private void HandleEnemyDamaged(EnemyBrain enemy, DamageInfo info, bool wasStunned)
        {
            if (enemy == null) return;
            Vector3 hitPos = enemy.transform.position + Vector3.up * 1.25f;
            bool heavy = info.isCritical || wasStunned;
            Color primary = heavy ? new Color(1.0f, 0.84f, 0.28f) : new Color(0.45f, 0.95f, 0.98f);
            Color secondary = heavy ? new Color(1.0f, 0.56f, 0.68f) : new Color(1.0f, 0.92f, 0.55f);

            SpawnSparkBurst(hitPos, primary, secondary, heavy ? 22 : 12, heavy ? 7.2f : 4.8f, heavy ? 0.42f : 0.28f);
            if (heavy)
            {
                StartCoroutine(ExpandingRingRoutine(enemy.transform.position + Vector3.up * 0.35f, matGoldGlow, 0.5f, 3.4f, 0.32f));
            }
        }

        private void HandleEnemyKilled(EnemyBrain enemy)
        {
            if (enemy == null) return;
            Vector3 pos = enemy.transform.position + Vector3.up * 1.0f;
            // Joyful Ghibli spirit pop + rising luminous motes & petals
            SpawnSparkBurst(pos, new Color(0.88f, 0.78f, 1.0f), new Color(0.52f, 0.98f, 0.90f), 26, 5.5f, 0.68f, upwardLift: 3.4f);
            StartCoroutine(ExpandingRingRoutine(enemy.transform.position + Vector3.up * 0.25f, matSakuraGlow, 0.4f, 3.6f, 0.42f));
        }

        private void HandleRoomCleared(IslandNode node, float clearTime)
        {
            CachePlayer();
            Vector3 pos = playerTransform != null ? playerTransform.position : Vector3.zero;
            StartCoroutine(LightPillarRoutine(pos, matGoldGlow, 2.2f, 1.35f));
            SpawnSparkBurst(pos + Vector3.up * 1.4f, new Color(1.0f, 0.86f, 0.38f), new Color(0.99f, 0.72f, 0.84f), 42, 7.5f, 1.15f, upwardLift: 4.5f);
        }

        private void HandleGateChosen(MathGateDoor door, bool isRisky)
        {
            CachePlayer();
            Vector3 pos = playerTransform != null ? playerTransform.position : (door != null ? door.transform.position : Vector3.zero);
            Material beamMat = isRisky ? matSakuraGlow : matEmeraldGlow;
            Color c1 = isRisky ? new Color(1.0f, 0.62f, 0.72f) : new Color(0.38f, 0.96f, 0.84f);
            Color c2 = new Color(1.0f, 0.88f, 0.42f);

            StartCoroutine(LightPillarRoutine(pos, beamMat, 1.85f, 0.95f));
            SpawnSparkBurst(pos + Vector3.up * 1.2f, c1, c2, 30, 6.2f, 0.85f, upwardLift: 3.8f);
        }

        private void HandleBossDefeated()
        {
            CachePlayer();
            Vector3 pos = playerTransform != null ? playerTransform.position : Vector3.zero;
            StartCoroutine(LightPillarRoutine(pos, matGoldGlow, 3.2f, 2.0f));
            SpawnSparkBurst(pos + Vector3.up * 1.8f, new Color(1.0f, 0.86f, 0.34f), new Color(0.45f, 0.96f, 0.98f), 60, 9.5f, 1.6f, upwardLift: 5.2f);
        }

        // ==================== VFX COROUTINES & PARTICLES ====================

        private IEnumerator SlashArcRoutine(Vector3 origin, Quaternion facing)
        {
            var arcRoot = new GameObject("VFX_GhibliSlashArc");
            arcRoot.transform.SetPositionAndRotation(origin, facing);

            // Inner glowing emerald wind crescent + outer golden glint rim (true curved tapered mesh!)
            var inner = new GameObject("CrescentMain");
            inner.transform.SetParent(arcRoot.transform, false);
            inner.AddComponent<MeshFilter>().sharedMesh = crescentArcMesh;
            inner.AddComponent<MeshRenderer>().sharedMaterial = matEmeraldGlow;

            var outer = new GameObject("CrescentGoldRim");
            outer.transform.SetParent(arcRoot.transform, false);
            outer.transform.localScale = new Vector3(1.06f, 0.7f, 1.06f);
            outer.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            outer.AddComponent<MeshFilter>().sharedMesh = crescentArcMesh;
            outer.AddComponent<MeshRenderer>().sharedMaterial = matGoldGlow;

            float elapsed = 0f;
            const float dur = 0.22f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                arcRoot.transform.rotation = facing * Quaternion.Euler(0f, Mathf.Lerp(-55f, 58f, u), -14f);
                float env = Mathf.Sin(u * Mathf.PI);
                float spread = 0.85f + u * 0.45f;
                arcRoot.transform.localScale = new Vector3(spread, Mathf.Max(0.05f, env), spread);
                yield return null;
            }

            Destroy(arcRoot);
        }

        private IEnumerator ExpandingRingRoutine(Vector3 pos, Material mat, float startScale, float endScale, float dur)
        {
            var ring = new GameObject("VFX_WindRing");
            ring.transform.position = pos;
            ring.AddComponent<MeshFilter>().sharedMesh = smoothRingMesh;
            ring.AddComponent<MeshRenderer>().sharedMaterial = mat;

            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - (1f - u) * (1f - u);
                float s = Mathf.Lerp(startScale, endScale, ease);
                float yThick = Mathf.Lerp(1.0f, 0.06f, u);
                ring.transform.localScale = new Vector3(s, yThick, s);
                ring.transform.Rotate(0f, 160f * Time.deltaTime, 0f);
                yield return null;
            }

            Destroy(ring);
        }

        private IEnumerator LightPillarRoutine(Vector3 pos, Material mat, float maxRadius, float dur)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "VFX_BlessingPillar";
            Destroy(pillar.GetComponent<Collider>());
            pillar.transform.position = pos + Vector3.up * 5.0f;
            pillar.GetComponent<Renderer>().sharedMaterial = mat;

            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float env = Mathf.Sin(u * Mathf.PI);
                float r = Mathf.Lerp(maxRadius * 0.35f, maxRadius, u) * Mathf.Max(0.05f, env);
                pillar.transform.localScale = new Vector3(r, 5.2f, r);
                yield return null;
            }

            Destroy(pillar);
        }

        private void SpawnDustPuff(Vector3 pos)
        {
            StartCoroutine(DustPuffRoutine(pos));
        }

        private IEnumerator DustPuffRoutine(Vector3 pos)
        {
            var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            puff.name = "VFX_FootDust";
            Destroy(puff.GetComponent<Collider>());
            puff.transform.position = pos + new Vector3(Random.Range(-0.18f, 0.18f), 0f, Random.Range(-0.18f, 0.18f));
            puff.GetComponent<Renderer>().sharedMaterial = matDustSoft;

            float elapsed = 0f;
            const float dur = 0.34f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float s = Mathf.Lerp(0.14f, 0.38f, u) * (1f - u * 0.85f);
                puff.transform.position += Vector3.up * (0.45f * Time.deltaTime);
                puff.transform.localScale = Vector3.one * Mathf.Max(0.01f, s);
                yield return null;
            }

            Destroy(puff);
        }

        private void SpawnSparkBurst(Vector3 pos, Color c1, Color c2, int count, float speed, float lifetime, float upwardLift = 1.2f)
        {
            var go = new GameObject("VFX_GhibliBurst");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = lifetime + 0.1f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.65f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.36f);
            main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
            main.gravityModifier = -upwardLift * 0.14f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.32f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.sharedMaterial = matSoftParticle;
            rend.renderMode = ParticleSystemRenderMode.Billboard;

            ps.Play();
        }

        private void CreateAmbientSystems()
        {
            // 1. Drifting Ghibli Sakura Petals
            var sakuraGo = new GameObject("VFX_AmbientSakuraPetals");
            sakuraGo.transform.SetParent(transform, false);
            ambientSakuraPS = sakuraGo.AddComponent<ParticleSystem>();
            ambientSakuraPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var sm = ambientSakuraPS.main;
            sm.loop = true;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.30f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.76f, 0.86f, 0.90f), new Color(1.0f, 0.92f, 0.95f, 0.85f));
            sm.gravityModifier = 0.045f;
            sm.maxParticles = 65;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;

            var se = ambientSakuraPS.emission;
            se.rateOverTime = 9f;

            var ss = ambientSakuraPS.shape;
            ss.shapeType = ParticleSystemShapeType.Box;
            ss.scale = new Vector3(26f, 5f, 26f);

            var sv = ambientSakuraPS.velocityOverLifetime;
            sv.enabled = true;
            sv.x = new ParticleSystem.MinMaxCurve(0.65f, 1.35f);
            sv.y = new ParticleSystem.MinMaxCurve(-0.35f, -0.10f);
            sv.z = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);

            var sr = sakuraGo.GetComponent<ParticleSystemRenderer>();
            sr.sharedMaterial = matSoftParticle;
            ambientSakuraPS.Play();

            // 2. Warm Golden Sunlit Fireflies / Sky Motes
            var fireGo = new GameObject("VFX_AmbientGoldenFireflies");
            fireGo.transform.SetParent(transform, false);
            ambientFireflyPS = fireGo.AddComponent<ParticleSystem>();
            ambientFireflyPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var fm = ambientFireflyPS.main;
            fm.loop = true;
            fm.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 5.8f);
            fm.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
            fm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            fm.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.92f, 0.46f, 0.85f), new Color(0.58f, 0.98f, 0.92f, 0.80f));
            fm.maxParticles = 45;
            fm.simulationSpace = ParticleSystemSimulationSpace.World;

            var fe = ambientFireflyPS.emission;
            fe.rateOverTime = 7f;

            var fs = ambientFireflyPS.shape;
            fs.shapeType = ParticleSystemShapeType.Box;
            fs.scale = new Vector3(22f, 4.5f, 22f);

            var fsz = ambientFireflyPS.sizeOverLifetime;
            fsz.enabled = true;
            var bell = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.35f, 1f), new Keyframe(0.75f, 0.85f), new Keyframe(1f, 0f));
            fsz.size = new ParticleSystem.MinMaxCurve(1f, bell);

            var fr = fireGo.GetComponent<ParticleSystemRenderer>();
            fr.sharedMaterial = matSoftParticle;
            ambientFireflyPS.Play();
        }

        private void CreateSharedMaterials()
        {
            // Sprites/Default natively supports soft alpha-blended circular glow textures & vertex colors in URP with zero square edges
            Shader particleShader = Shader.Find("Sprites/Default");
            if (particleShader == null) particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            matSoftParticle = new Material(particleShader);
            matSoftParticle.mainTexture = CreateSoftGlowTexture();
            if (matSoftParticle.HasProperty("_BaseMap")) matSoftParticle.SetTexture("_BaseMap", matSoftParticle.mainTexture);

            matEmeraldGlow = CreateGlowMat(new Color(0.34f, 0.96f, 0.85f, 0.88f), new Color(0.24f, 0.94f, 0.82f) * 1.55f);
            matGoldGlow    = CreateGlowMat(new Color(1.00f, 0.88f, 0.40f, 0.88f), new Color(1.00f, 0.82f, 0.28f) * 1.60f);
            matSakuraGlow  = CreateGlowMat(new Color(1.00f, 0.70f, 0.82f, 0.85f), new Color(0.98f, 0.58f, 0.74f) * 1.40f);
            matDustSoft    = CreateGlowMat(new Color(0.94f, 0.92f, 0.82f, 0.62f), new Color(0.45f, 0.50f, 0.38f) * 0.25f);
        }

        private static Mesh BuildCrescentSlashMesh()
        {
            var m = new Mesh { name = "GhibliCrescentSlash" };
            int segs = 18;
            var verts = new Vector3[(segs + 1) * 2];
            var tris = new int[segs * 12]; // double-sided

            float innerR = 1.25f;
            float maxWidth = 0.62f;

            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float ang = Mathf.Lerp(-68f, 68f, u) * Mathf.Deg2Rad;
                // Smooth tapered crescent profile (pointed tips at both ends, widest in middle)
                float taper = Mathf.Sin(u * Mathf.PI);
                float rIn = innerR + (1f - taper) * 0.20f;
                float rOut = innerR + taper * maxWidth;
                float s = Mathf.Sin(ang);
                float c = Mathf.Cos(ang);

                verts[i * 2]     = new Vector3(s * rIn,  0f, c * rIn);
                verts[i * 2 + 1] = new Vector3(s * rOut, 0.04f * taper, c * rOut);
            }

            int ti = 0;
            for (int i = 0; i < segs; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                // Top face
                tris[ti++] = a; tris[ti++] = b; tris[ti++] = d;
                tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
                // Bottom face
                tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
            }

            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildSmoothRingMesh()
        {
            var m = new Mesh { name = "GhibliSmoothWindRing" };
            int segs = 28;
            var verts = new Vector3[(segs + 1) * 2];
            var tris = new int[segs * 12];

            float rIn = 0.44f;
            float rOut = 0.56f;
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2]     = new Vector3(c * rIn,  0.03f, s * rIn);
                verts[i * 2 + 1] = new Vector3(c * rOut, 0.00f, s * rOut);
            }

            int ti = 0;
            for (int i = 0; i < segs; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
                tris[ti++] = a; tris[ti++] = b; tris[ti++] = d;
                tris[ti++] = a; tris[ti++] = d; tris[ti++] = c;
                tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
                tris[ti++] = a; tris[ti++] = c; tris[ti++] = d;
            }

            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Material CreateGlowMat(Color baseCol, Color emission)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            var m = new Material(sh);
            m.color = baseCol;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            return m;
        }

        private static Texture2D CreateSoftGlowTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - dist);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
