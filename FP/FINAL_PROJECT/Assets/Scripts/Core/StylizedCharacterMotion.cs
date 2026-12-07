using UnityEngine;
using SkyGate.EnemyAI;

namespace SkyGate.Core
{
    public enum StylizedMotionArchetype
    {
        SkyMageHero = 0,
        CrystalSlime,
        StormCloudWisp,
        GaleBird,
        BlossomGolem,
        CelestialZephyrBoss
    }

    /// <summary>
    /// Smooth procedural motion for Cozy Ghibli stylized character & enemy prefabs:
    /// bouncy slime squish, cloud float + rune halo spin, multi-feather wing flapping,
    /// Laputa golem arm/leg stomp stride, and reactive combat state animations (Windup, Attack, Stunned, Dead).
    /// </summary>
    public class StylizedCharacterMotion : MonoBehaviour
    {
        [SerializeField] private StylizedMotionArchetype archetype = StylizedMotionArchetype.SkyMageHero;
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;
        [SerializeField] private Transform rotatingHalo;
        [SerializeField] private Transform staffPivot;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform secondaryHalo;

        private Vector3 baseLocalPos;
        private Vector3 baseLocalScale;
        private Vector3 lastWorldPos;
        private float phaseOffset;
        private EnemyBrain enemyBrain;
        private float stateTimer;
        private EnemyState lastEnemyState = EnemyState.Patrol;

        public void Configure(
            StylizedMotionArchetype motionType,
            Transform wingL = null,
            Transform wingR = null,
            Transform halo = null,
            Transform staff = null,
            Transform armL = null,
            Transform armR = null,
            Transform legL = null,
            Transform legR = null,
            Transform halo2 = null)
        {
            archetype = motionType;
            leftWing = wingL;
            rightWing = wingR;
            rotatingHalo = halo;
            staffPivot = staff;
            leftArm = armL;
            rightArm = armR;
            leftLeg = legL;
            rightLeg = legR;
            secondaryHalo = halo2;
        }

        private void Awake()
        {
            baseLocalPos = transform.localPosition;
            baseLocalScale = transform.localScale;
            lastWorldPos = transform.position;
            phaseOffset = Random.Range(0f, 6.28f);
            enemyBrain = GetComponentInParent<EnemyBrain>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time + phaseOffset;
            float moveSpeed = dt > 0.0001f
                ? (transform.position - lastWorldPos).magnitude / dt
                : 0f;
            lastWorldPos = transform.position;
            bool isMoving = moveSpeed > 0.25f;

            EnemyState eState = enemyBrain != null ? enemyBrain.CurrentState : EnemyState.Patrol;
            if (eState != lastEnemyState)
            {
                lastEnemyState = eState;
                stateTimer = 0f;
            }
            stateTimer += dt;

            // Smooth defeat shrink & tumble
            if (enemyBrain != null && eState == EnemyState.Dead)
            {
                float d = Mathf.Clamp01(stateTimer / 0.55f);
                float shrink = Mathf.SmoothStep(1f, 0.02f, d);
                transform.localScale = baseLocalScale * shrink;
                transform.localRotation = Quaternion.Euler(d * 65f, d * 140f, d * 25f);
                return;
            }

            Vector3 posOffset = Vector3.zero;
            Vector3 rotEuler = Vector3.zero;
            Vector3 scaleMult = Vector3.one;

            switch (archetype)
            {
                case StylizedMotionArchetype.SkyMageHero:
                {
                    float freq = isMoving ? 10.5f : 2.6f;
                    float amp = isMoving ? 0.09f : 0.03f;
                    posOffset.y = Mathf.Abs(Mathf.Sin(t * freq)) * amp;
                    rotEuler = new Vector3(isMoving ? 6f : 0f, 0f, isMoving ? Mathf.Sin(t * freq) * 4.5f : 0f);
                    if (staffPivot != null)
                        staffPivot.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.5f) * 6f, 0f, -12f);
                    break;
                }

                case StylizedMotionArchetype.CrystalSlime:
                {
                    float freq = isMoving ? 7.8f : 3.2f;
                    float s = Mathf.Sin(t * freq);
                    posOffset.y = Mathf.Max(0f, s) * (isMoving ? 0.36f : 0.11f);
                    scaleMult = new Vector3(1f - s * 0.10f, 1f + s * 0.16f, 1f - s * 0.10f);
                    if (rotatingHalo != null)
                        rotatingHalo.Rotate(0f, 68f * dt, 0f, Space.Self);
                    break;
                }

                case StylizedMotionArchetype.StormCloudWisp:
                {
                    posOffset.y = Mathf.Sin(t * 2.9f) * 0.24f;
                    rotEuler.z = Mathf.Sin(t * 1.9f) * 5f;
                    if (rotatingHalo != null)
                        rotatingHalo.Rotate(0f, 95f * dt, 0f, Space.Self);
                    if (leftArm != null)
                        leftArm.localPosition = new Vector3(-0.78f, 0.85f + Mathf.Sin(t * 3.8f) * 0.12f, 0.25f);
                    if (rightArm != null)
                        rightArm.localPosition = new Vector3(0.78f, 0.85f + Mathf.Cos(t * 3.8f) * 0.12f, 0.25f);
                    break;
                }

                case StylizedMotionArchetype.GaleBird:
                {
                    posOffset.y = Mathf.Sin(t * 4.4f) * 0.26f;
                    rotEuler.x = isMoving ? 10f : Mathf.Sin(t * 2.2f) * 3.5f;
                    float flap = Mathf.Sin(t * (isMoving ? 13.5f : 9.5f)) * 32f;
                    if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 0f, flap);
                    if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
                    if (rotatingHalo != null)
                        rotatingHalo.Rotate(0f, 0f, 90f * dt, Space.Self);
                    break;
                }

                case StylizedMotionArchetype.BlossomGolem:
                {
                    float freq = isMoving ? 5.6f : 1.8f;
                    float swing = Mathf.Sin(t * freq);
                    posOffset.y = Mathf.Abs(swing) * (isMoving ? 0.12f : 0.025f);
                    rotEuler = new Vector3(isMoving ? 5f : 0f, 0f, swing * (isMoving ? 4.8f : 1.4f));

                    float armAngle = isMoving ? swing * 26f : Mathf.Sin(t * 1.8f) * 4f;
                    float legAngle = isMoving ? swing * 24f : 0f;
                    if (leftArm != null) leftArm.localRotation = Quaternion.Euler(armAngle, 0f, 6f);
                    if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-armAngle, 0f, -6f);
                    if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(-legAngle, 0f, 0f);
                    if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(legAngle, 0f, 0f);
                    break;
                }

                case StylizedMotionArchetype.CelestialZephyrBoss:
                {
                    posOffset.y = Mathf.Sin(t * 2.4f) * 0.34f;
                    float flap = Mathf.Sin(t * 5.2f) * 20f;
                    if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 10f, flap);
                    if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, -10f, -flap);
                    if (rotatingHalo != null)
                        rotatingHalo.Rotate(0f, 0f, 48f * dt, Space.Self);
                    if (secondaryHalo != null)
                        secondaryHalo.Rotate(0f, -62f * dt, 0f, Space.Self);
                    break;
                }
            }

            // Reactive combat state juice (Windup charge, Attack lunge, Stun wobble)
            if (enemyBrain != null)
            {
                if (eState == EnemyState.Windup)
                {
                    float w = Mathf.Clamp01(stateTimer / 0.45f);
                    float shake = Mathf.Sin(Time.time * 42f) * 0.05f * w;
                    posOffset.x += shake;
                    posOffset.z -= 0.18f * w;
                    rotEuler.x -= 14f * w;
                    scaleMult = Vector3.Scale(scaleMult, new Vector3(1f + 0.09f * w, 1f - 0.11f * w, 1f + 0.09f * w));
                    if (archetype == StylizedMotionArchetype.BlossomGolem)
                    {
                        if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-75f * w, 0f, 14f);
                        if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-75f * w, 0f, -14f);
                    }
                }
                else if (eState == EnemyState.Attack)
                {
                    float a = Mathf.Clamp01(stateTimer / 0.20f);
                    float punch = Mathf.Sin(a * Mathf.PI);
                    posOffset.z += 0.42f * punch;
                    rotEuler.x += 18f * punch;
                    if (archetype == StylizedMotionArchetype.BlossomGolem)
                    {
                        if (leftArm != null) leftArm.localRotation = Quaternion.Euler(50f * punch, 0f, 4f);
                        if (rightArm != null) rightArm.localRotation = Quaternion.Euler(50f * punch, 0f, -4f);
                    }
                }
                else if (eState == EnemyState.Stunned)
                {
                    rotEuler.z += Mathf.Sin(Time.time * 12f) * 14f;
                    rotEuler.x += 10f;
                }
            }

            transform.localPosition = baseLocalPos + posOffset;
            transform.localRotation = Quaternion.Euler(rotEuler);
            transform.localScale = Vector3.Scale(baseLocalScale, scaleMult);
        }
    }
}
