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

        // Control inputs fed by Player InputHub or RivalAIDriver
        public float ThrottleInput { get; set; }
        public float BrakeInput { get; set; }
        public float SteerInput { get; set; }
        public bool HandbrakeInput { get; set; }
        public bool FlashInput { get; set; }
        public bool ControlsEnabled { get; set; } = true;

        private Rigidbody _rb;
        private HighwaySpline _spline;
        private float _prevDist;
        private float _prevBoost;
        private float _topSpeedMs;
        private float _accelRate;
        private float _headingYaw;
        private float _currentSteer;
        private float _shiftCooldown;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.useGravity = false;
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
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

            float thr = ControlsEnabled ? Mathf.Clamp01(ThrottleInput) : 0f;
            float brk = ControlsEnabled ? Mathf.Clamp01(BrakeInput) : 0.85f;
            float str = ControlsEnabled ? Mathf.Clamp(SteerInput, -1f, 1f) : 0f;

            UpdateLongitudinal(thr, brk, dt);
            UpdateSteeringAndPosition(str, dt);
            UpdateDrivetrainAndVisuals(thr, brk, dt);
        }

        private void UpdateLongitudinal(float thr, float brk, float dt)
        {
            // Power-to-speed curve mimics crisp arcade torque band & top-end aero drag
            float speedNorm = Mathf.Clamp01(SpeedMs / Mathf.Max(20f, _topSpeedMs));
            float dragDecel = 3.2f + speedNorm * speedNorm * (_accelRate * 0.92f);
            float thrust = thr * _accelRate * (1.0f - 0.18f * speedNorm);

            if (brk > 0.05f)
            {
                thrust -= brk * (HandbrakeInput ? 26.0f : 32.0f);
            }

            if (HandbrakeInput && SpeedMs > 6f)
            {
                thrust -= 11.0f;
            }

            SpeedMs += (thrust - dragDecel * (thr < 0.05f ? 0.55f : 0.18f)) * dt;
            SpeedMs = Mathf.Clamp(SpeedMs, 0f, _topSpeedMs * 1.05f);
            SpeedKmh = SpeedMs * 3.6f;
        }

        private void UpdateSteeringAndPosition(float steerIn, float dt)
        {
            bool assist = SaveDataManager.Data.settings.assist == (int)AssistState.On;
            float speedFactor = Mathf.Clamp01(SpeedKmh / 140.0f);
            float maxSteer = Mathf.Lerp(32f, 11.5f, Mathf.Clamp01(SpeedKmh / 340.0f));
            _currentSteer = Mathf.Lerp(_currentSteer, steerIn, dt * (assist ? 9.5f : 12.5f));
            SteerAngleDeg = _currentSteer * maxSteer;

            float turnRate = _currentSteer * Mathf.Lerp(38f, 14.5f, Mathf.Clamp01(SpeedKmh / 340.0f)) * speedFactor;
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

            float newDist = _spline.ProjectWorldPos(nextPos, SplineDistance, out float lat);
            SplineSample s = _spline.SampleAtDistance(newDist);

            // Clamp smoothly to Shuto concrete barriers with sparks & tangential scrape physics (no tumbling!)
            float maxLat = s.RoadWidth * 0.5f - 1.12f;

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

            Vector3 alignedPos = s.Position + s.Right * lat;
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

            // Track total forward distance smoothly across spline loop seam
            float deltaDist = newDist - _prevDist;
            if (deltaDist < -_spline.TotalLength * 0.5f)
            {
                deltaDist += _spline.TotalLength;
            }
            else if (deltaDist > _spline.TotalLength * 0.5f)
            {
                deltaDist -= _spline.TotalLength;
            }

            TotalProgressMeters += Mathf.Max(0f, deltaDist);
            _prevDist = newDist;
            SplineDistance = newDist;
            LateralOffset = lat;
        }

        private void UpdateDrivetrainAndVisuals(float thr, float brk, float dt)
        {
            int maxGears = Spec != null ? Mathf.Clamp(Spec.gears, 4, 8) : 6;
            float gearSpan = _topSpeedMs / maxGears;
            float speedInGear = (SpeedMs - (CurrentGear - 1) * gearSpan * 0.85f) / Mathf.Max(8f, gearSpan);
            float targetRpm = Mathf.Lerp(1050f, RedlineRpm * 1.03f, Mathf.Clamp01(0.18f + speedInGear * 0.85f));

            if (SpeedMs < 1.5f)
            {
                targetRpm = Mathf.Lerp(980f, RedlineRpm * 0.65f, thr);
            }

            Rpm = Mathf.Lerp(Rpm, targetRpm, dt * 11.0f);

            if (Transmission == TransmissionMode.Automatic && _shiftCooldown <= 0f)
            {
                if (Rpm > RedlineRpm * 0.94f && CurrentGear < maxGears && thr > 0.25f)
                {
                    RequestShiftUp();
                }
                else if (Rpm < RedlineRpm * 0.44f && CurrentGear > 1 && SpeedMs < gearSpan * CurrentGear * 0.72f)
                {
                    RequestShiftDown();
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
