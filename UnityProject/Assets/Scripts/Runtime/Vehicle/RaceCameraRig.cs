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

        private void Awake()
        {
            Instance = this;
            TargetCamera = GetComponent<Camera>();

            if (TargetCamera == null)
            {
                TargetCamera = gameObject.AddComponent<Camera>();
            }

            TargetCamera.clearFlags = CameraClearFlags.SolidColor;
            TargetCamera.backgroundColor = new Color(0.020f, 0.030f, 0.068f);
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
            float followSpeed = ViewMode == CameraViewMode.ChaseDynamic || ViewMode == CameraViewMode.ChaseWide ? 11.5f : 32f;
            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * followSpeed);

            // Subtle high-speed asphalt vibration
            if (speedNorm > 0.55f)
            {
                float shake = (speedNorm - 0.55f) * 0.045f;
                transform.position += Random.insideUnitSphere * shake;
            }

            Vector3 lookPos = _followTarget.TransformPoint(lookOffset);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookPos - transform.position, Vector3.up), Time.deltaTime * 14f);
            TargetCamera.fieldOfView = Mathf.Lerp(TargetCamera.fieldOfView, targetFov, Time.deltaTime * 6f);
        }
    }
}
