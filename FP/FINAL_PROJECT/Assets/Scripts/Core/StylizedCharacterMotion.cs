using UnityEngine;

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
    /// Smooth procedural motion for Cozy Ghibli stylized character prefabs
    /// (bouncy slime squish, cloud float + halo spin, wing flapping, golem sway, Sky Mage walk bob).
    /// </summary>
    public class StylizedCharacterMotion : MonoBehaviour
    {
        [SerializeField] private StylizedMotionArchetype archetype = StylizedMotionArchetype.SkyMageHero;
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;
        [SerializeField] private Transform rotatingHalo;
        [SerializeField] private Transform staffPivot;

        private Vector3 baseLocalPos;
        private Vector3 baseLocalScale;
        private Vector3 lastWorldPos;
        private float phaseOffset;

        public void Configure(
            StylizedMotionArchetype motionType,
            Transform wingL = null,
            Transform wingR = null,
            Transform halo = null,
            Transform staff = null)
        {
            archetype = motionType;
            leftWing = wingL;
            rightWing = wingR;
            rotatingHalo = halo;
            staffPivot = staff;
        }

        private void Awake()
        {
            baseLocalPos = transform.localPosition;
            baseLocalScale = transform.localScale;
            lastWorldPos = transform.position;
            phaseOffset = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            float t = Time.time + phaseOffset;
            float moveSpeed = Time.deltaTime > 0.0001f
                ? (transform.position - lastWorldPos).magnitude / Time.deltaTime
                : 0f;
            lastWorldPos = transform.position;
            bool isMoving = moveSpeed > 0.25f;

            switch (archetype)
            {
                case StylizedMotionArchetype.SkyMageHero:
                {
                    float freq = isMoving ? 10.5f : 2.6f;
                    float amp = isMoving ? 0.09f : 0.03f;
                    transform.localPosition = baseLocalPos + new Vector3(0f, Mathf.Abs(Mathf.Sin(t * freq)) * amp, 0f);
                    float tiltZ = isMoving ? Mathf.Sin(t * freq) * 4.5f : 0f;
                    transform.localRotation = Quaternion.Euler(isMoving ? 6f : 0f, 0f, tiltZ);
                    if (staffPivot != null)
                        staffPivot.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.5f) * 6f, 0f, -12f);
                    break;
                }

                case StylizedMotionArchetype.CrystalSlime:
                {
                    float freq = isMoving ? 7.5f : 3.2f;
                    float s = Mathf.Sin(t * freq);
                    float hop = Mathf.Max(0f, s) * (isMoving ? 0.34f : 0.10f);
                    float stretchY = 1f + s * 0.14f;
                    float squashXZ = 1f - s * 0.09f;
                    transform.localPosition = baseLocalPos + new Vector3(0f, hop, 0f);
                    transform.localScale = new Vector3(baseLocalScale.x * squashXZ, baseLocalScale.y * stretchY, baseLocalScale.z * squashXZ);
                    break;
                }

                case StylizedMotionArchetype.StormCloudWisp:
                {
                    transform.localPosition = baseLocalPos + new Vector3(0f, Mathf.Sin(t * 2.8f) * 0.22f, 0f);
                    if (rotatingHalo != null)
                        rotatingHalo.Rotate(0f, 85f * Time.deltaTime, 0f, Space.Self);
                    break;
                }

                case StylizedMotionArchetype.GaleBird:
                {
                    transform.localPosition = baseLocalPos + new Vector3(0f, Mathf.Sin(t * 4.2f) * 0.24f, 0f);
                    float flap = Mathf.Sin(t * 11.0f) * 28f;
                    if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 0f, flap);
                    if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
                    break;
                }

                case StylizedMotionArchetype.BlossomGolem:
                {
                    float freq = isMoving ? 5.2f : 1.9f;
                    float sway = Mathf.Sin(t * freq) * (isMoving ? 5.5f : 1.5f);
                    transform.localPosition = baseLocalPos + new Vector3(0f, Mathf.Abs(Mathf.Sin(t * freq)) * (isMoving ? 0.10f : 0.02f), 0f);
                    transform.localRotation = Quaternion.Euler(0f, 0f, sway);
                    break;
                }

                case StylizedMotionArchetype.CelestialZephyrBoss:
                {
                    transform.localPosition = baseLocalPos + new Vector3(0f, Mathf.Sin(t * 2.2f) * 0.32f, 0f);
                    float flap = Mathf.Sin(t * 4.8f) * 18f;
                    if (leftWing != null) leftWing.localRotation = Quaternion.Euler(0f, 12f, flap);
                    if (rightWing != null) rightWing.localRotation = Quaternion.Euler(0f, -12f, -flap);
                    if (rotatingHalo != null)
                        rotatingHalo.Rotate(0f, 52f * Time.deltaTime, 0f, Space.Self);
                    break;
                }
            }
        }
    }
}
