using System.Collections.Generic;
using UnityEngine;
using KanoAyuWGMT.Core;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.Vehicle
{
    [RequireComponent(typeof(Rigidbody))]
    public class ArcadeVehiclePhysics : MonoBehaviour
    {
        public CarSpecEntry Spec { get; private set; }
        public TuningTier Tier { get; private set; }
        public TransmissionMode Transmission { get; private set; } = TransmissionMode.Automatic;
        public CarVisualRig VisualRig { get; private set; }

        public float SpeedKmh { get; private set; }
        public float SpeedMs { get; private set; }
        public float Rpm { get; private set; } = 950f;
        public float RedlineRpm { get; private set; } = 8000f;
        public float BoostBar { get; private set; } = -0.5f;
        public int CurrentGear { get; private set; } = 1;
        public float SteerAngleDeg { get; private set; }
        public float SlipAmount { get; private set; }
        public float SplineDistance { get; private set; }
        public float TotalProgressMeters { get; private set; }
        public float LateralOffset { get; private set; }
        public float YawOffsetDeg { get; private set; }
        public bool IsScrapingWall { get; private set; }
        public bool JustShiftedUp { get; private set; }
        public bool JustBlowOff { get; private set; }
        public bool IsReversing => SpeedMs < -0.35f;

        // Control inputs fed by Player InputHub or RivalAIDriver
        public float ThrottleInput { get; set; }
        public float BrakeInput { get; set; }
        public float SteerInput { get; set; }
        public bool HandbrakeInput { get; set; }
        public bool FlashInput { get; set; }
        public bool ControlsEnabled { get; set; } = true;

        private static readonly List<ArcadeVehiclePhysics> s_registry = new List<ArcadeVehiclePhysics>();
        private const float ReverseTopMs = 12.0f;
        private const float ReverseHoldDelay = 0.35f;
        private const float MaxSubStepDt = 1f / 120f;
        private const float MaxFrameDt = 0.05f;

        private Rigidbody _rb;
        private HighwaySpline _spline;
        private float _sparkThrottle;
        private float _prevBoost;
        private float _topSpeedMs;
        private float _accelRate;
        private float _currentSteer;
        private float _shiftCooldown;
        private float _reverseHoldTimer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.None;

            if (!s_registry.Contains(this))
            {
                s_registry.Add(this);
            }
        }

        private void OnEnable()
        {
            if (!s_registry.Contains(this))
            {
                s_registry.Add(this);
            }
        }

        private void OnDisable()
        {
            s_registry.Remove(this);
        }

        private void OnDestroy()
        {
            s_registry.Remove(this);
        }

        public void Configure(
            CarSpecEntry spec,
            TuningTier tier,
            TransmissionMode transmission,
            CarVisualRig visualRig,
            HighwaySpline spline,
            float startDistance,
            float startLateral)
        {
            Spec = spec;
            Tier = tier;
            Transmission = transmission;
            VisualRig = visualRig;
            _spline = spline;

            RedlineRpm = spec != null ? spec.redlineRpm : 8000f;
            float maxKmh = spec != null ? spec.GetTopSpeed(tier) : 320f;
            _topSpeedMs = maxKmh / 3.6f;

            float ps = spec != null ? spec.GetDisplayPs(tier) : 450f;
            float weight = spec != null ? Mathf.Max(550f, spec.weightKg) : 1380f;
            float pwr = ps / weight;
            _accelRate = Mathf.Clamp(9.0f + pwr * 22.0f, 11.0f, 25.0f);

            PlaceOnSpline(startDistance, startLateral);
        }

        public void PlaceOnSpline(float dist, float lateral)
        {
            if (_spline == null)
            {
                return;
            }

            SplineDistance = _spline.WrapDistance(dist);
            LateralOffset = lateral;
            YawOffsetDeg = 0f;

            SplineSample s = _spline.SampleAtDistance(SplineDistance);
            transform.position = s.Position + s.Right * LateralOffset;
            transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

            ThrottleInput = 0f;
            BrakeInput = 0f;
            SteerInput = 0f;
            HandbrakeInput = false;
            FlashInput = false;

            _currentSteer = 0f;
            _shiftCooldown = 0f;
            _reverseHoldTimer = 0f;
            _sparkThrottle = 0f;

            SpeedMs = 0f;
            SpeedKmh = 0f;
            Rpm = 1050f;
            CurrentGear = 1;
            TotalProgressMeters = 0f;
            SlipAmount = 0f;
            IsScrapingWall = false;
        }

        public void RequestShiftUp()
        {
            int maxGears = GetMaxGears();

            if (CurrentGear >= maxGears || _shiftCooldown > 0f)
            {
                return;
            }

            CurrentGear++;
            _shiftCooldown = 0.16f;
            JustShiftedUp = true;
            Rpm = Mathf.Max(RedlineRpm * 0.56f, Rpm * 0.72f);
            VisualRig?.TriggerAfterfire();
        }

        public void RequestShiftDown()
        {
            if (CurrentGear <= 1 || _shiftCooldown > 0f)
            {
                return;
            }

            CurrentGear--;
            _shiftCooldown = 0.16f;
            Rpm = Mathf.Min(RedlineRpm * 0.96f, Rpm * 1.24f);
        }

        public void SetSlipstreamBoost(float bonusFactor)
        {
            if (bonusFactor > 0.01f && SpeedMs > 10f)
            {
                SpeedMs = Mathf.Min(_topSpeedMs * 1.07f, SpeedMs + bonusFactor * Time.deltaTime);
                SpeedKmh = SpeedMs * 3.6f;
            }
        }

        public void SimulateFrame(float frameDt)
        {
            JustShiftedUp = false;
            JustBlowOff = false;
            IsScrapingWall = false;

            if (_spline == null)
            {
                return;
            }

            float remaining = Mathf.Clamp(frameDt, 0f, MaxFrameDt);

            if (remaining <= 0f)
            {
                return;
            }

            int steps = Mathf.Max(1, Mathf.CeilToInt(remaining / MaxSubStepDt));
            float subDt = remaining / steps;

            for (int i = 0; i < steps; i++)
            {
                SimulateStep(subDt);
            }
        }

        private void SimulateStep(float dt)
        {
            _shiftCooldown = Mathf.Max(0f, _shiftCooldown - dt);
            _sparkThrottle = Mathf.Max(0f, _sparkThrottle - dt);

            if (!ControlsEnabled)
            {
                ThrottleInput = 0f;
                BrakeInput = 0f;
                SteerInput = 0f;
                HandbrakeInput = false;
                FlashInput = false;
            }

            float thr = ControlsEnabled ? Mathf.Clamp01(ThrottleInput) : 0f;
            float brk = ControlsEnabled ? Mathf.Clamp01(BrakeInput) : 0f;
            float str = ControlsEnabled ? Mathf.Clamp(SteerInput, -1f, 1f) : 0f;

            UpdateLongitudinal(thr, brk, dt);
            UpdateMotionOnSpline(str, dt);
            ResolveCollisions(dt);
            ApplySplineTransform();
            UpdateDrivetrain(thr, brk, dt);
        }

        private int GetMaxGears()
        {
            return Spec != null ? Mathf.Clamp(Spec.gears, 4, 8) : 6;
        }

        private float GetGearTopMs(int gear)
        {
            int maxGears = GetMaxGears();
            float t = (gear - 1f) / Mathf.Max(1f, maxGears - 1f);
            float ratio = Mathf.Lerp(0.28f, 1.0f, t);
            return Mathf.Max(6.0f, _topSpeedMs * ratio);
        }

        private void UpdateLongitudinal(float thr, float brk, float dt)
        {
            if (!ControlsEnabled)
            {
                SpeedMs = Mathf.MoveTowards(SpeedMs, 0f, 45f * dt);
                SpeedKmh = SpeedMs * 3.6f;
                _reverseHoldTimer = 0f;
                return;
            }

            if (SpeedMs > 0.08f)
            {
                StepForwardSpeed(thr, brk, dt);
            }
            else if (SpeedMs < -0.08f)
            {
                StepReverseSpeed(thr, brk, dt);
            }
            else
            {
                StepStoppedState(thr, brk, dt);
            }

            SpeedMs = Mathf.Clamp(SpeedMs, -ReverseTopMs, _topSpeedMs * 1.05f);
            SpeedKmh = SpeedMs * 3.6f;
        }

        private void StepForwardSpeed(float thr, float brk, float dt)
        {
            _reverseHoldTimer = 0f;
            int maxGears = GetMaxGears();
            float gearRatioT = (CurrentGear - 1f) / Mathf.Max(1f, maxGears - 1f);
            float torqueMult = Mathf.Lerp(1.28f, 1.0f, gearRatioT);
            float speedNorm = Mathf.Clamp01(SpeedMs / Mathf.Max(20f, _topSpeedMs));
            float dragDecel = 0.9f + speedNorm * speedNorm * (_accelRate * 0.72f);
            float thrust = thr * _accelRate * torqueMult * (1.0f - 0.22f * speedNorm);

            // Only cut thrust on redline in Manual mode so Automatic never stalls
            if (Transmission == TransmissionMode.Manual && CurrentGear < maxGears)
            {
                float gearTopMs = GetGearTopMs(CurrentGear);
                float overRev = Mathf.Clamp01((SpeedMs / gearTopMs - 0.985f) / 0.025f);
                thrust *= 1.0f - overRev;
            }

            float brakeDecel = brk > 0.05f ? brk * (HandbrakeInput ? 40.0f : 34.0f) : 0f;

            if (HandbrakeInput && brk <= 0.05f)
            {
                brakeDecel = 14.0f;
            }

            float netDrag = thr < 0.05f ? dragDecel * 0.65f + 2.2f : dragDecel;
            SpeedMs += (thrust - brakeDecel - netDrag) * dt;

            // Clamp at zero so braking stops cleanly before reverse engages
            if (SpeedMs < 0f)
            {
                SpeedMs = 0f;
            }
        }

        private void StepReverseSpeed(float thr, float brk, float dt)
        {
            // Pressing throttle while reversing always drives positively back to forward!
            if (thr > 0.05f)
            {
                _reverseHoldTimer = 0f;
                SpeedMs = Mathf.MoveTowards(SpeedMs, 0f, (30.0f * thr + 6.0f) * dt);
                return;
            }

            if (brk > 0.05f)
            {
                SpeedMs = Mathf.MoveTowards(SpeedMs, -ReverseTopMs, 13.0f * brk * dt);
                return;
            }

            SpeedMs = Mathf.MoveTowards(SpeedMs, 0f, 7.5f * dt);
        }

        private void StepStoppedState(float thr, float brk, float dt)
        {
            if (thr > 0.05f)
            {
                _reverseHoldTimer = 0f;
                SpeedMs += thr * _accelRate * 1.25f * dt;
                return;
            }

            if (brk > 0.2f)
            {
                _reverseHoldTimer += dt;

                if (_reverseHoldTimer >= ReverseHoldDelay)
                {
                    SpeedMs -= 11.0f * brk * dt;
                }
                else
                {
                    SpeedMs = 0f;
                }

                return;
            }

            _reverseHoldTimer = 0f;
            SpeedMs = 0f;
        }

        private void UpdateMotionOnSpline(float steerIn, float dt)
        {
            bool assist = SaveDataManager.Data.settings.assist == (int)AssistState.On;
            float absKmh = Mathf.Abs(SpeedKmh);
            float steerLerp = assist ? 9.0f : 11.5f;
            _currentSteer = Mathf.Lerp(_currentSteer, steerIn, 1f - Mathf.Exp(-steerLerp * dt));

            float maxWheelDeg = Mathf.Lerp(30f, 12f, Mathf.Clamp01(absKmh / 340f));
            SteerAngleDeg = _currentSteer * maxWheelDeg;

            float steerGate = Mathf.Clamp01(absKmh / 8.0f);
            float steerRate = _currentSteer * Mathf.Lerp(48f, 27f, Mathf.Clamp01(absKmh / 340f)) * steerGate;

            if (SpeedMs < -0.1f)
            {
                steerRate = -steerRate;
            }

            if (HandbrakeInput && SpeedMs > 8f)
            {
                steerRate *= 1.38f;
            }

            DrivetrainType dtType = Spec != null ? Spec.GetDrivetrain() : DrivetrainType.FR;
            if (dtType == DrivetrainType.MR)
            {
                steerRate *= 1.09f;
            }
            else if (dtType == DrivetrainType.AWD)
            {
                steerRate *= 1.04f;
            }

            // Road curvature centrifugal pull balanced by arcade grip assist
            SplineSample sCurr = _spline.SampleAtDistance(SplineDistance);
            float roadFollow = assist ? 0.58f : 0.42f;
            float curvPush = -sCurr.SignedCurvature * SpeedMs * (1.0f - roadFollow);

            YawOffsetDeg += (steerRate + curvPush) * dt;

            // Self-centering tire grip returns nose cleanly down the lane
            if (Mathf.Abs(steerIn) < 0.12f)
            {
                float alignDamp = Mathf.Lerp(5.4f, 3.6f, Mathf.Clamp01(absKmh / 320f));
                if (HandbrakeInput) alignDamp *= 0.35f;
                YawOffsetDeg = Mathf.Lerp(YawOffsetDeg, 0f, 1f - Mathf.Exp(-alignDamp * dt));
            }

            YawOffsetDeg = Mathf.Clamp(YawOffsetDeg, -46f, 46f);

            // Direct Frenet integration: zero double-counting, zero polyline teleportation
            float rad = YawOffsetDeg * Mathf.Deg2Rad;
            float dForward = SpeedMs * Mathf.Cos(rad) * dt;
            float dLateral = SpeedMs * Mathf.Sin(rad) * dt;

            SplineDistance = _spline.WrapDistance(SplineDistance + dForward);
            TotalProgressMeters += dForward;
            LateralOffset += dLateral;

            // Smooth concrete barrier clamping with WMMT tangential scrape
            SplineSample sNext = _spline.SampleAtDistance(SplineDistance);
            float maxLat = sNext.RoadWidth * 0.5f - 1.12f;

            if (Mathf.Abs(LateralOffset) > maxLat)
            {
                float sign = Mathf.Sign(LateralOffset);
                LateralOffset = sign * maxLat;
                IsScrapingWall = true;

                if (YawOffsetDeg * sign > 0f)
                {
                    YawOffsetDeg = Mathf.Lerp(YawOffsetDeg, -sign * 1.2f, 1f - Mathf.Exp(-14f * dt));
                }

                SpeedMs *= Mathf.Max(0.85f, 1.0f - 0.08f * dt);
                SpeedKmh = SpeedMs * 3.6f;

                if (_sparkThrottle <= 0f)
                {
                    _sparkThrottle = 0.06f;
                    Vector3 hitPos = sNext.Position + sNext.Right * (sign * (sNext.RoadWidth * 0.5f - 0.08f)) + sNext.Up * 0.55f;
                    VisualRig?.TriggerWallSparks(hitPos);
                }
            }

            float slipSteer = Mathf.Abs(_currentSteer) * Mathf.Clamp01(absKmh / 140f) * (HandbrakeInput ? 1.0f : 0.42f);
            SlipAmount = Mathf.Clamp01(slipSteer + Mathf.Abs(YawOffsetDeg) / 55f);
        }

        private void ResolveCollisions(float dt)
        {
            ResolveTrafficCollisions(dt);

            for (int i = 0; i < s_registry.Count; i++)
            {
                ArcadeVehiclePhysics other = s_registry[i];
                if (other == null || other == this || other._spline != _spline)
                {
                    continue;
                }

                ResolveRivalCollision(other, dt);
            }
        }

        private void ResolveTrafficCollisions(float dt)
        {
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

                float lonLimit = c.IsTruck ? 5.2f : 4.3f;
                float latLimit = c.IsTruck ? 1.96f : 1.82f;
                float dLon = WrappedDist(SplineDistance - c.Distance);

                if (Mathf.Abs(dLon) >= lonLimit)
                {
                    continue;
                }

                float dLat = LateralOffset - c.LateralOffset;

                if (Mathf.Abs(dLat) >= latLimit)
                {
                    continue;
                }

                float pushSign = dLat == 0f ? (LateralOffset >= 0f ? -1f : 1f) : Mathf.Sign(dLat);

                // Rear-end hit: cushion speed and nudge aside so player never glues behind a truck
                if (dLon < -2.2f && Mathf.Abs(dLat) < 1.35f && SpeedMs > c.SpeedMs)
                {
                    SpeedMs = Mathf.Max(c.SpeedMs * 0.95f, SpeedMs * 0.72f);
                    SpeedKmh = SpeedMs * 3.6f;
                    LateralOffset += pushSign * 3.8f * dt;
                    EmitHitSparks(c.Transform.position);
                    continue;
                }

                float targetLat = c.LateralOffset + pushSign * latLimit;
                LateralOffset = Mathf.MoveTowards(LateralOffset, targetLat, 6.5f * dt);
                SpeedMs *= Mathf.Max(0.92f, 1.0f - 0.06f * dt);
                SpeedKmh = SpeedMs * 3.6f;
                EmitHitSparks(c.Transform.position);
            }
        }

        private void ResolveRivalCollision(ArcadeVehiclePhysics other, float dt)
        {
            float dLon = WrappedDist(SplineDistance - other.SplineDistance);

            if (Mathf.Abs(dLon) >= 4.3f)
            {
                return;
            }

            float dLat = LateralOffset - other.LateralOffset;

            if (Mathf.Abs(dLat) >= 1.80f)
            {
                return;
            }

            float pushSign = dLat == 0f ? 1f : Mathf.Sign(dLat);
            float overlap = 1.80f - Mathf.Abs(dLat);
            float step = Mathf.Min(overlap * 0.5f, 4.5f * dt);

            LateralOffset += pushSign * step;
            other.LateralOffset -= pushSign * step;

            if (dLon < -2.4f && SpeedMs > other.SpeedMs)
            {
                float avg = (SpeedMs + other.SpeedMs) * 0.5f;
                SpeedMs = Mathf.Lerp(SpeedMs, avg * 0.94f, 0.45f);
                other.SpeedMs = Mathf.Min(other._topSpeedMs * 1.05f, Mathf.Lerp(other.SpeedMs, avg * 1.04f, 0.35f));
                SpeedKmh = SpeedMs * 3.6f;
                other.SpeedKmh = other.SpeedMs * 3.6f;
            }

            EmitHitSparks((transform.position + other.transform.position) * 0.5f);
        }

        private void EmitHitSparks(Vector3 worldPos)
        {
            if (_sparkThrottle > 0f)
            {
                return;
            }

            _sparkThrottle = 0.14f;
            VisualRig?.TriggerWallSparks(worldPos);
        }

        private void ApplySplineTransform()
        {
            SplineSample s = _spline.SampleAtDistance(SplineDistance);
            float maxLat = s.RoadWidth * 0.5f - 1.12f;
            LateralOffset = Mathf.Clamp(LateralOffset, -maxLat, maxLat);

            transform.position = s.Position + s.Right * LateralOffset;
            Quaternion yawRot = Quaternion.AngleAxis(YawOffsetDeg, s.Up);
            Vector3 projFwd = (yawRot * s.Forward).normalized;
            transform.rotation = Quaternion.LookRotation(projFwd, s.Up);
        }

        private void UpdateDrivetrain(float thr, float brk, float dt)
        {
            int maxGears = GetMaxGears();
            float rpmLerp = 1f - Mathf.Exp(-11.0f * dt);

            if (SpeedMs < -0.35f)
            {
                if (CurrentGear != 1)
                {
                    CurrentGear = 1;
                }

                float revRpm = Mathf.Lerp(1000f, RedlineRpm * 0.52f, Mathf.Clamp01(Mathf.Abs(SpeedMs) / ReverseTopMs));
                Rpm = Mathf.Lerp(Rpm, revRpm, rpmLerp);
            }
            else if (SpeedMs < 1.2f)
            {
                Rpm = Mathf.Lerp(Rpm, Mathf.Lerp(980f, RedlineRpm * 0.58f, thr), rpmLerp);
            }
            else
            {
                float gearTopMs = GetGearTopMs(CurrentGear);
                float prevTopMs = CurrentGear > 1 ? GetGearTopMs(CurrentGear - 1) * 0.62f : 0f;
                float gearSpan = Mathf.Max(4.0f, gearTopMs - prevTopMs);
                float frac = Mathf.Clamp01((SpeedMs - prevTopMs) / gearSpan);
                float targetRpm = Mathf.Lerp(RedlineRpm * 0.42f, RedlineRpm * 0.99f, frac);
                Rpm = Mathf.Lerp(Rpm, targetRpm, rpmLerp);

                if (Transmission == TransmissionMode.Automatic && _shiftCooldown <= 0f)
                {
                    if (CurrentGear < maxGears && SpeedMs >= gearTopMs * 0.93f && thr > 0.2f)
                    {
                        RequestShiftUp();
                    }
                    else if (CurrentGear > 1 && SpeedMs < GetGearTopMs(CurrentGear - 1) * 0.72f)
                    {
                        RequestShiftDown();
                    }
                }
            }

            float maxBoost = Tier == TuningTier.WanganMax840 ? 2.0f : (Tier == TuningTier.Street600 ? 1.45f : 0.95f);
            float targetBoost = thr > 0.2f ? Mathf.Lerp(-0.2f, maxBoost, Mathf.Clamp01(Rpm / RedlineRpm)) : -0.7f;
            _prevBoost = BoostBar;
            BoostBar = Mathf.Lerp(BoostBar, targetBoost, 1f - Mathf.Exp(-4.8f * dt));

            if (_prevBoost > 0.65f && thr < 0.1f && BoostBar < _prevBoost)
            {
                JustBlowOff = true;
            }

            if (VisualRig != null)
            {
                VisualRig.UpdateWheels(SpeedMs, SteerAngleDeg, dt);
                VisualRig.SetBrakeLamp(brk > 0.08f ? LampState.Lit : LampState.Dim);
                VisualRig.SetHeadLamp(FlashInput ? LampState.Flash : LampState.Lit);
            }
        }

        private float WrappedDist(float d)
        {
            if (_spline == null || _spline.TotalLength <= 0f)
            {
                return d;
            }

            float half = _spline.TotalLength * 0.5f;

            if (d < -half) return d + _spline.TotalLength;
            if (d > half) return d - _spline.TotalLength;
            return d;
        }
    }
}
