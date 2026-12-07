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
        [Header("Camera Controls (Cozy Synchronized Steering)")]
        [SerializeField] private float steerTurnSpeed = 80f;
        [SerializeField] private float arrowYawSpeed = 75f;
        [SerializeField] private float arrowPitchSpeed = 48f;
        [SerializeField] private bool followPlayerSteering = true;
        [SerializeField] private bool allowMouseOrbit = false;
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float followSmoothTime = 0.04f;

        private float yaw;
        private float pitch;
        private float currentDist;
        private float distVelocity;
        private float pitchVelocity;
        private float manualPitchCooldown;
        private bool isTacticalView;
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
            currentDist = defaultDistance;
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
                currentAnchorPos = target.position + Quaternion.Euler(0f, yaw, 0f) * lookOffset;
            }
        }

        private void ToggleViewMode()
        {
            isTacticalView = !isTacticalView;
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
            bool manualPitching = false;

            if (gameplayActive)
            {
                // Steady, non-dizzy steering: A/D turns camera smoothly in sync with player (zero lag, zero spin loop)
                if (followPlayerSteering)
                {
                    Vector2 moveInput = GameInputReader.Instance.MoveInput;
                    if (Mathf.Abs(moveInput.x) > 0.05f && moveInput.y >= -0.45f)
                    {
                        yaw += moveInput.x * steerTurnSpeed * Time.deltaTime;
                    }
                }

                // Optional Arrow Keys for gentle manual look-around
                Vector2 camKey = GameInputReader.Instance.CameraKeyInput;
                if (camKey.sqrMagnitude > 0.001f)
                {
                    yaw += camKey.x * arrowYawSpeed * Time.deltaTime;
                    if (Mathf.Abs(camKey.y) > 0.01f)
                    {
                        pitch = Mathf.Clamp(pitch - camKey.y * arrowPitchSpeed * Time.deltaTime, minPitch, maxPitch);
                        manualPitchCooldown = 1.5f;
                        manualPitching = true;
                    }
                }

                if (allowMouseOrbit)
                {
                    Vector2 look = GameInputReader.Instance.LookInput;
                    if (look.sqrMagnitude > 0.0001f)
                    {
                        yaw += look.x * mouseSensitivity;
                        pitch = Mathf.Clamp(pitch - look.y * mouseSensitivity, minPitch, maxPitch);
                        manualPitchCooldown = 1.5f;
                        manualPitching = true;
                    }
                }
            }

            if (manualPitchCooldown > 0f && !manualPitching)
            {
                manualPitchCooldown -= Time.deltaTime;
            }

            float targetDist = isTacticalView ? tacticalDistance : defaultDistance;
            float targetPitch = isTacticalView ? tacticalPitch : defaultPitch;
            currentDist = Mathf.SmoothDamp(currentDist, targetDist, ref distVelocity, 0.18f);
            if (!manualPitching && manualPitchCooldown <= 0f)
            {
                pitch = Mathf.SmoothDamp(pitch, targetPitch, ref pitchVelocity, 0.22f);
            }

            Quaternion orbitRot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 rotatedOffset = Quaternion.Euler(0f, yaw, 0f) * lookOffset;

            Vector3 desiredAnchor = target.position + rotatedOffset;
            float posRate = 1f / Mathf.Max(0.01f, followSmoothTime);
            currentAnchorPos = Vector3.Lerp(currentAnchorPos, desiredAnchor, 1f - Mathf.Exp(-posRate * Time.deltaTime));

            Vector3 desiredCamPos = currentAnchorPos - (orbitRot * Vector3.forward * currentDist);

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
