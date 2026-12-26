using UnityEngine;
using KanoAyuWGMT.Core;

namespace KanoAyuWGMT.Vehicle
{
    public class RaceCameraRig : MonoBehaviour
    {
        public static RaceCameraRig Instance { get; private set; }

        public Camera TargetCamera { get; private set; }
        public CameraViewMode ViewMode { get; private set; } = CameraViewMode.ChaseDynamic;

        private Transform _followTarget;
        private ArcadeVehiclePhysics _vehicle;
        private bool _garageOrbit;
        private float _orbitAngle = 32f;
        private float _followYawOffset;
        private float _accelLag;

        private void Awake()
        {
            Instance = this;
            TargetCamera = GetComponent<Camera>();

            if (TargetCamera == null)
            {
                TargetCamera = gameObject.AddComponent<Camera>();
            }

            TargetCamera.clearFlags = CameraClearFlags.Skybox;
            TargetCamera.backgroundColor = new Color(0.004f, 0.008f, 0.022f);
            TargetCamera.farClipPlane = 1800f;
            TargetCamera.nearClipPlane = 0.2f;
            TargetCamera.fieldOfView = 62f;
        }

        public void SetGarageTarget(Transform target)
        {
            _followTarget = target;
            _vehicle = null;
            _garageOrbit = true;
        }

        public void SetRaceTarget(ArcadeVehiclePhysics vehicle)
        {
            _vehicle = vehicle;
            _followTarget = vehicle != null ? vehicle.transform : null;
            _garageOrbit = false;
            _followYawOffset = 0f;
            _accelLag = 0f;
        }

        public void CycleViewMode()
        {
            int next = ((int)ViewMode + 1) % 4;
            ViewMode = (CameraViewMode)next;
        }

        private void LateUpdate()
        {
            if (_followTarget == null)
            {
                return;
            }

            if (_garageOrbit)
            {
                UpdateGarageOrbit();
                return;
            }

            UpdateRaceFollow();
        }

        private void UpdateGarageOrbit()
        {
            _orbitAngle += Time.unscaledDeltaTime * 14f;
            float rad = _orbitAngle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Sin(rad) * 5.8f, 1.85f, Mathf.Cos(rad) * 5.8f);
            transform.position = _followTarget.position + offset;
            transform.LookAt(_followTarget.position + Vector3.up * 0.65f);
            TargetCamera.fieldOfView = 42f;
        }

        private void UpdateRaceFollow()
        {
            float dt = Time.deltaTime;
            float speedKmh = _vehicle != null ? _vehicle.SpeedKmh : 0f;
            float speedNorm = Mathf.Clamp01(Mathf.Abs(speedKmh) / 340f);
            float yawOffset = _vehicle != null ? _vehicle.YawOffsetDeg : 0f;
            float targetLag = speedKmh > 0f ? speedNorm * 0.72f : -0.25f * speedNorm;

            _accelLag = Mathf.Lerp(_accelLag, targetLag, 1f - Mathf.Exp(-6.0f * dt));
            _followYawOffset = Mathf.Lerp(_followYawOffset, yawOffset * 0.45f, 1f - Mathf.Exp(-10.0f * dt));

            Vector3 localOffset;
            Vector3 lookOffset;
            float targetFov;

            switch (ViewMode)
            {
                case CameraViewMode.ChaseWide:
                    localOffset = new Vector3(0f, 2.35f, -6.75f - _accelLag * 1.15f);
                    lookOffset = new Vector3(0f, 0.95f, 14f);
                    targetFov = Mathf.Lerp(62f, 84f, speedNorm);
                    break;
                case CameraViewMode.BonnetHood:
                    localOffset = new Vector3(0f, 1.16f, 0.55f);
                    lookOffset = new Vector3(0f, 0.95f, 28f);
                    targetFov = Mathf.Lerp(66f, 86f, speedNorm);
                    break;
                case CameraViewMode.BumperSense:
                    localOffset = new Vector3(0f, 0.58f, 2.15f);
                    lookOffset = new Vector3(0f, 0.52f, 34f);
                    targetFov = Mathf.Lerp(70f, 92f, speedNorm);
                    break;
                default:
                    // Authentic WMMT lower planted rear framing: muscular car presence!
                    localOffset = new Vector3(0f, 1.48f, -4.35f - _accelLag * 0.52f);
                    lookOffset = new Vector3(0f, 0.90f, 14.5f);
                    targetFov = Mathf.Lerp(53f, 64f, speedNorm);
                    break;
            }

            // Car-relative spring framing: zero rubber-band lag or 50/60 Hz beat jitter
            Quaternion springYaw = Quaternion.AngleAxis(-_followYawOffset * (ViewMode == CameraViewMode.BonnetHood || ViewMode == CameraViewMode.BumperSense ? 0.1f : 1.0f), _followTarget.up);
            Vector3 desiredPos = _followTarget.position + (springYaw * _followTarget.rotation) * localOffset;
            Vector3 lookPos = _followTarget.TransformPoint(lookOffset);

            transform.position = desiredPos;
            transform.rotation = Quaternion.LookRotation(lookPos - transform.position, Vector3.up);
            TargetCamera.fieldOfView = Mathf.Lerp(TargetCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-6.0f * dt));
        }
    }
}
