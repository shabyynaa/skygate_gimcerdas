using UnityEngine;
using SkyGate.Core;

namespace SkyGate.Player
{
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target & Framing (GDD 4.1)")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 2.35f, 1.8f);
        [SerializeField] private float defaultDistance = 9.8f;
        [SerializeField] private float tacticalDistance = 13.8f;
        [SerializeField] private float defaultPitch = 21f;
        [SerializeField] private float tacticalPitch = 34f;
        [SerializeField] private float minPitch = 10f;
        [SerializeField] private float maxPitch = 65f;
        [Header("Camera Controls (Arrow Keys = Orbit, WASD = Move)")]
        [SerializeField] private float arrowYawSpeed = 125f;
        [SerializeField] private float arrowPitchSpeed = 75f;
        [SerializeField] private bool followPlayerFacing = false;
        [SerializeField] private bool allowMouseOrbit = false;
        [SerializeField] private float yawFollowSmoothTime = 0.24f;
        [SerializeField] private float maxAutoTurnSpeed = 145f;
        [SerializeField] private float mouseSensitivity = 0.14f;
        [SerializeField] private float followSmoothTime = 0.06f;

        private float yaw;
        private float yawVelocity;
        private float pitch;
        private bool isTacticalView;
        private Vector3 smoothVelocity;
        private Vector3 currentAnchorPos;

        private float shakeTimer;
        private float shakeAmplitude;

        public bool IsTacticalView => isTacticalView;

        private void Start()
        {
            if (target == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) target = playerObj.transform;
            }

            yaw = target != null ? target.eulerAngles.y : 0f;
            pitch = defaultPitch;
            if (target != null)
            {
                yaw = target.eulerAngles.y;
                currentAnchorPos = target.position + Quaternion.Euler(0f, yaw, 0f) * lookOffset;
            }

            if (GameInputReader.Instance != null)
            {
                GameInputReader.Instance.OnCameraTogglePressed += ToggleViewMode;
            }
            GameEvents.OnCameraShakeRequested += TriggerShake;
        }

        private void OnDestroy()
        {
            if (GameInputReader.HasInstance)
            {
                GameInputReader.PeekInstance.OnCameraTogglePressed -= ToggleViewMode;
            }
            GameEvents.OnCameraShakeRequested -= TriggerShake;
        }

        public void SetFollowTarget(Transform newTarget)
        {
            SetTarget(newTarget);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                yaw = target.eulerAngles.y;
                yawVelocity = 0f;
                currentAnchorPos = target.position + Quaternion.Euler(0f, yaw, 0f) * lookOffset;
            }
        }

        private void ToggleViewMode()
        {
            isTacticalView = !isTacticalView;
            pitch = isTacticalView ? tacticalPitch : defaultPitch;
        }

        private void TriggerShake(float amplitude, float duration)
        {
            shakeAmplitude = Mathf.Max(shakeAmplitude, amplitude);
            shakeTimer = Mathf.Max(shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            bool gameplayActive = GameInputReader.Instance != null && GameInputReader.Instance.IsGameplayEnabled;

            if (gameplayActive)
            {
                // Arrow keys smoothly rotate camera independently while player stays still unless WASD is pressed
                Vector2 camKey = GameInputReader.Instance.CameraKeyInput;
                if (camKey.sqrMagnitude > 0.001f)
                {
                    yaw += camKey.x * arrowYawSpeed * Time.deltaTime;
                    pitch = Mathf.Clamp(pitch - camKey.y * arrowPitchSpeed * Time.deltaTime, minPitch, maxPitch);
                }

                if (allowMouseOrbit)
                {
                    Vector2 look = GameInputReader.Instance.LookInput;
                    yaw += look.x * mouseSensitivity;
                    pitch = Mathf.Clamp(pitch - look.y * mouseSensitivity, minPitch, maxPitch);
                }
            }

            if (followPlayerFacing)
            {
                Vector2 moveInput = gameplayActive ? GameInputReader.Instance.MoveInput : Vector2.zero;
                // Avoid dizzy 180-flip loop while holding pure backward (S alone); align smoothly on release or any turn
                bool backingStraightUp = moveInput.y < -0.5f && Mathf.Abs(moveInput.x) < 0.2f;
                if (!backingStraightUp)
                {
                    float targetYaw = target.eulerAngles.y;
                    yaw = Mathf.SmoothDampAngle(yaw, targetYaw, ref yawVelocity, yawFollowSmoothTime, maxAutoTurnSpeed, Time.deltaTime);
                }
            }

            float activeDist = isTacticalView ? tacticalDistance : defaultDistance;
            Quaternion orbitRot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 rotatedOffset = Quaternion.Euler(0f, yaw, 0f) * lookOffset;

            Vector3 desiredAnchor = target.position + rotatedOffset;
            currentAnchorPos = Vector3.SmoothDamp(currentAnchorPos, desiredAnchor, ref smoothVelocity, followSmoothTime);

            Vector3 desiredCamPos = currentAnchorPos - (orbitRot * Vector3.forward * activeDist);

            if (shakeTimer > 0f)
            {
                shakeTimer -= Time.unscaledDeltaTime;
                desiredCamPos += Random.insideUnitSphere * shakeAmplitude;
                if (shakeTimer <= 0f) shakeAmplitude = 0f;
            }

            transform.SetPositionAndRotation(desiredCamPos, orbitRot);
        }
    }
}
