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
        public bool IsScrapingWall { get; private set; }
        public bool JustShiftedUp { get; private set; }
        public bool JustBlowOff { get; private set; }
        public bool IsReversing => SpeedMs < -0.5f;

        // Control inputs fed by Player InputHub or RivalAIDriver
        public float ThrottleInput { get; set; }
        public float BrakeInput { get; set; }
        public float SteerInput { get; set; }
        public bool HandbrakeInput { get; set; }
        public bool FlashInput { get; set; }
        public bool ControlsEnabled { get; set; } = true;

        private static readonly List<ArcadeVehiclePhysics> _registry = new List<ArcadeVehiclePhysics>();
        private Rigidbody _rb;
        private HighwaySpline _spline;
        private float _sparkThrottle;
        private float _prevLateral;
        private float _prevDist;
        private float _prevBoost;
        private float _topSpeedMs;
        private float _accelRate;
        private float _headingYaw;
        private float _currentSteer;
        private float _shiftCooldown;
        private const float ReverseTopMs = 12.0f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.None;
            if (!_registry.Contains(this))
            {
                _registry.Add(this);
            }
        }

        private void OnDestroy()
        {
            _registry.Remove(this);
        }

        private void OnDisable()
        {
            _registry.Remove(this);
        }

        private void OnEnable()
        {
            if (!_registry.Contains(this))
            {
                _registry.Add(this);
            }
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

            SplineSample s = _spline.SampleAtDistance(dist);
            Vector3 pos = s.Position + s.Right * lateral;
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);
            _headingYaw = Mathf.Atan2(s.Forward.x, s.Forward.z) * Mathf.Rad2Deg;

            ThrottleInput = 0f;
            BrakeInput = 0f;
            SteerInput = 0f;
            HandbrakeInput = false;
            FlashInput = false;
            _currentSteer = 0f;
            _shiftCooldown = 0f;
            _prevLateral = lateral;
            _sparkThrottle = 0f;

            SpeedMs = 0f;
            SpeedKmh = 0f;
            Rpm = 1050f;
            CurrentGear = 1;
            SplineDistance = _spline.WrapDistance(dist);
            _prevDist = SplineDistance;
            TotalProgressMeters = 0f;
            LateralOffset = lateral;
            SlipAmount = 0f;
            IsScrapingWall = false;
        }

        public void RequestShiftUp()
        {
            int maxGears = Spec != null ? Mathf.Clamp(Spec.gears, 4, 8) : 6;
            if (CurrentGear >= maxGears || _shiftCooldown > 0f)
            {
                return;
            }

            CurrentGear++;
            _shiftCooldown = 0.16f;
            JustShiftedUp = true;
            Rpm *= 0.72f;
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
            if (bonusFactor > 0.01f)
            {
                SpeedMs = Mathf.Min(_topSpeedMs * 1.07f, SpeedMs + bonusFactor * Time.fixedDeltaTime);
            }
        }

        private void FixedUpdate()
        {
            JustShiftedUp = false;
            JustBlowOff = false;
            IsScrapingWall = false;

            if (_spline == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            _shiftCooldown = Mathf.Max(0f, _shiftCooldown - dt);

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

            UpdateLongitudinal(thr, brk, dt, ControlsEnabled);
            UpdateSteeringAndPosition(str, dt);
            ResolveCollisions(dt);
            UpdateDrivetrainAndVisuals(thr, brk, dt);
        }

        private int MaxGears()
        {
            return Spec != null ? Mathf.Clamp(Spec.gears, 4, 8) : 6;
        }

        private float GearFrac()
        {
            float gearTopMs = Mathf.Max(1.0f, _topSpeedMs / MaxGears() * CurrentGear);
            return SpeedMs / gearTopMs;
        }

        private void UpdateLongitudinal(float thr, float brk, float dt, bool enabled)
        {
            // Power-to-speed curve mimics crisp arcade torque band & top-end aero drag
            float speedNorm = Mathf.Clamp01(Mathf.Abs(SpeedMs) / Mathf.Max(20f, _topSpeedMs));
            float dragDecel = 0.8f + speedNorm * speedNorm * (_accelRate * 0.75f);
            float thrust = thr * _accelRate * (1.0f - 0.25f * speedNorm);

            // Per-gear rev limiter: holding a low gear past its top speed cuts thrust
            float overRev = Mathf.Clamp01((GearFrac() - 0.97f) / 0.06f);
            thrust *= 1.0f - overRev * 0.95f;

            if (SpeedMs < -0.5f && thr > 0.05f)
            {
                // Throttle while reversing first bleeds reverse speed, then accelerates forward
                thrust = -thr * _accelRate * 0.65f;
            }

            if (brk > 0.05f)
            {
                if (SpeedMs > 0.5f)
                {
                    thrust -= brk * (HandbrakeInput ? 38.0f : 32.0f);
                }
                else if (SpeedMs < -0.5f)
                {
                    // Brake pedal while reversing accelerates reverse (arcade reverse convention)
                    thrust -= brk * 14.0f;
                }
                else if (enabled)
                {
                    // Stopped: brake pedal engages reverse gear instead of sitting still
                    thrust -= brk * 14.0f;
                }
                else
                {
                    thrust -= brk * 32.0f;
                }
            }

            if (HandbrakeInput && brk <= 0.05f && Mathf.Abs(SpeedMs) > 0.5f)
            {
                thrust -= Mathf.Sign(SpeedMs) * 20.0f;
            }

            float prevSpeed = SpeedMs;

            if (SpeedMs > 0.0f)
            {
                SpeedMs += (thrust - dragDecel * (thr < 0.05f ? 0.55f : 1.0f)) * dt;
            }
            else if (SpeedMs < 0.0f)
            {
                SpeedMs += (thrust + dragDecel * 0.55f) * dt;
            }
            else
            {
                SpeedMs += thrust * dt;
            }

            // Coasting / handbrake must not roll the car backwards through zero
            if (thr < 0.05f && brk <= 0.05f && !HandbrakeInput)
            {
                if (prevSpeed > 0.0f && SpeedMs < 0.0f) SpeedMs = 0.0f;
                if (prevSpeed < 0.0f && SpeedMs > 0.0f) SpeedMs = 0.0f;
            }

            SpeedMs = Mathf.Clamp(SpeedMs, -ReverseTopMs, _topSpeedMs * 1.05f);
            SpeedKmh = SpeedMs * 3.6f;
        }

        private void UpdateSteeringAndPosition(float steerIn, float dt)
        {
            bool assist = SaveDataManager.Data.settings.assist == (int)AssistState.On;
            float absKmh = Mathf.Abs(SpeedKmh);
            float speedFactor = Mathf.Clamp01(absKmh / 140.0f);
            float maxSteer = Mathf.Lerp(32f, 11.5f, Mathf.Clamp01(absKmh / 340.0f));
            _currentSteer = Mathf.Lerp(_currentSteer, steerIn, dt * (assist ? 9.5f : 12.5f));
            SteerAngleDeg = _currentSteer * maxSteer;

            // Turning needs a little speed, but must work from a standstill crawl, not only past 140 km/h.
            float steerGate = Mathf.Clamp01(absKmh / 14.0f);
            float turnRate = _currentSteer * Mathf.Lerp(38f, 14.5f, Mathf.Clamp01(absKmh / 340.0f)) * steerGate;
            if (SpeedMs < -0.5f)
            {
                turnRate = -turnRate;
            }
            if (HandbrakeInput)
            {
                turnRate *= 1.48f;
            }

            // Drivetrain flavor (AWD sharper planted line, FR/MR livelier corner rotation)
            DrivetrainType dtType = Spec != null ? Spec.GetDrivetrain() : DrivetrainType.FR;
            if (dtType == DrivetrainType.MR)
            {
                turnRate *= 1.12f;
            }
            else if (dtType == DrivetrainType.AWD)
            {
                turnRate *= 1.04f;
            }

            _headingYaw += turnRate * dt;

            Vector3 forwardVec = Quaternion.Euler(0f, _headingYaw, 0f) * Vector3.forward;
            Vector3 nextPos = transform.position + forwardVec * (SpeedMs * dt);

            float newDist = _spline.ProjectWorldPos(nextPos, SplineDistance, out float lat, out float along);
            SplineSample s = _spline.SampleAtDistance(newDist);

            along = Mathf.Clamp(along, -3f, 3f);

            // Clamp smoothly to Shuto concrete barriers with sparks & tangential scrape physics (no tumbling!)
            float maxLat = s.RoadWidth * 0.5f - 1.12f;

            float maxLatStep = 0.4f * (dt / 0.02f);
            lat = Mathf.Clamp(lat, _prevLateral - maxLatStep, _prevLateral + maxLatStep);

            if (Mathf.Abs(lat) > maxLat)
            {
                float sign = Mathf.Sign(lat);
                lat = sign * maxLat;
                IsScrapingWall = true;

                // Softly align heading away from wall & shave slight speed like WMMT
                float roadYaw = Mathf.Atan2(s.Forward.x, s.Forward.z) * Mathf.Rad2Deg;
                _headingYaw = Mathf.LerpAngle(_headingYaw, roadYaw, dt * 8.5f);
                SpeedMs *= (1.0f - 0.14f * dt);

                Vector3 hitWorld = s.Position + s.Right * (sign * (s.RoadWidth * 0.5f - 0.08f)) + s.Up * 0.55f;
                VisualRig?.TriggerWallSparks(hitWorld);
            }

            Vector3 alignedPos = s.Position + s.Forward * along + s.Right * lat;
            Vector3 finalFwd = Quaternion.Euler(0f, _headingYaw, 0f) * Vector3.forward;
            Vector3 projFwd = Vector3.ProjectOnPlane(finalFwd, s.Up).normalized;
            if (projFwd.sqrMagnitude < 0.01f)
            {
                projFwd = s.Forward;
            }

            transform.position = alignedPos;
            transform.rotation = Quaternion.LookRotation(projFwd, s.Up);

            float yawDiff = Mathf.Abs(Mathf.DeltaAngle(_headingYaw, Mathf.Atan2(s.Forward.x, s.Forward.z) * Mathf.Rad2Deg));
            SlipAmount = Mathf.Clamp01(Mathf.Abs(_currentSteer) * speedFactor * (HandbrakeInput ? 1.0f : 0.45f) + (yawDiff / 55f));

            // Track signed distance smoothly across spline loop seam (reversing must move the car back)
            float deltaDist = newDist - _prevDist;
            if (deltaDist < -_spline.TotalLength * 0.5f)
            {
                deltaDist += _spline.TotalLength;
            }
            else if (deltaDist > _spline.TotalLength * 0.5f)
            {
                deltaDist -= _spline.TotalLength;
            }

            TotalProgressMeters += deltaDist;
            _prevDist = newDist;
            SplineDistance = newDist;
            LateralOffset = lat;
            _prevLateral = lat;
        }

        private void ResolveCollisions(float dt)
        {
            if (_sparkThrottle > 0f)
            {
                _sparkThrottle -= dt;
            }

            ResolveTraffic(dt);

            for (int i = 0; i < _registry.Count; i++)
            {
                ArcadeVehiclePhysics other = _registry[i];
                if (other == null || other == this || other._spline != _spline)
                {
                    continue;
                }

                ResolveCarCollision(other);
            }
        }

        private void ResolveTraffic(float dt)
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

                float dLon = WrappedDist(SplineDistance - c.Distance);
                if (Mathf.Abs(dLon) >= 5.0f)
                {
                    continue;
                }

                float dLat = LateralOffset - c.LateralOffset;
                if (Mathf.Abs(dLat) >= 2.4f)
                {
                    continue;
                }

                float targetLat = c.LateralOffset + Mathf.Sign(dLat == 0f ? 1f : dLat) * 2.4f;
                float maxPush = 0.6f * (dt / 0.02f);
                float deltaLat = Mathf.Clamp(targetLat - LateralOffset, -maxPush, maxPush);
                ShiftLateral(deltaLat);

                if (SpeedMs > c.SpeedMs + 0.5f)
                {
                    SpeedMs = Mathf.Max(c.SpeedMs + 0.5f, 0f);
                    SpeedKmh = SpeedMs * 3.6f;
                }

                float worldDist = Vector3.Distance(transform.position, c.Transform.position);
                if (worldDist < 3.2f && _sparkThrottle <= 0f)
                {
                    _sparkThrottle = 0.25f;
                    VisualRig?.TriggerWallSparks(transform.position);
                }
            }
        }

        public void ResolveCarCollision(ArcadeVehiclePhysics other)
        {
            if (other == null || other == this)
            {
                return;
            }

            float dLon = WrappedDist(SplineDistance - other.SplineDistance);
            if (Mathf.Abs(dLon) >= 4.5f)
            {
                return;
            }

            float dLat = LateralOffset - other.LateralOffset;
            if (Mathf.Abs(dLat) >= 2.2f)
            {
                return;
            }

            float sign = dLat == 0f ? 1f : Mathf.Sign(dLat);
            ShiftLateral(sign * 0.6f);

            if (SpeedMs > other.SpeedMs)
            {
                SpeedMs = Mathf.Max(other.SpeedMs, 0f);
                SpeedKmh = SpeedMs * 3.6f;
            }
        }

        private void ShiftLateral(float deltaLat)
        {
            if (deltaLat == 0f)
            {
                return;
            }

            SplineSample s = _spline.SampleAtDistance(SplineDistance);
            float maxLat = s.RoadWidth * 0.5f - 1.12f;
            float newLat = Mathf.Clamp(LateralOffset + deltaLat, -maxLat, maxLat);
            float applied = newLat - LateralOffset;

            if (applied == 0f)
            {
                return;
            }

            transform.position += s.Right * applied;
            LateralOffset = newLat;
            _prevLateral = newLat;
        }

        private float WrappedDist(float d)
        {
            if (_spline == null || _spline.TotalLength <= 0f)
            {
                return d;
            }

            float half = _spline.TotalLength * 0.5f;
            if (d < -half)
            {
                d += _spline.TotalLength;
            }
            else if (d > half)
            {
                d -= _spline.TotalLength;
            }

            return d;
        }

        private void UpdateDrivetrainAndVisuals(float thr, float brk, float dt)
        {
            int maxGears = MaxGears();

            if (SpeedMs < -0.5f)
            {
                // Reverse: idle/rev lift only, never let AT shift out of 1st gear
                if (CurrentGear != 1)
                {
                    CurrentGear = 1;
                }
                Rpm = Mathf.Lerp(Rpm, Mathf.Lerp(980f, RedlineRpm * 0.55f, Mathf.Clamp01(brk)), dt * 11.0f);
            }
            else if (SpeedMs < 1.5f)
            {
                Rpm = Mathf.Lerp(Rpm, Mathf.Lerp(980f, RedlineRpm * 0.65f, thr), dt * 11.0f);
            }
            else
            {
                float gearTopMs = Mathf.Max(1.0f, _topSpeedMs / maxGears * CurrentGear);
                float gearFrac = Mathf.Clamp01(SpeedMs / gearTopMs);
                float targetRpm = Mathf.Lerp(1050f, RedlineRpm, Mathf.Clamp01(gearFrac * 1.08f - 0.02f));
                Rpm = Mathf.Lerp(Rpm, targetRpm, dt * 11.0f);

                if (Transmission == TransmissionMode.Automatic && _shiftCooldown <= 0f)
                {
                    if (Rpm > RedlineRpm * 0.94f && CurrentGear < maxGears && thr > 0.25f)
                    {
                        RequestShiftUp();
                    }
                    else if (Rpm < RedlineRpm * 0.44f && CurrentGear > 1 && GearFrac() < 0.72f)
                    {
                        RequestShiftDown();
                    }
                }
            }

            // Turbo boost gauge (-0.8 to +2.0 BAR) with blow-off detection on lift-off
            float maxBoost = Tier == TuningTier.WanganMax840 ? 2.0f : (Tier == TuningTier.Street600 ? 1.45f : 0.95f);
            float targetBoost = thr > 0.2f ? Mathf.Lerp(-0.2f, maxBoost, Mathf.Clamp01(Rpm / RedlineRpm)) : -0.7f;
            _prevBoost = BoostBar;
            BoostBar = Mathf.Lerp(BoostBar, targetBoost, dt * 4.8f);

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
    }
}
