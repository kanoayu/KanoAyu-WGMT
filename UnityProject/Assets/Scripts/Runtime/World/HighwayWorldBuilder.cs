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

        private void Awake()
        {
            Instance = this;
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
        }

        public void ClearWorld()
        {
            if (_worldRoot != null)
            {
                if (Application.isPlaying) Destroy(_worldRoot);
                else DestroyImmediate(_worldRoot);
                _worldRoot = null;
            }
        }

        private void EnsureMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");

            if (_asphaltMat == null)
            {
                _asphaltMat = new Material(urpLit);
                Texture2D alb = Resources.Load<Texture2D>("Textures/Road_Asphalt_Albedo");
                Texture2D nrm = Resources.Load<Texture2D>("Textures/Road_Asphalt_Normal");

                if (alb != null)
                {
                    alb.wrapMode = TextureWrapMode.Repeat;
                    _asphaltMat.mainTexture = alb;
                }

                if (nrm != null)
                {
                    nrm.wrapMode = TextureWrapMode.Repeat;
                    _asphaltMat.EnableKeyword("_NORMALMAP");
                    _asphaltMat.SetTexture("_BumpMap", nrm);
                    _asphaltMat.SetFloat("_BumpScale", 0.55f);
                }

                _asphaltMat.SetFloat("_Smoothness", 0.42f);
                _asphaltMat.SetFloat("_Metallic", 0.08f);
                _asphaltMat.color = new Color(0.86f, 0.89f, 0.96f);
            }

            if (_barrierMat == null)
            {
                _barrierMat = new Material(urpLit);
                Texture2D barb = Resources.Load<Texture2D>("Textures/Barrier_Concrete_Albedo");

                if (barb != null)
                {
                    barb.wrapMode = TextureWrapMode.Repeat;
                    _barrierMat.mainTexture = barb;
                }

                _barrierMat.SetFloat("_Smoothness", 0.22f);
            }

            if (_catEyeMat == null)
            {
                _catEyeMat = new Material(unlit);
                _catEyeMat.color = new Color(1.0f, 0.72f, 0.16f);
            }

            if (_tunnelRoofMat == null)
            {
                _tunnelRoofMat = new Material(urpLit);
                _tunnelRoofMat.color = new Color(0.18f, 0.19f, 0.22f);
                _tunnelRoofMat.SetFloat("_Smoothness", 0.15f);
            }

            if (_bayWaterMat == null)
            {
                _bayWaterMat = new Material(urpLit);
                _bayWaterMat.color = new Color(0.008f, 0.014f, 0.032f);
                _bayWaterMat.SetFloat("_Metallic", 0.25f);
                _bayWaterMat.SetFloat("_Smoothness", 0.45f);
            }

            if (_skylineMat == null)
            {
                _skylineMat = new Material(urpLit);
                Texture2D wa = Resources.Load<Texture2D>("Textures/Skyscraper_Windows_Albedo");
                Texture2D we = Resources.Load<Texture2D>("Textures/Skyscraper_Windows_Emission");

                if (wa != null)
                {
                    _skylineMat.mainTexture = wa;
                }

                if (we != null)
                {
                    _skylineMat.EnableKeyword("_EMISSION");
                    _skylineMat.SetTexture("_EmissionMap", we);
                    _skylineMat.SetColor("_EmissionColor", Color.white * 1.4f);
                }
            }
        }

        private void BuildNightBackdrop(CourseId courseId)
        {
            // Reflective Tokyo Bay water / dark ground plane beneath elevated expressway
            GameObject sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "TokyoBayPlane";
            sea.transform.SetParent(_worldRoot.transform, false);
            sea.transform.position = new Vector3(500f, -0.5f, courseId == CourseId.WanganBayshore ? 1050f : 220f);
            sea.transform.localScale = new Vector3(520f, 1f, 520f);
            sea.GetComponent<Renderer>().sharedMaterial = _bayWaterMat;
            if (Application.isPlaying) Destroy(sea.GetComponent<Collider>());
            else DestroyImmediate(sea.GetComponent<Collider>());

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.010f, 0.016f, 0.038f);
            RenderSettings.fogDensity = courseId == CourseId.WanganBayshore ? 0.0012f : 0.0016f;
            RenderSettings.ambientLight = new Color(0.16f, 0.20f, 0.32f);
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
                for (int i = 0; i < 6; i++)
                {
                    Instantiate(crane, new Vector3(-130f, 0f, 160f + i * 185f), Quaternion.Euler(0f, 90f, 0f), city);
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
