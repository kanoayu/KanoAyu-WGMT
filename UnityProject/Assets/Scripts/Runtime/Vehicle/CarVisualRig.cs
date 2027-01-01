using System.Collections.Generic;
using UnityEngine;
using KanoAyuWGMT.Core;

namespace KanoAyuWGMT.Vehicle
{
    public class CarVisualRig : MonoBehaviour
    {
        public float WheelRadius { get; private set; } = 0.33f;
        public bool HasFactoryWing => _factoryWing != null;
        public bool IsFactoryWingVisible => _factoryWing != null && _factoryWing.activeSelf;

        private readonly List<Transform> _frontSteerPivots = new List<Transform>();
        private readonly List<Transform> _spinPivots = new List<Transform>();
        private readonly List<Material> _bodyPrimaryMats = new List<Material>();
        private readonly List<Material> _hoodMats = new List<Material>();
        private readonly List<Material> _wheelRimMats = new List<Material>();
        private readonly List<Color> _origRimColors = new List<Color>();
        private readonly List<Material> _brakeGlowMats = new List<Material>();
        private readonly List<Material> _headlightGlowMats = new List<Material>();
        private readonly List<Light> _headSpots = new List<Light>();

        private GameObject _modelRoot;
        private GameObject _factoryWing;
        private Color _currentPaint = Color.white;
        private Texture2D _carbonTex;
        private ParticleSystem _afterfireParticles;
        private ParticleSystem _sparkParticles;
        private Transform _bodyTiltTarget;
        private Quaternion _bodyBaseRot = Quaternion.identity;
        private float _spinAngle;
        private float _rollAngle;
        private float _pitchAngle;

        public void InitializeFromModel(GameObject modelRoot, Color paintColor)
        {
            _frontSteerPivots.Clear();
            _spinPivots.Clear();
            _bodyPrimaryMats.Clear();
            _hoodMats.Clear();
            _wheelRimMats.Clear();
            _origRimColors.Clear();
            _brakeGlowMats.Clear();
            _headlightGlowMats.Clear();
            _headSpots.Clear();

            _modelRoot = modelRoot;
            _factoryWing = null;
            _currentPaint = paintColor;

            if (modelRoot == null)
            {
                return;
            }

            _carbonTex = Resources.Load<Texture2D>("Textures/UI_CarbonWeave");
            FindFactoryWing(modelRoot);
            BindMaterials(modelRoot, paintColor);
            OrientModelForward(modelRoot);
            _bodyTiltTarget = modelRoot.transform;
            _bodyBaseRot = modelRoot.transform.localRotation;
            _rollAngle = 0f;
            _pitchAngle = 0f;
            BuildWheelPivots(modelRoot);
            AttachHeadlightBeams();
            AttachParticles();
        }

        public void ApplyCustomization(CarGarageCard card, Color paintColor)
        {
            _currentPaint = paintColor;
            SetPaintColor(paintColor);

            if (card == null)
            {
                return;
            }

            ApplyHoodStyle((HoodCustomType)Mathf.Clamp(card.hoodType, 0, 2), paintColor);
            ApplyWheelColor((WheelColorPreset)Mathf.Clamp(card.wheelColor, 0, 7));
            CarDressUpBuilder.RebuildAttachments(transform, _modelRoot, card, paintColor, _factoryWing);
        }

        public void UpdateBodyRoll(float steerNorm, float accelNorm, float dt)
        {
            if (_bodyTiltTarget == null)
            {
                return;
            }

            float targetRoll = Mathf.Clamp(-steerNorm * 2.8f, -3.4f, 3.4f);
            float targetPitch = Mathf.Clamp(-accelNorm * 1.45f, -2.0f, 1.8f);
            float damp = 1f - Mathf.Exp(-8.5f * dt);

            _rollAngle = Mathf.Lerp(_rollAngle, targetRoll, damp);
            _pitchAngle = Mathf.Lerp(_pitchAngle, targetPitch, damp);
            _bodyTiltTarget.localRotation = Quaternion.Euler(_pitchAngle, 0f, _rollAngle) * _bodyBaseRot;
        }

        public void SetPaintColor(Color color)
        {
            _currentPaint = color;

            foreach (Material m in _bodyPrimaryMats)
            {
                if (m != null)
                {
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
                    m.color = color;
                }
            }
        }

        public void UpdateWheels(float speedMs, float steerAngleDeg, float dt)
        {
            float deltaAngle = (speedMs / Mathf.Max(0.18f, WheelRadius)) * Mathf.Rad2Deg * dt;
            _spinAngle = (_spinAngle + deltaAngle) % 360.0f;

            foreach (Transform sp in _frontSteerPivots)
            {
                if (sp != null)
                {
                    sp.localRotation = Quaternion.Euler(0f, steerAngleDeg, 0f);
                }
            }

            foreach (Transform wheel in _spinPivots)
            {
                if (wheel != null)
                {
                    wheel.localRotation = Quaternion.Euler(_spinAngle, 0f, 0f);
                }
            }
        }

        public void SetBrakeLamp(LampState state)
        {
            float intensity = state == LampState.Lit ? 12.0f : 5.5f;
            Color col = state == LampState.Lit
                ? new Color(1.0f, 0.12f, 0.04f) * intensity
                : new Color(1.0f, 0.06f, 0.03f) * intensity;

            foreach (Material m in _brakeGlowMats)
            {
                if (m != null)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", col);
                }
            }
        }

        public void SetHeadLamp(LampState state)
        {
            float em = state == LampState.Flash ? 22.0f : (state == LampState.Lit ? 9.0f : 3.5f);
            float range = state == LampState.Flash ? 115.0f : 65.0f;
            float lightInt = state == LampState.Flash ? 42.0f : 18.0f;
            Color col = new Color(0.92f, 0.96f, 1.0f) * em;

            foreach (Material m in _headlightGlowMats)
            {
                if (m != null)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", col);
                }
            }

            foreach (Light lt in _headSpots)
            {
                if (lt != null)
                {
                    lt.range = range;
                    lt.intensity = lightInt;
                }
            }
        }

        public void TriggerAfterfire()
        {
            if (_afterfireParticles != null)
            {
                _afterfireParticles.Emit(18);
            }
        }

        public void TriggerWallSparks(Vector3 worldHitPoint)
        {
            if (_sparkParticles == null)
            {
                return;
            }

            _sparkParticles.transform.position = worldHitPoint;
            _sparkParticles.Emit(14);
        }

        private void ApplyHoodStyle(HoodCustomType hoodType, Color bodyPaint)
        {
            bool useCarbon = hoodType != HoodCustomType.StockPaint;

            foreach (Material m in _hoodMats)
            {
                if (m == null)
                {
                    continue;
                }

                if (useCarbon)
                {
                    Color cCol = new Color(0.18f, 0.20f, 0.24f, 1f);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cCol);
                    m.color = cCol;
                    if (_carbonTex != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", _carbonTex);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.26f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.62f);
                }
                else
                {
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", bodyPaint);
                    m.color = bodyPaint;
                    if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.34f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.84f);
                }
            }
        }

        private void ApplyWheelColor(WheelColorPreset preset)
        {
            Color target = WmmtProgressionSystem.GetWheelColor(preset);

            for (int i = 0; i < _wheelRimMats.Count; i++)
            {
                Material m = _wheelRimMats[i];
                if (m == null)
                {
                    continue;
                }

                Color c = preset == WheelColorPreset.Stock && i < _origRimColors.Count
                    ? _origRimColors[i]
                    : target;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                m.color = c;
            }
        }

        private void FindFactoryWing(GameObject modelRoot)
        {
            foreach (Transform t in modelRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "FactoryWing")
                {
                    _factoryWing = t.gameObject;
                    return;
                }
            }
        }

        private void BindMaterials(GameObject modelRoot, Color paintColor)
        {
            Renderer[] renderers = modelRoot.GetComponentsInChildren<Renderer>(true);

            foreach (Renderer r in renderers)
            {
                Material[] mats = r.materials;

                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m == null)
                    {
                        continue;
                    }

                    string n = m.name;

                    if (n.Contains("Mat_HoodPrimary") || n.Contains("_Hood"))
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", paintColor);
                        m.color = paintColor;
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.84f);
                        _hoodMats.Add(m);
                        _bodyPrimaryMats.Add(m);
                    }
                    else if (n.Contains("Mat_BodyPrimary") || n.Contains("_Primary"))
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", paintColor);
                        m.color = paintColor;
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.84f);
                        _bodyPrimaryMats.Add(m);
                    }
                    else if (n.Contains("Mat_WheelRim") || n.Contains("_Rim"))
                    {
                        Color orig = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                        _wheelRimMats.Add(m);
                        _origRimColors.Add(orig);
                    }
                    else if (n.Contains("Mat_BrakelightGlow") || n.Contains("Mat_TaillightGlow") || n.Contains("Shared_Brakelight") || n.Contains("Shared_Taillight"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", new Color(1.0f, 0.06f, 0.03f) * 5.5f);
                        _brakeGlowMats.Add(m);
                    }
                    else if (n.Contains("Mat_HeadlightGlow") || n.Contains("Shared_Headlight"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", new Color(0.92f, 0.96f, 1.0f) * 10.5f);
                        _headlightGlowMats.Add(m);
                    }
                    else if (n.Contains("Mat_Glass"))
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.035f, 0.055f, 0.095f, 0.56f));
                        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.32f);
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.97f);
                    }
                }

                r.materials = mats;
            }
        }

        private void OrientModelForward(GameObject modelRoot)
        {
            float headZ = 0f;
            int headN = 0;
            float tailZ = 0f;
            int tailN = 0;

            foreach (Renderer r in modelRoot.GetComponentsInChildren<Renderer>(true))
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null)
                {
                    continue;
                }

                Material[] mats = r.sharedMaterials;
                Bounds b = r.bounds;

                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null)
                    {
                        continue;
                    }

                    if (mats[i].name.Contains("HeadlightGlow"))
                    {
                        headZ += b.center.z;
                        headN++;
                    }
                    else if (mats[i].name.Contains("TaillightGlow") || mats[i].name.Contains("BrakelightGlow"))
                    {
                        tailZ += b.center.z;
                        tailN++;
                    }
                }
            }

            if (headN > 0 && tailN > 0 && (headZ / headN) < (tailZ / tailN))
            {
                modelRoot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * modelRoot.transform.localRotation;
            }
        }

        private void BuildWheelPivots(GameObject modelRoot)
        {
            string[] suffixes = { "FL", "FR", "RL", "RR" };
            Transform[] children = modelRoot.GetComponentsInChildren<Transform>(true);

            foreach (string suf in suffixes)
            {
                Transform wheelT = FindNamed(children, $"Wheel_{suf}");
                Transform calT = FindNamed(children, $"Caliper_{suf}");

                if (wheelT == null)
                {
                    continue;
                }

                Renderer wr = wheelT.GetComponentInChildren<Renderer>();
                Vector3 pivotWorld = wr != null ? wr.bounds.center : wheelT.position;

                if (wr != null && wr.bounds.extents.y > 0.15f)
                {
                    WheelRadius = wr.bounds.extents.y;
                }

                GameObject steerPivot = new GameObject($"SteerPivot_{suf}");
                steerPivot.transform.SetParent(transform, true);
                steerPivot.transform.position = pivotWorld;
                steerPivot.transform.rotation = transform.rotation;

                GameObject spinPivot = new GameObject($"SpinPivot_{suf}");
                spinPivot.transform.SetParent(steerPivot.transform, false);

                wheelT.SetParent(spinPivot.transform, true);

                if (calT != null)
                {
                    calT.SetParent(steerPivot.transform, true);
                }

                if (suf.StartsWith("F"))
                {
                    _frontSteerPivots.Add(steerPivot.transform);
                }

                _spinPivots.Add(spinPivot.transform);
            }
        }

        private void AttachHeadlightBeams()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject lamp = new GameObject(side < 0 ? "HeadSpot_L" : "HeadSpot_R");
                lamp.transform.SetParent(transform, false);
                lamp.transform.localPosition = new Vector3(side * 0.62f, 0.58f, 2.05f);
                lamp.transform.localRotation = Quaternion.Euler(4.5f, side * 1.5f, 0f);

                Light lt = lamp.AddComponent<Light>();
                lt.type = LightType.Spot;
                lt.color = new Color(0.90f, 0.96f, 1.0f);
                lt.intensity = 18.0f;
                lt.range = 65.0f;
                lt.spotAngle = 48.0f;
                lt.innerSpotAngle = 22.0f;
                _headSpots.Add(lt);
            }
        }

        private void AttachParticles()
        {
            Material pTpl = Resources.Load<Material>("Materials/Template_Particle_Additive");
            Texture2D glowTex = Resources.Load<Texture2D>("Textures/Particle_SoftGlow");
            Texture2D sparkTex = Resources.Load<Texture2D>("Textures/Particle_Spark");

            if (pTpl == null)
            {
                Debug.LogWarning("[WGMT] Template_Particle_Additive missing; skipping custom particle material.");
                return;
            }

            GameObject afObj = new GameObject("ExhaustAfterfire");
            afObj.transform.SetParent(transform, false);
            afObj.transform.localPosition = new Vector3(0.45f, 0.25f, -2.25f);
            afObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            _afterfireParticles = afObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule am = _afterfireParticles.main;
            am.playOnAwake = false;
            am.loop = false;
            am.startLifetime = 0.16f;
            am.startSpeed = new ParticleSystem.MinMaxCurve(6f, 12f);
            am.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.52f);
            am.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.62f, 0.12f), new Color(0.35f, 0.72f, 1.0f));
            ParticleSystem.EmissionModule ae = _afterfireParticles.emission;
            ae.enabled = false;
            ParticleSystemRenderer ar = afObj.GetComponent<ParticleSystemRenderer>();
            Material afMat = new Material(pTpl);
            if (glowTex != null && afMat.HasProperty("_BaseMap")) afMat.SetTexture("_BaseMap", glowTex);
            ar.material = afMat;

            GameObject spObj = new GameObject("BarrierSparks");
            spObj.transform.SetParent(transform, false);
            _sparkParticles = spObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule sm = _sparkParticles.main;
            sm.playOnAwake = false;
            sm.loop = false;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(9f, 20f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.24f);
            sm.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.90f, 0.42f), new Color(1.0f, 0.42f, 0.08f));
            sm.gravityModifier = 0.85f;
            ParticleSystem.EmissionModule se = _sparkParticles.emission;
            se.enabled = false;
            ParticleSystemRenderer sr = spObj.GetComponent<ParticleSystemRenderer>();
            Material spMat = new Material(pTpl);
            if (sparkTex != null && spMat.HasProperty("_BaseMap")) spMat.SetTexture("_BaseMap", sparkTex);
            sr.material = spMat;
        }

        private static Transform FindNamed(Transform[] list, string target)
        {
            foreach (Transform t in list)
            {
                if (t.name == target)
                {
                    return t;
                }
            }

            return null;
        }
    }
}
