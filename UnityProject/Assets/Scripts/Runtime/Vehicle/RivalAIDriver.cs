using UnityEngine;
using KanoAyuWGMT.Core;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.Vehicle
{
    public class RivalAIDriver : MonoBehaviour
    {
        private ArcadeVehiclePhysics _car;
        private ArcadeVehiclePhysics _targetPlayer;
        private HighwaySpline _spline;
        private DifficultyLevel _difficulty = DifficultyLevel.Street;
        private float _preferredLane;
        private float _laneTimer;

        public void Initialize(
            ArcadeVehiclePhysics rivalCar,
            ArcadeVehiclePhysics playerCar,
            HighwaySpline spline,
            DifficultyLevel difficulty,
            float initialLaneOffset)
        {
            _car = rivalCar;
            _targetPlayer = playerCar;
            _spline = spline;
            _difficulty = difficulty;
            _preferredLane = initialLaneOffset;
            _laneTimer = 3.5f;
        }

        private void FixedUpdate()
        {
            if (_car == null || _spline == null)
            {
                return;
            }

            if (!_car.ControlsEnabled)
            {
                _car.ThrottleInput = 0f;
                _car.BrakeInput = 0f;
                _car.SteerInput = 0f;
                _car.HandbrakeInput = false;
                _car.FlashInput = false;
                return;
            }

            _laneTimer -= Time.fixedDeltaTime;

            if (_laneTimer <= 0f)
            {
                _laneTimer = Random.Range(2.6f, 5.2f);
                SplineSample curr = _spline.SampleAtDistance(_car.SplineDistance);
                float half = curr.RoadWidth * 0.30f;
                _preferredLane = Random.Range(-half, half);
            }

            // Look ahead along expressway spline and steer smoothly toward target racing line
            float lookAhead = Mathf.Lerp(22f, 52f, Mathf.Clamp01(_car.SpeedKmh / 320f));
            SplineSample ahead = _spline.SampleAtDistance(_car.SplineDistance + lookAhead);
            Vector3 targetPoint = ahead.Position + ahead.Right * _preferredLane;
            Vector3 toTarget = (targetPoint - _car.transform.position).normalized;
            float signedAngle = Vector3.SignedAngle(_car.transform.forward, toTarget, Vector3.up);

            // +angle = target is to the car's left, which is negative steering in InputHub convention
            _car.SteerInput = Mathf.Clamp(-signedAngle / 24.0f, -1f, 1f);

            // Competitive WMMT-style pacing so highway battles stay dramatic and close
            float pace = _difficulty == DifficultyLevel.Legend ? 0.99f : (_difficulty == DifficultyLevel.Street ? 0.91f : 0.80f);
            float throttle = pace;

            if (_targetPlayer != null)
            {
                float gap = _car.TotalProgressMeters - _targetPlayer.TotalProgressMeters;
                if (gap > 95f)
                {
                    throttle *= 0.72f;
                }
                else if (gap < -65f)
                {
                    throttle = Mathf.Min(1.0f, pace + 0.16f);
                }
            }

            if (ahead.Curvature > 0.085f && _car.SpeedKmh > 210f)
            {
                _car.ThrottleInput = 0.25f;
                _car.BrakeInput = 0.45f;
            }
            else
            {
                _car.ThrottleInput = throttle;
                _car.BrakeInput = 0.0f;
            }

            _car.FlashInput = _targetPlayer != null && Mathf.Abs(_car.TotalProgressMeters - _targetPlayer.TotalProgressMeters) < 12f;
        }
    }
}
