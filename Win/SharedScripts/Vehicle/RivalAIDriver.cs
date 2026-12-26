using System.Collections.Generic;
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
            _laneTimer = 3.2f;
        }

        public void TickAI(float dt)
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

            UpdateTargetLane(dt);

            // Direct PD controller on Frenet road coordinates (immune to sign flips)
            float latErr = _preferredLane - _car.LateralOffset;
            _car.SteerInput = Mathf.Clamp(latErr * 0.45f - _car.YawOffsetDeg * 0.055f, -1f, 1f);

            float pace = _difficulty == DifficultyLevel.Legend ? 0.99f : (_difficulty == DifficultyLevel.Street ? 0.92f : 0.82f);
            float throttle = pace;

            if (_targetPlayer != null)
            {
                float gap = _car.TotalProgressMeters - _targetPlayer.TotalProgressMeters;

                if (gap > 110f)
                {
                    throttle *= 0.78f;
                }
                else if (gap < -65f)
                {
                    throttle = Mathf.Min(1.0f, pace + 0.14f);
                }
            }

            SplineSample near = _spline.SampleAtDistance(_car.SplineDistance + 24f);
            SplineSample far = _spline.SampleAtDistance(_car.SplineDistance + 48f);
            float maxCurv = Mathf.Max(Mathf.Abs(near.SignedCurvature), Mathf.Abs(far.SignedCurvature));

            if (maxCurv > 0.58f && _car.SpeedKmh > 195f)
            {
                _car.ThrottleInput = 0.22f;
                _car.BrakeInput = 0.42f;
            }
            else
            {
                _car.ThrottleInput = throttle;
                _car.BrakeInput = 0f;
            }

            _car.HandbrakeInput = false;
            _car.FlashInput = _targetPlayer != null && Mathf.Abs(_car.TotalProgressMeters - _targetPlayer.TotalProgressMeters) < 12f;
        }

        private void UpdateTargetLane(float dt)
        {
            _laneTimer -= dt;
            SplineSample curr = _spline.SampleAtDistance(_car.SplineDistance);
            float maxLane = curr.RoadWidth * 0.30f;

            if (_laneTimer <= 0f)
            {
                _laneTimer = Random.Range(2.8f, 5.4f);
                _preferredLane = Random.Range(-maxLane, maxLane);
            }

            // Look ahead and dodge traffic cars smoothly
            if (TrafficSpawner.Instance == null)
            {
                return;
            }

            IReadOnlyList<TrafficCarState> cars = TrafficSpawner.Instance.Cars;

            for (int i = 0; i < cars.Count; i++)
            {
                TrafficCarState c = cars[i];
                if (!c.IsActive)
                {
                    continue;
                }

                float aheadDist = c.Distance - _car.SplineDistance;
                if (aheadDist < -_spline.TotalLength * 0.5f) aheadDist += _spline.TotalLength;
                if (aheadDist > _spline.TotalLength * 0.5f) aheadDist -= _spline.TotalLength;

                if (aheadDist > 0f && aheadDist < 65f && Mathf.Abs(c.LateralOffset - _preferredLane) < 2.1f)
                {
                    float dodgeDir = c.LateralOffset >= 0f ? -1f : 1f;
                    _preferredLane = Mathf.Clamp(c.LateralOffset + dodgeDir * 3.1f, -maxLane, maxLane);
                    _laneTimer = 1.6f;
                    return;
                }
            }
        }
    }
}
