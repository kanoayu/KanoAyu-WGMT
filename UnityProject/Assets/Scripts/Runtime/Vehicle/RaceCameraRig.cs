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
        private Vector3 _smoothPos;
        private Vector3 _smoothVel;
        private bool _smoothInit;

        private void Awake()
        {
            Instance = this;
            TargetCamera = GetComponent<Camera>();

            if (TargetCamera == null)
            {
                TargetCamera = gameObject.AddComponent<Camera>();
            }

            TargetCamera.clearFlags = CameraClearFlags.Skybox;
            TargetCamera.backgroundColor = new Color(0.012f, 0.020f, 0.048f);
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
            _smoothInit = false;
            _smoothVel = Vector3.zero;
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
            float speedNorm = _vehicle != null ? Mathf.Clamp01(_vehicle.SpeedKmh / 340f) : 0f;
            Vector3 localOffset;
            Vector3 lookOffset;
            float targetFov;

            switch (ViewMode)
            {
                case CameraViewMode.ChaseWide:
                    localOffset = new Vector3(0f, 2.35f, -6.9f - speedNorm * 1.1f);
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
                    localOffset = new Vector3(0f, 1.92f, -5.55f - speedNorm * 0.95f);
                    lookOffset = new Vector3(0f, 0.85f, 12f);
                    targetFov = Mathf.Lerp(60f, 82f, speedNorm);
                    break;
            }

            Vector3 desiredPos = _followTarget.TransformPoint(localOffset);
            float smoothTime = ViewMode == CameraViewMode.ChaseDynamic || ViewMode == CameraViewMode.ChaseWide ? 0.14f : 0.04f;

            if (!_smoothInit)
            {
                _smoothPos = desiredPos;
                _smoothInit = true;
            }

            _smoothPos = Vector3.SmoothDamp(_smoothPos, desiredPos, ref _smoothVel, smoothTime, float.MaxValue, Time.deltaTime);
            transform.position = _smoothPos;

            Vector3 lookPos = _followTarget.TransformPoint(lookOffset);
            float rotFactor = 1f - Mathf.Exp(-10f * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookPos - transform.position, Vector3.up), rotFactor);
            TargetCamera.fieldOfView = Mathf.Lerp(TargetCamera.fieldOfView, targetFov, Time.deltaTime * 6f);
        }
    }
}
