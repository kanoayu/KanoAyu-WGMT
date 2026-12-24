using System.Collections.Generic;
using UnityEngine;
using KanoAyuWGMT.Core;

namespace KanoAyuWGMT.World
{
    public class HighwayWorldBuilder : MonoBehaviour
    {
        public static HighwayWorldBuilder Instance { get; private set; }

        public HighwaySpline ActiveSpline { get; private set; }
        public CourseId ActiveCourse { get; private set; }

        private GameObject _worldRoot;
        private Material _asphaltMat;
        private Material _barrierMat;
        private Material _catEyeMat;
        private Material _tunnelRoofMat;
        private Material _bayWaterMat;
        private Material _skylineMat;
        private readonly List<Light> _rollingLights = new List<Light>();

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            UpdateRollingLights();
        }

        public void BuildCourse(CourseId courseId)
        {
            ClearWorld();
            ActiveCourse = courseId;
            ActiveSpline = CourseLayouts.BuildSpline(courseId);

            _worldRoot = new GameObject($"ShutoWorld_{courseId}");
            _worldRoot.transform.SetParent(transform, false);

            EnsureMaterials();
            BuildNightBackdrop(courseId);
            BuildRoadAndBarrierMeshes();
            PlaceHighwayProps();
            PlaceLandmarksAndSkyline(courseId);
            CreateRollingLights();
        }

        public void ClearWorld()
        {
            _rollingLights.Clear();
            if (_worldRoot != null)
            {
                if (Application.isPlaying) Destroy(_worldRoot);
                else DestroyImmediate(_worldRoot);
                _worldRoot = null;
            }
        }

        private void EnsureMaterials()
        {
            Material tplLit = Resources.Load<Material>("Materials/Template_URP_Lit");
            Material tplNorm = Resources.Load<Material>("Materials/Template_URP_Lit_Normal") ?? tplLit;
            Material tplEm = Resources.Load<Material>("Materials/Template_URP_Lit_Emissive") ?? tplLit;
            Material tplUnlit = Resources.Load<Material>("Materials/Template_URP_Unlit") ?? tplLit;

            if (_asphaltMat == null && tplNorm != null)
            {
                _asphaltMat = new Material(tplNorm);
                Texture2D alb = Resources.Load<Texture2D>("Textures/Road_Asphalt_Albedo");
                Texture2D nrm = Resources.Load<Texture2D>("Textures/Road_Asphalt_Normal");

                if (alb != null)
                {
                    alb.wrapMode = TextureWrapMode.Repeat;
                    if (_asphaltMat.HasProperty("_BaseMap")) _asphaltMat.SetTexture("_BaseMap", alb);
                }

                if (nrm != null)
                {
                    nrm.wrapMode = TextureWrapMode.Repeat;
                    _asphaltMat.EnableKeyword("_NORMALMAP");
                    if (_asphaltMat.HasProperty("_BumpMap")) _asphaltMat.SetTexture("_BumpMap", nrm);
                    if (_asphaltMat.HasProperty("_BumpScale")) _asphaltMat.SetFloat("_BumpScale", 0.16f);
                }

                if (_asphaltMat.HasProperty("_Smoothness")) _asphaltMat.SetFloat("_Smoothness", 0.68f);
                if (_asphaltMat.HasProperty("_Metallic")) _asphaltMat.SetFloat("_Metallic", 0.08f);
                if (_asphaltMat.HasProperty("_BaseColor")) _asphaltMat.SetColor("_BaseColor", new Color(0.75f, 0.78f, 0.86f));
            }

            if (_barrierMat == null && tplLit != null)
            {
                _barrierMat = new Material(tplLit);
                Texture2D barb = Resources.Load<Texture2D>("Textures/Barrier_Concrete_Albedo");
                if (barb != null)
                {
                    barb.wrapMode = TextureWrapMode.Repeat;
                    if (_barrierMat.HasProperty("_BaseMap")) _barrierMat.SetTexture("_BaseMap", barb);
                }
                if (_barrierMat.HasProperty("_Smoothness")) _barrierMat.SetFloat("_Smoothness", 0.25f);
            }

            if (_catEyeMat == null && tplUnlit != null)
            {
                _catEyeMat = new Material(tplUnlit);
                if (_catEyeMat.HasProperty("_BaseColor")) _catEyeMat.SetColor("_BaseColor", new Color(1.0f, 0.72f, 0.16f));
            }

            if (_tunnelRoofMat == null && tplLit != null)
            {
                _tunnelRoofMat = new Material(tplLit);
                if (_tunnelRoofMat.HasProperty("_BaseColor")) _tunnelRoofMat.SetColor("_BaseColor", new Color(0.18f, 0.19f, 0.22f));
                if (_tunnelRoofMat.HasProperty("_Smoothness")) _tunnelRoofMat.SetFloat("_Smoothness", 0.18f);
            }

            if (_bayWaterMat == null && tplLit != null)
            {
                _bayWaterMat = new Material(tplLit);
                if (_bayWaterMat.HasProperty("_BaseColor")) _bayWaterMat.SetColor("_BaseColor", new Color(0.008f, 0.015f, 0.034f));
                if (_bayWaterMat.HasProperty("_Metallic")) _bayWaterMat.SetFloat("_Metallic", 0.35f);
                if (_bayWaterMat.HasProperty("_Smoothness")) _bayWaterMat.SetFloat("_Smoothness", 0.88f);
            }

            if (_skylineMat == null && tplEm != null)
            {
                _skylineMat = new Material(tplEm);
                Texture2D wa = Resources.Load<Texture2D>("Textures/Skyscraper_Windows_Albedo");
                Texture2D we = Resources.Load<Texture2D>("Textures/Skyscraper_Windows_Emission");
                if (wa != null && _skylineMat.HasProperty("_BaseMap")) _skylineMat.SetTexture("_BaseMap", wa);
                if (we != null)
                {
                    _skylineMat.EnableKeyword("_EMISSION");
                    if (_skylineMat.HasProperty("_EmissionMap")) _skylineMat.SetTexture("_EmissionMap", we);
                    if (_skylineMat.HasProperty("_EmissionColor")) _skylineMat.SetColor("_EmissionColor", Color.white * 1.45f);
                }
            }
        }

        private void BuildNightBackdrop(CourseId courseId)
        {
            Material sky = Resources.Load<Material>("Materials/NightTokyo_Skybox");
            Cubemap cube = Resources.Load<Cubemap>("Materials/NightTokyo_Cubemap");
            if (sky != null) RenderSettings.skybox = sky;
            if (cube != null)
            {
                RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = cube;
                RenderSettings.reflectionIntensity = 0.92f;
            }

            GameObject sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "TokyoBayPlane";
            sea.transform.SetParent(_worldRoot.transform, false);
            sea.transform.position = new Vector3(500f, -0.5f, courseId == CourseId.WanganBayshore ? 1050f : 220f);
            sea.transform.localScale = new Vector3(520f, 1f, 520f);
            if (_bayWaterMat != null) sea.GetComponent<Renderer>().sharedMaterial = _bayWaterMat;
            if (Application.isPlaying) Destroy(sea.GetComponent<Collider>());
            else DestroyImmediate(sea.GetComponent<Collider>());

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.007f, 0.012f, 0.028f);
            RenderSettings.fogDensity = courseId == CourseId.WanganBayshore ? 0.0010f : 0.0014f;
            RenderSettings.ambientLight = new Color(0.055f, 0.075f, 0.125f);
        }

        private void CreateRollingLights()
        {
            _rollingLights.Clear();
            Transform pool = new GameObject("RollingStreetlightPool").transform;
            pool.SetParent(_worldRoot.transform, false);

            for (int i = 0; i < 8; i++)
            {
                GameObject lo = new GameObject($"StreetPool_{i}");
                lo.transform.SetParent(pool, false);
                Light lt = lo.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.intensity = 42f;
                lt.range = 38f;
                lt.color = new Color(1.0f, 0.78f, 0.44f);
                _rollingLights.Add(lt);
            }

            UpdateRollingLights();
        }

        public void UpdateRollingLights()
        {
            if (ActiveSpline == null || _rollingLights.Count == 0)
            {
                return;
            }

            Camera cam = Camera.main;
            Vector3 refPos = cam != null ? cam.transform.position : Vector3.zero;
            float baseDist = ActiveSpline.ProjectWorldPos(refPos, -1f, out _);
            float snapped = Mathf.Floor(baseDist / 38f) * 38f;

            for (int i = 0; i < _rollingLights.Count; i++)
            {
                Light lt = _rollingLights[i];
                if (lt == null) continue;
                float d = snapped + (i - 1) * 38f;
                SplineSample s = ActiveSpline.SampleAtDistance(d);
                lt.transform.position = s.Position + s.Up * 8.2f;
                lt.color = s.IsBridge
                    ? new Color(0.76f, 0.90f, 1.0f)
                    : (s.IsTunnel ? new Color(1.0f, 0.68f, 0.24f) : new Color(1.0f, 0.80f, 0.46f));
            }
        }

        private void BuildRoadAndBarrierMeshes()
        {
            IReadOnlyList<SplineSample> samples = ActiveSpline.Samples;
            int n = samples.Count;

            List<Vector3> rVerts = new List<Vector3>(n * 2 + 2);
            List<Vector2> rUvs = new List<Vector2>(n * 2 + 2);
            List<int> rTris = new List<int>(n * 6);

            List<Vector3> bVerts = new List<Vector3>(n * 8);
            List<Vector2> bUvs = new List<Vector2>(n * 8);
            List<int> bTris = new List<int>(n * 24);

            List<Vector3> tVerts = new List<Vector3>();
            List<int> tTris = new List<int>();

            float wallHeight = 1.15f;
            float wallThick = 0.55f;

            for (int i = 0; i <= n; i++)
            {
                SplineSample s = samples[i % n];
                float halfW = s.RoadWidth * 0.5f;
                float uDist = i == n ? ActiveSpline.TotalLength / 28.0f : s.Distance / 28.0f;

                Vector3 left = s.Position - s.Right * halfW;
                Vector3 right = s.Position + s.Right * halfW;

                rVerts.Add(left);
                rVerts.Add(right);
                rUvs.Add(new Vector2(0f, uDist));
                rUvs.Add(new Vector2(1f, uDist));

                // Left & right raised concrete barriers (inner faces + tops)
                Vector3 lInBot = left;
                Vector3 lInTop = left + s.Up * wallHeight;
                Vector3 lOutTop = lInTop - s.Right * wallThick;

                Vector3 rInBot = right;
                Vector3 rInTop = right + s.Up * wallHeight;
                Vector3 rOutTop = rInTop + s.Right * wallThick;

                bVerts.Add(lInBot);
                bVerts.Add(lInTop);
                bVerts.Add(lOutTop);
                bVerts.Add(rInBot);
                bVerts.Add(rInTop);
                bVerts.Add(rOutTop);

                for (int k = 0; k < 6; k++)
                {
                    bUvs.Add(new Vector2(uDist * 2.0f, k % 3 == 1 ? 1f : 0f));
                }

                if (i < n)
                {
                    int ri = i * 2;
                    rTris.Add(ri);
                    rTris.Add(ri + 2);
                    rTris.Add(ri + 1);
                    rTris.Add(ri + 1);
                    rTris.Add(ri + 2);
                    rTris.Add(ri + 3);

                    int bi = i * 6;
                    int bn = (i + 1) * 6;

                    // Left inner barrier face
                    AddQuad(bTris, bi + 0, bn + 0, bn + 1, bi + 1);
                    AddQuad(bTris, bi + 1, bn + 1, bn + 2, bi + 2);

                    // Right inner barrier face
                    AddQuad(bTris, bi + 4, bn + 4, bn + 3, bi + 3);
                    AddQuad(bTris, bi + 5, bn + 5, bn + 4, bi + 4);

                    if (s.IsTunnel)
                    {
                        SplineSample sn = samples[(i + 1) % n];
                        int ti = tVerts.Count;
                        float hT = 7.4f;
                        tVerts.Add(left + s.Up * hT);
                        tVerts.Add(right + s.Up * hT);
                        tVerts.Add(sn.Position - sn.Right * (sn.RoadWidth * 0.5f) + sn.Up * hT);
                        tVerts.Add(sn.Position + sn.Right * (sn.RoadWidth * 0.5f) + sn.Up * hT);
                        tTris.Add(ti + 0);
                        tTris.Add(ti + 1);
                        tTris.Add(ti + 2);
                        tTris.Add(ti + 2);
                        tTris.Add(ti + 1);
                        tTris.Add(ti + 3);
                    }
                }
            }

            Mesh roadMesh = new Mesh { name = "ShutoRoadDeck" };
            roadMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            roadMesh.SetVertices(rVerts);
            roadMesh.SetUVs(0, rUvs);
            roadMesh.SetTriangles(rTris, 0);
            roadMesh.RecalculateNormals();
            roadMesh.RecalculateBounds();

            GameObject roadObj = new GameObject("ShutoRoadDeck");
            roadObj.transform.SetParent(_worldRoot.transform, false);
            roadObj.AddComponent<MeshFilter>().sharedMesh = roadMesh;
            roadObj.AddComponent<MeshRenderer>().sharedMaterial = _asphaltMat;
            MeshCollider roadCol = roadObj.AddComponent<MeshCollider>();
            roadCol.sharedMesh = roadMesh;

            Mesh barrierMesh = new Mesh { name = "ShutoConcreteBarriers" };
            barrierMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            barrierMesh.SetVertices(bVerts);
            barrierMesh.SetUVs(0, bUvs);
            barrierMesh.SetTriangles(bTris, 0);
            barrierMesh.RecalculateNormals();
            barrierMesh.RecalculateBounds();

            GameObject barObj = new GameObject("ShutoConcreteBarriers");
            barObj.transform.SetParent(_worldRoot.transform, false);
            barObj.AddComponent<MeshFilter>().sharedMesh = barrierMesh;
            barObj.AddComponent<MeshRenderer>().sharedMaterial = _barrierMat;

            if (tVerts.Count > 0)
            {
                Mesh tunMesh = new Mesh { name = "ShutoTunnelCanopy" };
                tunMesh.SetVertices(tVerts);
                tunMesh.SetTriangles(tTris, 0);
                tunMesh.RecalculateNormals();
                GameObject tunObj = new GameObject("ShutoTunnelCanopy");
                tunObj.transform.SetParent(_worldRoot.transform, false);
                tunObj.AddComponent<MeshFilter>().sharedMesh = tunMesh;
                tunObj.AddComponent<MeshRenderer>().sharedMaterial = _tunnelRoofMat;
            }
        }

        private void PlaceHighwayProps()
        {
            GameObject lampPrefab = LoadEnv("Shuto_StreetLamp_Double");
            GameObject gantryPrefab = LoadEnv("Shuto_OverheadSignGantry");
            GameObject pillarPrefab = LoadEnv("Shuto_ConcretePillar");
            GameObject portalPrefab = LoadEnv("Shuto_TunnelPortal");
            GameObject tollPrefab = LoadEnv("Shuto_TollBooth");

            Transform propsParent = new GameObject("HighwayProps").transform;
            propsParent.SetParent(_worldRoot.transform, false);

            float len = ActiveSpline.TotalLength;
            bool prevTunnel = false;

            for (float d = 0f; d < len; d += 38f)
            {
                SplineSample s = ActiveSpline.SampleAtDistance(d);
                Quaternion rot = Quaternion.LookRotation(s.Forward, Vector3.up);

                // Elevated double street lamp alternating sides
                if (lampPrefab != null && !s.IsTunnel)
                {
                    float side = ((int)(d / 38f) % 2 == 0) ? 1f : -1f;
                    Vector3 lPos = s.Position + s.Right * (side * (s.RoadWidth * 0.5f + 0.5f));
                    Instantiate(lampPrefab, lPos, rot, propsParent);
                }

                // Concrete viaduct pillar beneath elevated sections (top sits cleanly flush beneath asphalt deck)
                if (pillarPrefab != null && !s.IsTunnel && !s.IsBridge && ((int)(d / 38f) % 2 == 0))
                {
                    Vector3 pPos = new Vector3(s.Position.x, s.Position.y - 15.2f, s.Position.z);
                    Instantiate(pillarPrefab, pPos, rot, propsParent);
                }

                // Glowing shoulder reflector studs for high-speed corner sightlines
                if (((int)(d / 38f) % 1 == 0))
                {
                    for (float sx = -1f; sx <= 1f; sx += 2f)
                    {
                        GameObject stud = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        stud.transform.SetParent(propsParent, false);
                        stud.transform.position = s.Position + s.Right * (sx * (s.RoadWidth * 0.48f)) + s.Up * 0.9f;
                        stud.transform.rotation = rot;
                        stud.transform.localScale = new Vector3(0.18f, 0.28f, 0.45f);
                        stud.GetComponent<Renderer>().sharedMaterial = _catEyeMat;
                        if (Application.isPlaying) Destroy(stud.GetComponent<Collider>());
                        else DestroyImmediate(stud.GetComponent<Collider>());
                    }
                }

                // Tunnel portal at transitions
                if (portalPrefab != null && s.IsTunnel != prevTunnel)
                {
                    Instantiate(portalPrefab, s.Position, rot, propsParent);
                }

                prevTunnel = s.IsTunnel;
            }

            // Overhead green highway sign gantries
            if (gantryPrefab != null)
            {
                for (float d = 140f; d < len; d += 340f)
                {
                    SplineSample s = ActiveSpline.SampleAtDistance(d);
                    if (s.IsTunnel)
                    {
                        continue;
                    }

                    GameObject g = Instantiate(gantryPrefab, s.Position, Quaternion.LookRotation(s.Forward, Vector3.up), propsParent);
                    float scaleX = s.RoadWidth / 14.5f;
                    g.transform.localScale = new Vector3(scaleX, 1f, 1f);
                }
            }

            // Iconic mainline ETC tollgate near the start straight
            if (tollPrefab != null)
            {
                SplineSample ts = ActiveSpline.SampleAtDistance(280f);
                Instantiate(tollPrefab, ts.Position, Quaternion.LookRotation(ts.Forward, Vector3.up), propsParent);
            }
        }

        private void PlaceLandmarksAndSkyline(CourseId courseId)
        {
            Transform city = new GameObject("TokyoSkyline").transform;
            city.SetParent(_worldRoot.transform, false);

            GameObject redTower = LoadEnv("Tokyo_RedTower");
            GameObject bridge = LoadEnv("Tokyo_SuspensionBridge");
            GameObject crane = LoadEnv("Tokyo_BayGantryCrane");
            GameObject[] towers =
            {
                LoadEnv("Skyscraper_ShiodomeTower"),
                LoadEnv("Skyscraper_RoppongiHex"),
                LoadEnv("Skyscraper_MarunouchiGlass")
            };

            if (redTower != null)
            {
                Vector3 tPos = courseId == CourseId.WanganBayshore
                    ? new Vector3(-290f, 0f, 760f)
                    : new Vector3(380f, 0f, 190f);
                GameObject rt = Instantiate(redTower, tPos, Quaternion.identity, city);
                rt.transform.localScale = Vector3.one * 1.45f;
            }

            if (bridge != null)
            {
                Vector3 bPos = courseId == CourseId.WanganBayshore
                    ? new Vector3(260f, 0f, 1480f)
                    : new Vector3(1140f, 0f, 120f);
                GameObject br = Instantiate(bridge, bPos, Quaternion.Euler(0f, 18f, 0f), city);
                br.transform.localScale = Vector3.one * 2.1f;
            }

            if (crane != null && courseId == CourseId.WanganBayshore)
            {
                for (float d = 320f; d < ActiveSpline.TotalLength; d += 320f)
                {
                    SplineSample cs = ActiveSpline.SampleAtDistance(d);
                    if (cs.IsTunnel || cs.IsBridge)
                    {
                        continue;
                    }

                    Vector3 cranePos = cs.Position + cs.Right * 185f;
                    cranePos.y = 0f;
                    Instantiate(crane, cranePos, Quaternion.LookRotation(-cs.Right, Vector3.up), city);
                }
            }

            // Procedural illuminated Tokyo high-rise clusters flanking the expressway
            System.Random rng = new System.Random((int)courseId * 7919 + 42);
            float len = ActiveSpline.TotalLength;

            for (float d = 0f; d < len; d += 120f)
            {
                SplineSample s = ActiveSpline.SampleAtDistance(d);
                if (s.IsTunnel || s.IsBridge)
                {
                    continue;
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    if (courseId == CourseId.WanganBayshore && side < 0 && rng.NextDouble() < 0.45)
                    {
                        continue;
                    }

                    GameObject prefab = towers[rng.Next(towers.Length)];
                    if (prefab == null)
                    {
                        continue;
                    }

                    float offset = 68f + (float)rng.NextDouble() * 145f;
                    Vector3 pos = s.Position + s.Right * (side * offset);
                    pos.y = 0f;

                    float hScale = 0.65f + (float)rng.NextDouble() * 1.15f;
                    GameObject bld = Instantiate(prefab, pos, Quaternion.Euler(0f, rng.Next(0, 4) * 90f, 0f), city);
                    bld.transform.localScale = new Vector3(1.0f + (float)rng.NextDouble() * 0.45f, hScale, 1.0f + (float)rng.NextDouble() * 0.45f);
                }
            }
        }

        private static GameObject LoadEnv(string name)
        {
            return Resources.Load<GameObject>($"Prefabs/Environment/{name}");
        }

        private static void AddQuad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a);
            tris.Add(b);
            tris.Add(c);
            tris.Add(a);
            tris.Add(c);
            tris.Add(d);
        }
    }
}
