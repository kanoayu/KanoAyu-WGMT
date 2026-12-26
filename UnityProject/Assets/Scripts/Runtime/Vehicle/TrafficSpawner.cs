using System.Collections.Generic;
using UnityEngine;
using KanoAyuWGMT.Core;
using KanoAyuWGMT.World;

namespace KanoAyuWGMT.Vehicle
{
    public class TrafficCarState
    {
        public Transform Transform;
        public float Distance;
        public float LateralOffset;
        public float SpeedMs;
        public bool IsTruck;
        public bool IsActive => Transform != null;
    }

    public class TrafficSpawner : MonoBehaviour
    {
        public static TrafficSpawner Instance { get; private set; }
        public IReadOnlyList<TrafficCarState> Cars => _cars;

        private readonly List<TrafficCarState> _cars = new List<TrafficCarState>();
        private HighwaySpline _spline;
        private GameObject _root;

        private void Awake()
        {
            Instance = this;
        }

        public void SpawnTraffic(HighwaySpline spline, TrafficDensity density)
        {
            ClearTraffic();
            _spline = spline;

            if (spline == null || density == TrafficDensity.Off)
            {
                return;
            }

            int count = density == TrafficDensity.Heavy ? 22 : 12;
            GameObject truckPrefab = Resources.Load<GameObject>("Prefabs/Environment/Traffic_DeliveryTruck");
            GameObject sedanPrefab = Resources.Load<GameObject>("Prefabs/Environment/Traffic_CommuterSedan");

            if (truckPrefab == null && sedanPrefab == null)
            {
                return;
            }

            _root = new GameObject("ShutoTraffic");
            _root.transform.SetParent(transform, false);

            for (int i = 0; i < count; i++)
            {
                bool useTruck = (i % 3 == 0 && truckPrefab != null) || sedanPrefab == null;
                GameObject prefab = useTruck ? truckPrefab : sedanPrefab;
                GameObject go = Instantiate(prefab, _root.transform);

                float dist = (i + 1) * (spline.TotalLength / count);
                SplineSample s = spline.SampleAtDistance(dist);
                float laneSign = (i % 2 == 0) ? 1f : -1f;
                float lat = laneSign * (s.RoadWidth * 0.28f);

                go.transform.position = s.Position + s.Right * lat;
                go.transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);

                if (!useTruck)
                {
                    ApplySedanColor(go, i);
                }

                _cars.Add(new TrafficCarState
                {
                    Transform = go.transform,
                    Distance = dist,
                    LateralOffset = lat,
                    SpeedMs = useTruck ? 22.0f : 27.5f,
                    IsTruck = useTruck
                });
            }
        }

        private static void ApplySedanColor(GameObject sedan, int index)
        {
            Color[] palette =
            {
                new Color(0.76f, 0.80f, 0.85f),
                new Color(0.92f, 0.93f, 0.95f),
                new Color(0.10f, 0.14f, 0.24f),
                new Color(0.22f, 0.24f, 0.28f),
                new Color(0.48f, 0.10f, 0.12f),
                new Color(0.92f, 0.72f, 0.14f),
            };
            Color col = palette[index % palette.Length];

            foreach (Renderer r in sedan.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material m = mats[i];
                    if (m != null && (m.name.Contains("_Primary") || m.name.Contains("Mat_SedanBody")))
                    {
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
                        m.color = col;
                    }
                }
                r.materials = mats;
            }
        }

        public void ClearTraffic()
        {
            _cars.Clear();

            if (_root != null)
            {
                if (Application.isPlaying) Destroy(_root);
                else DestroyImmediate(_root);
                _root = null;
            }
        }

        public void TickTraffic(float dt)
        {
            if (_spline == null || _cars.Count == 0 || dt <= 0f)
            {
                return;
            }

            for (int i = 0; i < _cars.Count; i++)
            {
                TrafficCarState c = _cars[i];
                if (c.Transform == null)
                {
                    continue;
                }

                c.Distance = _spline.WrapDistance(c.Distance + c.SpeedMs * dt);
                SplineSample s = _spline.SampleAtDistance(c.Distance);
                c.Transform.position = s.Position + s.Right * c.LateralOffset;
                c.Transform.rotation = Quaternion.LookRotation(s.Forward, s.Up);
            }
        }
    }
}
