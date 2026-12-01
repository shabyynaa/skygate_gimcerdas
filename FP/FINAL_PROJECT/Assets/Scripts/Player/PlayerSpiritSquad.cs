using System.Collections.Generic;
using UnityEngine;
using SkyGate.Core;
using SkyGate.EnemyAI;

namespace SkyGate.Player
{
    /// <summary>
    /// Visual Multiplier mechanic for SkyGate Tactics:
    /// Spawns glowing Ghibli Sky Spirit companions that orbit the Sky Mage and
    /// automatically fire shimmering sky-magic bolts at nearby enemies.
    /// Spirit count grows via MathGate choices (+1, +2, x2) up to maxSpirits.
    /// </summary>
    public class PlayerSpiritSquad : MonoBehaviour
    {
        [Header("Squad Configuration")]
        [SerializeField] private int startingSpirits = 1;
        [SerializeField] private int maxSpirits = 8;
        [SerializeField] private float orbitRadius = 1.65f;
        [SerializeField] private float orbitHeight = 1.35f;
        [SerializeField] private float orbitSpeed = 78f;
        [SerializeField] private float autoFireInterval = 2.15f;
        [SerializeField] private float attackRange = 13.5f;
        [SerializeField] private float boltSpeed = 24f;
        [SerializeField] private float passiveDamageScale = 0.22f;
        [SerializeField] private float activeBurstDamageScale = 0.50f;
        [SerializeField] private float burstCooldown = 0.28f;

        private readonly List<Transform> spiritVisuals = new List<Transform>();
        private readonly List<ActiveSpiritBolt> activeBolts = new List<ActiveSpiritBolt>();

        private int spiritCount = 1;
        private int overflowBonusATK = 0;
        private float orbitAngle;
        private float fireTimer;
        private float nextBurstTime;
        private PlayerStats stats;
        private HealthComponent health;
        private Material spiritCoreMat;
        private Material spiritHaloMat;
        private Material spiritEyeMat;
        private Material spiritBlushMat;
        private Material boltMat;

        private struct ActiveSpiritBolt
        {
            public Transform visual;
            public EnemyBrain target;
            public Vector3 lastTargetPos;
            public float damage;
            public float lifetime;
        }

        public int SpiritCount => spiritCount;
        public int OverflowBonusATK => overflowBonusATK;

        private void Awake()
        {
            stats = GetComponent<PlayerStats>();
            health = GetComponent<HealthComponent>();
            EnsureMaterials();
            SetSpiritCountInternal(Mathf.Max(1, startingSpirits));
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerAttackSwung += HandlePlayerAttackBurst;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerAttackSwung -= HandlePlayerAttackBurst;
        }

        public void ResetForNewRun()
        {
            overflowBonusATK = 0;
            ClearBolts();
            SetSpiritCountInternal(Mathf.Max(1, startingSpirits));
        }

        public void AddSpirits(int delta)
        {
            if (delta == 0) return;
            int rawTarget = spiritCount + delta;
            if (rawTarget > maxSpirits)
            {
                int overflow = rawTarget - maxSpirits;
                overflowBonusATK += overflow * 3;
                rawTarget = maxSpirits;
            }
            SetSpiritCountInternal(Mathf.Clamp(rawTarget, 1, maxSpirits));
        }

        public void MultiplySpirits(float multiplier)
        {
            if (multiplier <= 0.01f) return;
            int rawTarget = Mathf.Max(1, Mathf.RoundToInt(spiritCount * multiplier));
            if (rawTarget > maxSpirits)
            {
                int overflow = rawTarget - maxSpirits;
                overflowBonusATK += overflow * 3;
                rawTarget = maxSpirits;
            }
            SetSpiritCountInternal(Mathf.Clamp(rawTarget, 1, maxSpirits));
        }

        private void SetSpiritCountInternal(int targetCount)
        {
            spiritCount = Mathf.Clamp(targetCount, 1, maxSpirits);
            RebuildSpiritVisuals();
        }

        private void EnsureMaterials()
        {
            if (spiritCoreMat != null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            spiritCoreMat = new Material(shader);
            spiritCoreMat.color = new Color(0.45f, 0.96f, 0.96f, 1f);
            spiritCoreMat.SetColor("_BaseColor", new Color(0.45f, 0.96f, 0.96f, 1f));
            spiritCoreMat.EnableKeyword("_EMISSION");
            spiritCoreMat.SetColor("_EmissionColor", new Color(0.28f, 0.88f, 0.95f) * 1.15f);

            spiritHaloMat = new Material(shader);
            spiritHaloMat.color = new Color(1.0f, 0.86f, 0.38f, 1f);
            spiritHaloMat.SetColor("_BaseColor", new Color(1.0f, 0.86f, 0.38f, 1f));
            spiritHaloMat.EnableKeyword("_EMISSION");
            spiritHaloMat.SetColor("_EmissionColor", new Color(1.0f, 0.80f, 0.22f) * 1.1f);

            spiritEyeMat = new Material(shader);
            spiritEyeMat.color = new Color(0.12f, 0.10f, 0.18f, 1f);
            spiritEyeMat.SetColor("_BaseColor", new Color(0.12f, 0.10f, 0.18f, 1f));

            spiritBlushMat = new Material(shader);
            spiritBlushMat.color = new Color(1.0f, 0.62f, 0.74f, 1f);
            spiritBlushMat.SetColor("_BaseColor", new Color(1.0f, 0.62f, 0.74f, 1f));

            boltMat = new Material(shader);
            boltMat.color = new Color(0.75f, 0.98f, 1.0f, 1f);
            boltMat.SetColor("_BaseColor", new Color(0.75f, 0.98f, 1.0f, 1f));
            boltMat.EnableKeyword("_EMISSION");
            boltMat.SetColor("_EmissionColor", new Color(0.45f, 0.92f, 1.0f) * 1.6f);
        }

        private void RebuildSpiritVisuals()
        {
            EnsureMaterials();
            while (spiritVisuals.Count > spiritCount)
            {
                int last = spiritVisuals.Count - 1;
                if (spiritVisuals[last] != null) Destroy(spiritVisuals[last].gameObject);
                spiritVisuals.RemoveAt(last);
            }

            while (spiritVisuals.Count < spiritCount)
            {
                int idx = spiritVisuals.Count;
                GameObject sp = new GameObject($"SkySpirit_{idx + 1}");
                sp.transform.SetParent(transform, false);

                // Cute luminous teardrop sprite body
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                body.name = "SpiritBody";
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(sp.transform, false);
                body.transform.localScale = new Vector3(0.30f, 0.32f, 0.30f);
                body.GetComponent<Renderer>().sharedMaterial = spiritCoreMat;

                // Two tiny cute ear/wing fins + expressive eyes & rosy blush cheeks (matching Ghibli concept art!)
                foreach (float side in new[] { -1f, 1f })
                {
                    GameObject fin = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    fin.name = side < 0 ? "WingL" : "WingR";
                    Destroy(fin.GetComponent<Collider>());
                    fin.transform.SetParent(sp.transform, false);
                    fin.transform.localPosition = new Vector3(side * 0.14f, 0.14f, -0.02f);
                    fin.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 32f);
                    fin.transform.localScale = new Vector3(0.08f, 0.13f, 0.06f);
                    fin.GetComponent<Renderer>().sharedMaterial = spiritHaloMat;

                    GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    eye.name = side < 0 ? "EyeL" : "EyeR";
                    Destroy(eye.GetComponent<Collider>());
                    eye.transform.SetParent(sp.transform, false);
                    eye.transform.localPosition = new Vector3(side * 0.065f, 0.02f, 0.135f);
                    eye.transform.localScale = new Vector3(0.045f, 0.055f, 0.03f);
                    eye.GetComponent<Renderer>().sharedMaterial = spiritEyeMat;

                    GameObject blush = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    blush.name = side < 0 ? "BlushL" : "BlushR";
                    Destroy(blush.GetComponent<Collider>());
                    blush.transform.SetParent(sp.transform, false);
                    blush.transform.localPosition = new Vector3(side * 0.105f, -0.02f, 0.125f);
                    blush.transform.localScale = new Vector3(0.045f, 0.025f, 0.025f);
                    blush.GetComponent<Renderer>().sharedMaterial = spiritBlushMat;
                }

                // Golden trailing starlight ring
                GameObject halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                halo.name = "SpiritHalo";
                Destroy(halo.GetComponent<Collider>());
                halo.transform.SetParent(sp.transform, false);
                halo.transform.localPosition = new Vector3(0f, -0.15f, 0f);
                halo.transform.localScale = new Vector3(0.34f, 0.025f, 0.34f);
                halo.GetComponent<Renderer>().sharedMaterial = spiritHaloMat;

                spiritVisuals.Add(sp.transform);
            }
        }

        private void Update()
        {
            if (health != null && !health.IsAlive)
            {
                UpdateBolts();
                return;
            }

            orbitAngle += orbitSpeed * Time.deltaTime;
            int count = spiritVisuals.Count;
            for (int i = 0; i < count; i++)
            {
                Transform sp = spiritVisuals[i];
                if (sp == null) continue;
                float angleRad = (orbitAngle + i * (360f / Mathf.Max(1, count))) * Mathf.Deg2Rad;
                float bob = Mathf.Sin(Time.time * 3.4f + i * 1.15f) * 0.18f;
                Vector3 localPos = new Vector3(
                    Mathf.Cos(angleRad) * orbitRadius,
                    orbitHeight + bob,
                    Mathf.Sin(angleRad) * orbitRadius
                );
                sp.localPosition = localPos;
                sp.localRotation = Quaternion.Euler(0f, -angleRad * Mathf.Rad2Deg + 90f, 0f);
            }

            float cdMult = stats != null ? stats.AttackCooldownMultiplier : 1f;
            fireTimer -= Time.deltaTime;
            if (fireTimer <= 0f)
            {
                // Light passive chip fire (cannot AFK-solo rooms; active LMB swings unleash full Spirit Volley!)
                fireTimer = Mathf.Max(0.85f, autoFireInterval * cdMult);
                FireSpiritVolley(1, passiveDamageScale);
            }

            UpdateBolts();
        }

        private void HandlePlayerAttackBurst()
        {
            if (health != null && !health.IsAlive) return;
            if (Time.time < nextBurstTime) return;
            nextBurstTime = Time.time + burstCooldown;
            // Synchronized Burst Volley: ALL active Sky Spirits fire together on every LMB attack!
            FireSpiritVolley(spiritVisuals.Count, activeBurstDamageScale);
        }

        private void FireSpiritVolley(int maxShots, float dmgScale)
        {
            if (spiritVisuals.Count == 0) return;

            EnemyBrain[] allEnemies = FindObjectsByType<EnemyBrain>();
            if (allEnemies == null || allEnemies.Length == 0) return;

            List<EnemyBrain> candidates = new List<EnemyBrain>();
            Vector3 myPos = transform.position;
            float rangeSq = attackRange * attackRange;

            for (int i = 0; i < allEnemies.Length; i++)
            {
                EnemyBrain eb = allEnemies[i];
                if (eb == null || !eb.gameObject.activeInHierarchy) continue;
                if (eb.Health == null || !eb.Health.IsAlive) continue;
                float dSq = (eb.transform.position - myPos).sqrMagnitude;
                if (dSq <= rangeSq)
                    candidates.Add(eb);
            }

            if (candidates.Count == 0) return;

            candidates.Sort((a, b) =>
                (a.transform.position - myPos).sqrMagnitude.CompareTo((b.transform.position - myPos).sqrMagnitude));

            float baseAtk = (stats != null ? stats.ATK : 18f) + overflowBonusATK;
            float dmg = Mathf.Max(3f, Mathf.Round(baseAtk * dmgScale));

            int shots = Mathf.Min(maxShots, spiritVisuals.Count);
            for (int i = 0; i < shots; i++)
            {
                Transform shooter = spiritVisuals[(Time.frameCount + i) % spiritVisuals.Count];
                if (shooter == null) continue;
                EnemyBrain target = candidates[i % candidates.Count];
                SpawnBolt(shooter.position, target, dmg);
            }
        }

        private void SpawnBolt(Vector3 origin, EnemyBrain target, float damage)
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "SkySpiritBolt";
            Destroy(b.GetComponent<Collider>());
            b.transform.position = origin;
            b.transform.localScale = new Vector3(0.22f, 0.22f, 0.42f);
            b.GetComponent<Renderer>().sharedMaterial = boltMat;

            activeBolts.Add(new ActiveSpiritBolt
            {
                visual = b.transform,
                target = target,
                lastTargetPos = target.transform.position + Vector3.up * 1.0f,
                damage = damage,
                lifetime = 1.4f
            });
        }

        private void UpdateBolts()
        {
            for (int i = activeBolts.Count - 1; i >= 0; i--)
            {
                ActiveSpiritBolt bolt = activeBolts[i];
                bolt.lifetime -= Time.deltaTime;
                if (bolt.visual == null || bolt.lifetime <= 0f)
                {
                    if (bolt.visual != null) Destroy(bolt.visual.gameObject);
                    activeBolts.RemoveAt(i);
                    continue;
                }

                if (bolt.target != null && bolt.target.Health != null && bolt.target.Health.IsAlive)
                {
                    bolt.lastTargetPos = bolt.target.transform.position + Vector3.up * 1.0f;
                }

                Vector3 delta = bolt.lastTargetPos - bolt.visual.position;
                float dist = delta.magnitude;
                float step = boltSpeed * Time.deltaTime;

                if (dist <= step + 0.35f)
                {
                    if (bolt.target != null && bolt.target.Health != null && bolt.target.Health.IsAlive)
                    {
                        Vector3 hitDir = delta.sqrMagnitude > 0.001f ? delta.normalized : transform.forward;
                        hitDir.y = 0f;
                        if (hitDir.sqrMagnitude < 0.001f) hitDir = transform.forward;
                        DamageInfo info = new DamageInfo
                        {
                            amount = bolt.damage,
                            sourcePosition = transform.position,
                            knockbackDirection = hitDir.normalized,
                            knockbackForce = 1.5f,
                            isCritical = false,
                            bypassArmor = false,
                            instigator = gameObject
                        };
                        bolt.target.Health.TakeDamage(info);
                    }
                    Destroy(bolt.visual.gameObject);
                    activeBolts.RemoveAt(i);
                }
                else
                {
                    bolt.visual.position += (delta / dist) * step;
                    bolt.visual.rotation = Quaternion.LookRotation(delta / dist, Vector3.up);
                    activeBolts[i] = bolt;
                }
            }
        }

        private void ClearBolts()
        {
            for (int i = 0; i < activeBolts.Count; i++)
            {
                if (activeBolts[i].visual != null) Destroy(activeBolts[i].visual.gameObject);
            }
            activeBolts.Clear();
        }
    }
}
