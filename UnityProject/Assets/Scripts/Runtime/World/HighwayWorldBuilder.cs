using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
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
        private Material _guardrailSteelMat;
        private Material _girderMat;
        private Material _jointMat;
        private Material _soundWallMat;
        private Material _catEyeMat;
        private Material _chevronMat;
        private Material _tunnelTileMat;
        private Material _tunnelCeilMat;
        private Material _tunnelSodiumMat;
        private Material _tunnelExitMat;
        private Material _jetFanMat;
        private Material _bayWaterMat;
        private Material _urbanGroundMat;
        private Material _canalWaterMat;
        private Material _avenueLampMat;
        private Material _billboardMat;
        private Material _containerRedMat;
        private Material _containerBlueMat;
        private Material _containerGreenMat;
        private Material _containerAmberMat;
        private Material _beaconRedMat;
        private Material _beaconWhiteMat;
        private readonly List<Light> _rollingLights = new List<Light>();

        private sealed class MeshBatch
        {
            private readonly List<Vector3> _verts = new List<Vector3>();
            private readonly List<Vector3> _norms = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<int> _tris = new List<int>();
            private static readonly Vector3[] CubeFaceNormals =
            {
                Vector3.back, Vector3.forward, Vector3.left, Vector3.right, Vector3.up, Vector3.down
            };
            private static readonly Vector3[,] CubeFaceVerts =
            {
                { new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(-0.5f, 0.5f,-0.5f), new Vector3( 0.5f, 0.5f,-0.5f), new Vector3( 0.5f,-0.5f,-0.5f) },
                { new Vector3( 0.5f,-0.5f, 0.5f), new Vector3( 0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f,-0.5f, 0.5f) },
                { new Vector3(-0.5f,-0.5f, 0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3(-0.5f, 0.5f,-0.5f), new Vector3(-0.5f,-0.5f,-0.5f) },
                { new Vector3( 0.5f,-0.5f,-0.5f), new Vector3( 0.5f, 0.5f,-0.5f), new Vector3( 0.5f, 0.5f, 0.5f), new Vector3( 0.5f,-0.5f, 0.5f) },
                { new Vector3(-0.5f, 0.5f,-0.5f), new Vector3(-0.5f, 0.5f, 0.5f), new Vector3( 0.5f, 0.5f, 0.5f), new Vector3( 0.5f, 0.5f,-0.5f) },
                { new Vector3(-0.5f,-0.5f, 0.5f), new Vector3(-0.5f,-0.5f,-0.5f), new Vector3( 0.5f,-0.5f,-0.5f), new Vector3( 0.5f,-0.5f, 0.5f) }
            };

            public int VertexCount => _verts.Count;

            public void AddBox(Vector3 pos, Vector3 scale, Quaternion rot, float uvScaleX = 1f, float uvScaleY = 1f)
            {
                for (int f = 0; f < 6; f++)
                {
                    int baseIdx = _verts.Count;
                    Vector3 n = rot * CubeFaceNormals[f];
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 local = Vector3.Scale(CubeFaceVerts[f, k], scale);
                        _verts.Add(pos + rot * local);
                        _norms.Add(n);
                    }
                    _uvs.Add(new Vector2(0f, 0f));
                    _uvs.Add(new Vector2(0f, uvScaleY));
                    _uvs.Add(new Vector2(uvScaleX, uvScaleY));
                    _uvs.Add(new Vector2(uvScaleX, 0f));
                    _tris.Add(baseIdx);
                    _tris.Add(baseIdx + 1);
                    _tris.Add(baseIdx + 2);
                    _tris.Add(baseIdx);
                    _tris.Add(baseIdx + 2);
                    _tris.Add(baseIdx + 3);
                }
            }

            public void AddQuadUv(Vector3 pos, Vector3 scale, Quaternion rot, Rect uvRect)
            {
                Vector3 half = scale * 0.5f;
                Vector3[] corners =
                {
                    pos + rot * new Vector3(-half.x, -half.y, 0f),
                    pos + rot * new Vector3(-half.x,  half.y, 0f),
                    pos + rot * new Vector3( half.x,  half.y, 0f),
                    pos + rot * new Vector3( half.x, -half.y, 0f)
                };
                Vector3 n = rot * Vector3.back;
                int b = _verts.Count;
                for (int i = 0; i < 4; i++)
                {
                    _verts.Add(corners[i]);
                    _norms.Add(n);
                }
                _uvs.Add(new Vector2(uvRect.xMin, uvRect.yMin));
                _uvs.Add(new Vector2(uvRect.xMin, uvRect.yMax));
                _uvs.Add(new Vector2(uvRect.xMax, uvRect.yMax));
                _uvs.Add(new Vector2(uvRect.xMax, uvRect.yMin));
                _tris.Add(b); _tris.Add(b + 1); _tris.Add(b + 2);
                _tris.Add(b); _tris.Add(b + 2); _tris.Add(b + 3);
            }

            public GameObject Flush(Transform parent, string name, Material mat)
            {
                if (_verts.Count == 0 || mat == null) return null;
                Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(_verts);
                mesh.SetNormals(_norms);
                mesh.SetUVs(0, _uvs);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateBounds();

                GameObject go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                return go;
            }
        }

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
            BuildRoadAndTunnels();
            PlaceHighwayProps(courseId);
            PlaceFlyoversAndStartArch();
            PlaceLandmarksAndSkyline(courseId);
            PlaceBayshorePlaza(courseId);
            CreateRollingLights();
        }

        public void ClearWorld()
        {
            _rollingLights.Clear();

            if (_worldRoot == null)
            {
                return;
            }

            SafeDestroy(_worldRoot);
            _worldRoot = null;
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
                if (alb != null) { alb.wrapMode = TextureWrapMode.Repeat; if (_asphaltMat.HasProperty("_BaseMap")) _asphaltMat.SetTexture("_BaseMap", alb); }
                if (nrm != null) { nrm.wrapMode = TextureWrapMode.Repeat; _asphaltMat.EnableKeyword("_NORMALMAP"); if (_asphaltMat.HasProperty("_BumpMap")) _asphaltMat.SetTexture("_BumpMap", nrm); if (_asphaltMat.HasProperty("_BumpScale")) _asphaltMat.SetFloat("_BumpScale", 0.16f); }
                if (_asphaltMat.HasProperty("_Smoothness")) _asphaltMat.SetFloat("_Smoothness", 0.62f);
                if (_asphaltMat.HasProperty("_Metallic")) _asphaltMat.SetFloat("_Metallic", 0.06f);
                if (_asphaltMat.HasProperty("_BaseColor")) _asphaltMat.SetColor("_BaseColor", new Color(0.76f, 0.78f, 0.84f));
            }

            if (_barrierMat == null && tplLit != null)
            {
                _barrierMat = new Material(tplLit);
                Texture2D barb = Resources.Load<Texture2D>("Textures/Barrier_Concrete_Albedo");
                if (barb != null) { barb.wrapMode = TextureWrapMode.Repeat; if (_barrierMat.HasProperty("_BaseMap")) _barrierMat.SetTexture("_BaseMap", barb); }
                if (_barrierMat.HasProperty("_Smoothness")) _barrierMat.SetFloat("_Smoothness", 0.22f);
            }

            if (_guardrailSteelMat == null && tplLit != null)
            {
                _guardrailSteelMat = MakeSolid(tplLit, new Color(0.58f, 0.61f, 0.66f), 0.78f, 0.45f);
            }

            if (_girderMat == null && tplLit != null)
            {
                _girderMat = MakeSolid(tplLit, new Color(0.24f, 0.26f, 0.29f), 0.25f, 0.28f);
            }

            if (_jointMat == null && tplLit != null)
            {
                _jointMat = MakeSolid(tplLit, new Color(0.14f, 0.15f, 0.17f), 0.65f, 0.36f);
            }

            // Authentic metallic louvered acoustic highway sound wall (replaces fake cyan slab!)
            if (_soundWallMat == null)
            {
                _soundWallMat = Resources.Load<Material>("Materials/Env_SoundWall") ?? MakeSolid(tplLit, new Color(0.32f, 0.36f, 0.39f), 0.45f, 0.32f);
            }

            // Authentic ceramic-tiled Shuto tunnel wall with orange safety waist band
            if (_tunnelTileMat == null)
            {
                _tunnelTileMat = Resources.Load<Material>("Materials/Env_TunnelTile") ?? MakeSolid(tplLit, new Color(0.55f, 0.53f, 0.48f), 0.10f, 0.42f);
            }

            if (_tunnelCeilMat == null && tplLit != null)
            {
                _tunnelCeilMat = MakeSolid(tplLit, new Color(0.16f, 0.17f, 0.18f), 0.12f, 0.24f);
            }

            if (_jetFanMat == null && tplLit != null)
            {
                _jetFanMat = MakeSolid(tplLit, new Color(0.28f, 0.30f, 0.33f), 0.68f, 0.38f);
            }

            if (_billboardMat == null)
            {
                _billboardMat = Resources.Load<Material>("Materials/Env_TokyoBillboard") ?? MakeEmissive(tplEm, Color.white, Color.white * 0.9f);
            }

            if (_catEyeMat == null && tplUnlit != null)
            {
                _catEyeMat = new Material(tplUnlit);
                if (_catEyeMat.HasProperty("_BaseColor")) _catEyeMat.SetColor("_BaseColor", new Color(1.0f, 0.72f, 0.16f));
            }

            if (_chevronMat == null && tplEm != null)
            {
                _chevronMat = MakeEmissive(tplEm, new Color(1.0f, 0.76f, 0.08f), new Color(1.0f, 0.68f, 0.06f) * 3.2f);
            }

            if (_tunnelSodiumMat == null && tplEm != null)
            {
                _tunnelSodiumMat = MakeEmissive(tplEm, new Color(1.0f, 0.74f, 0.32f), new Color(1.0f, 0.68f, 0.24f) * 5.2f);
            }

            if (_tunnelExitMat == null && tplEm != null)
            {
                _tunnelExitMat = MakeEmissive(tplEm, new Color(0.12f, 0.85f, 0.38f), new Color(0.10f, 0.88f, 0.36f) * 3.4f);
            }

            if (_bayWaterMat == null && tplLit != null)
            {
                _bayWaterMat = MakeSolid(tplLit, new Color(0.010f, 0.018f, 0.036f), 0.32f, 0.86f);
            }

            if (_canalWaterMat == null && tplLit != null)
            {
                _canalWaterMat = MakeSolid(tplLit, new Color(0.012f, 0.022f, 0.042f), 0.28f, 0.84f);
            }

            if (_urbanGroundMat == null && tplLit != null)
            {
                _urbanGroundMat = MakeSolid(tplLit, new Color(0.026f, 0.028f, 0.034f), 0.05f, 0.22f);
            }

            if (_avenueLampMat == null && tplEm != null)
            {
                _avenueLampMat = MakeEmissive(tplEm, new Color(1.0f, 0.82f, 0.56f), new Color(1.0f, 0.76f, 0.44f) * 2.1f);
            }

            if (_containerRedMat == null && tplLit != null) _containerRedMat = MakeSolid(tplLit, new Color(0.62f, 0.14f, 0.12f), 0.25f, 0.35f);
            if (_containerBlueMat == null && tplLit != null) _containerBlueMat = MakeSolid(tplLit, new Color(0.12f, 0.28f, 0.56f), 0.25f, 0.35f);
            if (_containerGreenMat == null && tplLit != null) _containerGreenMat = MakeSolid(tplLit, new Color(0.12f, 0.42f, 0.24f), 0.25f, 0.35f);
            if (_containerAmberMat == null && tplLit != null) _containerAmberMat = MakeSolid(tplLit, new Color(0.76f, 0.48f, 0.10f), 0.25f, 0.35f);

            if (_beaconRedMat == null && tplEm != null) _beaconRedMat = MakeEmissive(tplEm, new Color(1.0f, 0.18f, 0.12f), new Color(1.0f, 0.16f, 0.10f) * 7.5f);
            if (_beaconWhiteMat == null && tplEm != null) _beaconWhiteMat = MakeEmissive(tplEm, new Color(1.0f, 0.96f, 0.86f), new Color(1.0f, 0.95f, 0.84f) * 7.0f);
        }

        private static Material MakeSolid(Material tpl, Color col, float metallic, float smooth)
        {
            Material m = new Material(tpl);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            return m;
        }

        private static Material MakeEmissive(Material tpl, Color baseCol, Color emCol)
        {
            Material m = new Material(tpl);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emCol);
            return m;
        }

        private void BuildNightBackdrop(CourseId courseId)
        {
            Material sky = Resources.Load<Material>("Materials/NightTokyo_Skybox");
            Cubemap cube = Resources.Load<Cubemap>("Materials/NightTokyo_Cubemap");
            if (sky != null) RenderSettings.skybox = sky;
            if (cube != null)
            {
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = cube;
                RenderSettings.reflectionIntensity = 0.88f;
            }

            bool isWangan = courseId == CourseId.WanganBayshore;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = isWangan ? "TokyoBayPlane" : "TokyoUrbanGround";
            ground.transform.SetParent(_worldRoot.transform, false);
            ground.transform.position = new Vector3(isWangan ? 950f : 0f, -12f, isWangan ? -300f : 0f);
            ground.transform.localScale = new Vector3(1400f, 1f, 1400f);
            Renderer gr = ground.GetComponent<Renderer>();
            if (gr != null) gr.sharedMaterial = isWangan ? _bayWaterMat : _urbanGroundMat;
            SafeDestroy(ground.GetComponent<Collider>());

            // Subtle authentic Tokyo ground-level river/canal channels & muted streetlamps (NO Tron grid!)
            if (!isWangan)
            {
                MeshBatch canals = new MeshBatch();
                canals.AddBox(new Vector3(1900f, -11.8f, 100f), new Vector3(95f, 0.2f, 3400f), Quaternion.identity);    // Sumida / Tsukiji moat edge
                canals.AddBox(new Vector3(-1880f, -11.8f, 400f), new Vector3(68f, 0.2f, 2600f), Quaternion.identity);  // Outer moat canal
                canals.AddBox(new Vector3(0f, -11.8f, 0f), new Vector3(820f, 0.2f, 680f), Quaternion.identity);        // Imperial Palace moat basin
                canals.Flush(_worldRoot.transform, "TokyoCanals", _canalWaterMat);

                MeshBatch lamps = new MeshBatch();
                System.Random lrng = new System.Random(101);
                for (int ix = -2200; ix <= 2200; ix += 240)
                {
                    for (int iz = -2600; iz <= 2600; iz += 240)
                    {
                        if (Mathf.Abs(ix) < 600 && Mathf.Abs(iz) < 550) continue; // Imperial Palace dark forest park!
                        float jx = (float)(lrng.NextDouble() - 0.5) * 40f;
                        float jz = (float)(lrng.NextDouble() - 0.5) * 40f;
                        lamps.AddBox(new Vector3(ix + jx, -11.2f, iz + jz), new Vector3(1.6f, 0.6f, 1.6f), Quaternion.identity);
                    }
                }
                lamps.Flush(_worldRoot.transform, "GroundStreetDots", _avenueLampMat);
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.014f, 0.018f, 0.036f);
            RenderSettings.fogDensity = isWangan ? 0.00038f : 0.00052f;
            RenderSettings.ambientLight = new Color(0.070f, 0.086f, 0.130f);
        }

        private void BuildRoadAndTunnels()
        {
            IReadOnlyList<SplineSample> samples = ActiveSpline.Samples;
            int n = samples.Count;

            List<Vector3> rVerts = new List<Vector3>(n * 2 + 2);
            List<Vector2> rUvs = new List<Vector2>(n * 2 + 2);
            List<int> rTris = new List<int>(n * 6);

            List<Vector3> bVerts = new List<Vector3>(n * 6 + 6);
            List<Vector2> bUvs = new List<Vector2>(n * 6 + 6);
            List<int> bTris = new List<int>(n * 24);

            List<Vector3> twVerts = new List<Vector3>();
            List<Vector2> twUvs = new List<Vector2>();
            List<int> twTris = new List<int>();

            List<Vector3> tcVerts = new List<Vector3>();
            List<int> tcTris = new List<int>();

            float wallHeight = 1.15f;
            float wallThick = 0.55f;
            float tunnelHeight = 7.4f;

            for (int i = 0; i <= n; i++)
            {
                SplineSample s = samples[i % n];
                float halfW = s.RoadWidth * 0.5f;
                float uDist = i == n ? ActiveSpline.TotalLength / 28.0f : s.Distance / 28.0f;
                float tU = i == n ? ActiveSpline.TotalLength / 14.0f : s.Distance / 14.0f;

                Vector3 left = s.Position - s.Right * halfW;
                Vector3 right = s.Position + s.Right * halfW;

                rVerts.Add(left);
                rVerts.Add(right);
                rUvs.Add(new Vector2(0f, uDist));
                rUvs.Add(new Vector2(1f, uDist));

                Vector3 lInTop = left + s.Up * wallHeight;
                Vector3 lOutTop = lInTop - s.Right * wallThick;
                Vector3 rInTop = right + s.Up * wallHeight;
                Vector3 rOutTop = rInTop + s.Right * wallThick;

                bVerts.Add(left);
                bVerts.Add(lInTop);
                bVerts.Add(lOutTop);
                bVerts.Add(right);
                bVerts.Add(rInTop);
                bVerts.Add(rOutTop);

                for (int k = 0; k < 6; k++)
                {
                    bUvs.Add(new Vector2(uDist * 2.0f, k % 3 == 1 ? 1f : 0f));
                }

                if (i >= n) continue;

                int ri = i * 2;
                rTris.Add(ri); rTris.Add(ri + 2); rTris.Add(ri + 1);
                rTris.Add(ri + 1); rTris.Add(ri + 2); rTris.Add(ri + 3);

                int bi = i * 6;
                int bn = (i + 1) * 6;
                AddQuad(bTris, bi + 0, bn + 0, bn + 1, bi + 1);
                AddQuad(bTris, bi + 1, bn + 1, bn + 2, bi + 2);
                AddQuad(bTris, bi + 4, bn + 4, bn + 3, bi + 3);
                AddQuad(bTris, bi + 5, bn + 5, bn + 4, bi + 4);

                if (!s.IsTunnel) continue;

                SplineSample sn = samples[(i + 1) % n];
                float tUn = (i + 1 == n) ? ActiveSpline.TotalLength / 14.0f : sn.Distance / 14.0f;
                Vector3 nLeft = sn.Position - sn.Right * (sn.RoadWidth * 0.5f);
                Vector3 nRight = sn.Position + sn.Right * (sn.RoadWidth * 0.5f);
                Vector3 lTop = left + s.Up * tunnelHeight;
                Vector3 rTop = right + s.Up * tunnelHeight;
                Vector3 nlTop = nLeft + sn.Up * tunnelHeight;
                Vector3 nrTop = nRight + sn.Up * tunnelHeight;

                AddTunnelQuadUv(twVerts, twUvs, twTris, left, lTop, nlTop, nLeft, tU, tUn);
                AddTunnelQuadUv(twVerts, twUvs, twTris, rTop, right, nRight, nrTop, tU, tUn);
                AddTunnelQuad(tcVerts, tcTris, lTop, rTop, nrTop, nlTop);
            }

            CreateMeshObject("ShutoRoadDeck", rVerts, rUvs, rTris, _asphaltMat, true);
            CreateMeshObject("ShutoConcreteBarriers", bVerts, bUvs, bTris, _barrierMat, false);

            if (twVerts.Count > 0)
            {
                CreateMeshObject("ShutoTunnelTiledWalls", twVerts, twUvs, twTris, _tunnelTileMat, false);
                CreateMeshObject("ShutoTunnelCeiling", tcVerts, null, tcTris, _tunnelCeilMat, false);
            }
        }

        private void CreateMeshObject(
            string objName,
            List<Vector3> verts,
            List<Vector2> uvs,
            List<int> tris,
            Material mat,
            bool addCollider)
        {
            Mesh mesh = new Mesh { name = objName, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(verts);
            if (uvs != null) mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject go = new GameObject(objName);
            go.transform.SetParent(_worldRoot.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (addCollider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private void PlaceHighwayProps(CourseId courseId)
        {
            GameObject lampPrefab = LoadEnv("Shuto_StreetLamp_Double");
            GameObject gantry1 = LoadEnv("Shuto_OverheadSignGantry");
            GameObject gantry2 = LoadEnv("Shuto_OverheadSignGantry2") ?? gantry1;
            GameObject pillarPrefab = LoadEnv("Shuto_ConcretePillar");
            GameObject portalPrefab = LoadEnv("Shuto_TunnelPortal");
            GameObject tollPrefab = LoadEnv("Shuto_TollBooth");

            Transform propsParent = new GameObject("HighwayProps").transform;
            propsParent.SetParent(_worldRoot.transform, false);

            MeshBatch railsBatch = new MeshBatch();
            MeshBatch girderBatch = new MeshBatch();
            MeshBatch jointBatch = new MeshBatch();
            MeshBatch soundWallBatch = new MeshBatch();
            MeshBatch catEyeBatch = new MeshBatch();
            MeshBatch chevronBatch = new MeshBatch();
            MeshBatch tunLampBatch = new MeshBatch();
            MeshBatch tunExitBatch = new MeshBatch();
            MeshBatch jetFanBatch = new MeshBatch();

            float len = ActiveSpline.TotalLength;
            bool prevTunnel = false;
            bool isC1 = courseId != CourseId.WanganBayshore;

            for (float d = 0f; d < len; d += 22f)
            {
                SplineSample s = ActiveSpline.SampleAtDistance(d);
                Quaternion rot = Quaternion.LookRotation(s.Forward, Vector3.up);
                int idx = Mathf.RoundToInt(d / 22f);

                if (s.IsTunnel)
                {
                    tunLampBatch.AddBox(s.Position + s.Up * 6.95f, new Vector3(s.RoadWidth * 0.54f, 0.14f, 0.50f), rot);

                    if (idx % 3 == 0)
                    {
                        for (float sx = -1f; sx <= 1f; sx += 2f)
                        {
                            Vector3 ePos = s.Position + s.Right * (sx * (s.RoadWidth * 0.485f)) + s.Up * 2.15f;
                            tunExitBatch.AddBox(ePos, new Vector3(0.16f, 1.15f, 0.85f), rot);
                        }
                    }

                    if (idx % 6 == 0)
                    {
                        for (float sx = -1f; sx <= 1f; sx += 2f)
                        {
                            Vector3 jfPos = s.Position + s.Right * (sx * 3.1f) + s.Up * 6.25f;
                            jetFanBatch.AddBox(jfPos, new Vector3(1.15f, 1.15f, 3.2f), rot);
                        }
                    }
                }
                else
                {
                    // Authentic concrete box-girder underside & steel expansion joints
                    girderBatch.AddBox(s.Position - s.Up * 1.15f, new Vector3(s.RoadWidth + 0.9f, 1.85f, 22.8f), rot);

                    if (idx % 2 == 0)
                    {
                        jointBatch.AddBox(s.Position + s.Up * 0.025f, new Vector3(s.RoadWidth - 0.1f, 0.04f, 0.42f), rot);
                    }

                    // Tubular steel top guardrail beams along both parapet walls
                    for (float sx = -1f; sx <= 1f; sx += 2f)
                    {
                        Vector3 railPos = s.Position + s.Right * (sx * (s.RoadWidth * 0.5f + 0.12f)) + s.Up * 1.38f;
                        railsBatch.AddBox(railPos, new Vector3(0.14f, 0.16f, 22.4f), rot);
                    }

                    if (Mathf.Abs(s.SignedCurvature) > 0.105f)
                    {
                        float outSign = s.SignedCurvature > 0f ? -1f : 1f;
                        Vector3 chPos = s.Position + s.Right * (outSign * (s.RoadWidth * 0.5f + 0.18f)) + s.Up * 1.95f;
                        chevronBatch.AddBox(chPos, new Vector3(0.18f, 0.92f, 1.60f), rot);
                    }

                    // Authentic louvered metallic acoustic walls along urban C1 stretches
                    if (isC1 && !s.IsBridge && (idx / 5) % 2 == 0)
                    {
                        for (float sx = -1f; sx <= 1f; sx += 2f)
                        {
                            Vector3 spPos = s.Position + s.Right * (sx * (s.RoadWidth * 0.5f + 0.30f)) + s.Up * 2.55f;
                            soundWallBatch.AddBox(spPos, new Vector3(0.22f, 2.85f, 22.2f), rot, 3.0f, 1.0f);
                        }
                    }

                    if (lampPrefab != null && idx % 3 == 0)
                    {
                        // Wangan uses classic central-median double-arm lamps; C1 alternates sides
                        Vector3 lPos = isC1
                            ? s.Position + s.Right * (((idx / 3) % 2 == 0 ? 1f : -1f) * (s.RoadWidth * 0.5f + 0.45f))
                            : s.Position + s.Right * (s.RoadWidth * 0.5f + 0.55f);
                        Instantiate(lampPrefab, lPos, rot, propsParent);
                    }

                    if (pillarPrefab != null && !s.IsBridge && idx % 5 == 0 && s.Position.y > 4f)
                    {
                        Vector3 pPos = new Vector3(s.Position.x, s.Position.y - 15.2f, s.Position.z);
                        Instantiate(pillarPrefab, pPos, rot, propsParent);
                    }
                }

                if (idx % 2 == 0)
                {
                    for (float sx = -1f; sx <= 1f; sx += 2f)
                    {
                        Vector3 stPos = s.Position + s.Right * (sx * (s.RoadWidth * 0.48f)) + s.Up * 0.92f;
                        catEyeBatch.AddBox(stPos, new Vector3(0.18f, 0.24f, 0.45f), rot);
                    }
                }

                if (portalPrefab != null && s.IsTunnel != prevTunnel)
                {
                    Quaternion pRot = s.IsTunnel ? Quaternion.LookRotation(-s.Forward, Vector3.up) : rot;
                    Instantiate(portalPrefab, s.Position, pRot, propsParent);
                }

                prevTunnel = s.IsTunnel;
            }

            railsBatch.Flush(propsParent, "GuardrailBeams", _guardrailSteelMat);
            girderBatch.Flush(propsParent, "ViaductGirders", _girderMat);
            jointBatch.Flush(propsParent, "ExpansionJoints", _jointMat);
            soundWallBatch.Flush(propsParent, "AcousticSoundWalls", _soundWallMat);
            catEyeBatch.Flush(propsParent, "CatEyes", _catEyeMat);
            chevronBatch.Flush(propsParent, "CurveChevrons", _chevronMat);
            tunLampBatch.Flush(propsParent, "TunnelSodiumBars", _tunnelSodiumMat);
            tunExitBatch.Flush(propsParent, "TunnelExitSigns", _tunnelExitMat);
            jetFanBatch.Flush(propsParent, "TunnelJetFans", _jetFanMat);

            // Geographically accurate district-specific overhead green kanji sign gantries
            Material signC1 = Resources.Load<Material>("Materials/Env_Sign_C1");
            Material signC1Shiba = Resources.Load<Material>("Materials/Env_Sign_C1_Shiba") ?? signC1;
            Material signC1Kasumi = Resources.Load<Material>("Materials/Env_Sign_C1_Kasumi") ?? signC1;
            Material signWangan = Resources.Load<Material>("Materials/Env_Sign_Wangan");
            Material signWanganHaneda = Resources.Load<Material>("Materials/Env_Sign_Wangan_Haneda") ?? signWangan;
            Material signWanganRainbow = Resources.Load<Material>("Materials/Env_Sign_Wangan_Rainbow") ?? signWangan;

            for (float d = 165f; d < len; d += 680f)
            {
                SplineSample s = ActiveSpline.SampleAtDistance(d);
                if (s.IsTunnel || gantry1 == null) continue;

                float t = d / Mathf.Max(1f, len);
                Material leftMat, rightMat;
                if (courseId == CourseId.C1Inner)
                {
                    if (t < 0.34f) { leftMat = signC1Kasumi; rightMat = signC1Kasumi; }
                    else if (t < 0.72f) { leftMat = signC1; rightMat = signC1; }
                    else { leftMat = signC1Shiba; rightMat = signWangan; }
                }
                else if (courseId == CourseId.C1Outer)
                {
                    if (t < 0.36f) { leftMat = signC1Kasumi; rightMat = signC1Shiba; }
                    else if (t < 0.68f) { leftMat = signC1Shiba; rightMat = signWanganHaneda; }
                    else { leftMat = signC1; rightMat = signC1; }
                }
                else
                {
                    if (t < 0.36f) { leftMat = signWanganHaneda; rightMat = signWanganHaneda; }
                    else if (t < 0.68f) { leftMat = signWanganHaneda; rightMat = signWanganRainbow; }
                    else { leftMat = signWanganRainbow; rightMat = signWangan; }
                }

                GameObject g = Instantiate(gantry1, s.Position, Quaternion.LookRotation(-s.Forward, Vector3.up), propsParent);
                g.transform.localScale = new Vector3(s.RoadWidth / 14.5f, 1f, 1f);
                ApplyGantrySigns(g, leftMat, rightMat);
            }

            // Oi Mainline ETC Tollgate (authentic position near start straight on Wangan or Shiba on C1)
            if (tollPrefab != null)
            {
                float tollDist = courseId == CourseId.WanganBayshore ? 6200f : 380f;
                SplineSample ts = ActiveSpline.SampleAtDistance(tollDist);
                Instantiate(tollPrefab, ts.Position, Quaternion.LookRotation(-ts.Forward, Vector3.up), propsParent);
            }
        }

        private void PlaceFlyoversAndStartArch()
        {
            Transform archRoot = new GameObject("FlyoversAndStartArch").transform;
            archRoot.SetParent(_worldRoot.transform, false);

            SplineSample start = ActiveSpline.SampleAtDistance(6f);
            Quaternion sRot = Quaternion.LookRotation(start.Forward, Vector3.up);
            float span = start.RoadWidth + 2.4f;

            MeshBatch beams = new MeshBatch();
            for (float sx = -1f; sx <= 1f; sx += 2f)
            {
                beams.AddBox(start.Position + start.Right * (sx * span * 0.5f) + start.Up * 4.5f, new Vector3(1.1f, 9.0f, 1.4f), sRot);
            }
            beams.AddBox(start.Position + start.Up * 8.6f, new Vector3(span + 1.2f, 1.25f, 1.4f), sRot);

            float[] ratios = { 0.16f, 0.44f, 0.72f, 0.89f };
            for (int i = 0; i < ratios.Length; i++)
            {
                SplineSample fs = ActiveSpline.SampleAtDistance(ActiveSpline.TotalLength * ratios[i]);
                if (fs.IsTunnel || fs.IsBridge) continue;

                Quaternion crossRot = Quaternion.LookRotation(fs.Right, Vector3.up);
                Vector3 deckPos = fs.Position + Vector3.up * 9.2f;
                beams.AddBox(deckPos, new Vector3(12.5f, 1.85f, 180f), crossRot);

                for (float sx = -1f; sx <= 1f; sx += 2f)
                {
                    beams.AddBox(fs.Position + fs.Right * (sx * 28f) + Vector3.up * 4.0f, new Vector3(2.8f, 18f, 2.8f), crossRot);
                }
            }
            beams.Flush(archRoot, "FlyoverAndStartStructure", _girderMat);

            MeshBatch startLight = new MeshBatch();
            startLight.AddBox(start.Position + start.Up * 8.05f, new Vector3(span - 0.6f, 0.24f, 1.55f), sRot);
            startLight.Flush(archRoot, "StartGateLamp", _tunnelSodiumMat);
        }

        private void PlaceLandmarksAndSkyline(CourseId courseId)
        {
            Transform city = new GameObject("TokyoSkyline").transform;
            city.SetParent(_worldRoot.transform, false);

            GameObject redTower = LoadEnv("Tokyo_RedTower");
            GameObject bridge = LoadEnv("Tokyo_SuspensionBridge");
            GameObject ferris = LoadEnv("Tokyo_OdaibaFerrisWheel");
            GameObject sphereBldg = LoadEnv("Tokyo_OdaibaSphereBldg");
            GameObject crane = LoadEnv("Tokyo_BayGantryCrane");
            GameObject[] towers =
            {
                LoadEnv("Skyscraper_ShiodomeTower"),
                LoadEnv("Skyscraper_RoppongiHex"),
                LoadEnv("Skyscraper_MarunouchiGlass")
            };

            bool isWangan = courseId == CourseId.WanganBayshore;

            // Tokyo Tower standing right by Shiba Park on C1, visible across bay on Wangan
            if (redTower != null)
            {
                Vector3 tPos = isWangan ? new Vector3(-680f, -12f, -1620f) : new Vector3(240f, -12f, -2180f);
                GameObject rt = Instantiate(redTower, tPos, Quaternion.identity, city);
                rt.transform.localScale = Vector3.one * 1.75f;
            }

            // Rainbow Bridge spanning the high +36m crossing on Wangan (or Edobashi deck on C1)
            if (bridge != null && isWangan)
            {
                SplineSample bs = FindMidBridgeSample();
                Vector3 bPos = new Vector3(bs.Position.x, bs.Position.y - 18.2f, bs.Position.z);
                Quaternion bRot = Quaternion.LookRotation(bs.Forward, Vector3.up);
                GameObject br = Instantiate(bridge, bPos, bRot, city);
                br.transform.localScale = new Vector3(1.25f, 1.45f, 2.2f);
            }

            // Iconic Odaiba Giant Ferris Wheel & Futuristic Sphere Building!
            if (isWangan)
            {
                if (ferris != null)
                {
                    GameObject fw = Instantiate(ferris, new Vector3(290f, -12f, 1180f), Quaternion.Euler(0f, 18f, 0f), city);
                    fw.transform.localScale = Vector3.one * 1.35f;
                }
                if (sphereBldg != null)
                {
                    GameObject sb = Instantiate(sphereBldg, new Vector3(-310f, -12f, 920f), Quaternion.Euler(0f, -15f, 0f), city);
                    sb.transform.localScale = Vector3.one * 1.45f;
                }

                // Oi Container Port: shipping containers + red gantry cranes
                PlaceContainerPort(city, crane);
                PlaceHanedaBeacons(city);
            }

            // Dense Ginza / Shimbashi / Kyobashi / Kanda skyline canyon + rooftop parody billboards!
            System.Random rng = new System.Random((int)courseId * 7919 + 42);
            MeshBatch billboards = new MeshBatch();
            float len = ActiveSpline.TotalLength;
            float spacing = isWangan ? 320f : 155f;

            for (float d = 0f; d < len; d += spacing)
            {
                SplineSample s = ActiveSpline.SampleAtDistance(d);
                if (s.IsTunnel || s.IsBridge) continue;

                for (int side = -1; side <= 1; side += 2)
                {
                    if (isWangan && d > 6800f && d < 12600f) continue; // Keep Haneda ocean horizon open!
                    if (isWangan && side < 0 && rng.NextDouble() < 0.55) continue;

                    GameObject prefab = towers[rng.Next(towers.Length)];
                    if (prefab == null) continue;

                    float offset = isWangan ? (135f + (float)rng.NextDouble() * 240f) : (52f + (float)rng.NextDouble() * 140f);
                    Vector3 pos = s.Position + s.Right * (side * offset);
                    pos.y = -12f;

                    float hScale = isWangan ? (0.65f + (float)rng.NextDouble() * 0.95f) : (0.58f + (float)rng.NextDouble() * 1.35f);
                    GameObject bld = Instantiate(prefab, pos, Quaternion.Euler(0f, rng.Next(0, 4) * 90f, 0f), city);
                    bld.transform.localScale = new Vector3(1.0f + (float)rng.NextDouble() * 0.5f, hScale, 1.0f + (float)rng.NextDouble() * 0.5f);

                    // Add glowing parody Japanese billboard facing the expressway on urban stretches
                    if (!isWangan && rng.NextDouble() < 0.45)
                    {
                        int adIdx = rng.Next(0, 8);
                        float u0 = (adIdx % 2) * 0.5f;
                        float v0 = (adIdx / 2) * 0.25f;
                        Rect uvRect = new Rect(u0, 0.75f - v0, 0.5f, 0.25f);
                        Vector3 bbPos = s.Position + s.Right * (side * (offset - 22f)) + Vector3.up * (12f + (float)rng.NextDouble() * 26f);
                        Quaternion bbRot = Quaternion.LookRotation(s.Right * side, Vector3.up);
                        billboards.AddQuadUv(bbPos, new Vector3(26f, 13f, 1f), bbRot, uvRect);
                    }
                }
            }
            billboards.Flush(city, "TokyoParodyBillboards", _billboardMat);
        }

        private void PlaceContainerPort(Transform city, GameObject crane)
        {
            MeshBatch cRed = new MeshBatch();
            MeshBatch cBlue = new MeshBatch();
            MeshBatch cGreen = new MeshBatch();
            MeshBatch cAmber = new MeshBatch();
            MeshBatch[] mats = { cRed, cBlue, cGreen, cAmber };
            System.Random rng = new System.Random(2026);

            for (float d = 5800f; d < 8600f; d += 260f)
            {
                SplineSample cs = ActiveSpline.SampleAtDistance(d);
                if (cs.IsTunnel || cs.IsBridge) continue;

                Quaternion rot = Quaternion.LookRotation(cs.Forward, Vector3.up);
                Vector3 basePos = cs.Position + cs.Right * -145f;
                basePos.y = -10.5f;

                if (crane != null)
                {
                    Instantiate(crane, basePos + cs.Right * -30f, Quaternion.LookRotation(-cs.Right, Vector3.up), city);
                }

                for (int row = 0; row < 4; row++)
                {
                    int stack = rng.Next(2, 5);
                    for (int h = 0; h < stack; h++)
                    {
                        Vector3 p = basePos + cs.Forward * ((row - 1.5f) * 14f) + Vector3.up * (h * 2.9f);
                        mats[rng.Next(4)].AddBox(p, new Vector3(6.2f, 2.75f, 12.2f), rot);
                    }
                }
            }

            cRed.Flush(city, "Containers_Red", _containerRedMat);
            cBlue.Flush(city, "Containers_Blue", _containerBlueMat);
            cGreen.Flush(city, "Containers_Green", _containerGreenMat);
            cAmber.Flush(city, "Containers_Amber", _containerAmberMat);
        }

        private void PlaceHanedaBeacons(Transform city)
        {
            MeshBatch poles = new MeshBatch();
            MeshBatch lightsRed = new MeshBatch();
            MeshBatch lightsWhite = new MeshBatch();

            // Iconic long approach light pier extending over Tokyo Bay alongside the 5km Haneda straight
            for (int i = 0; i < 24; i++)
            {
                float z = -2200f + i * 165f;
                Vector3 p = new Vector3(2220f, -12f, z);
                poles.AddBox(p + Vector3.up * 6f, new Vector3(1.1f, 12f, 1.1f), Quaternion.identity);
                if (i % 3 == 0)
                {
                    lightsWhite.AddBox(p + Vector3.up * 12.6f, new Vector3(6.5f, 1.1f, 1.1f), Quaternion.identity);
                }
                else
                {
                    lightsRed.AddBox(p + Vector3.up * 12.6f, new Vector3(4.5f, 0.9f, 0.9f), Quaternion.identity);
                }
            }

            poles.Flush(city, "HanedaBeaconPoles", _girderMat);
            lightsRed.Flush(city, "HanedaBeaconRed", _beaconRedMat);
            lightsWhite.Flush(city, "HanedaBeaconWhite", _beaconWhiteMat);
        }

        private void PlaceBayshorePlaza(CourseId courseId)
        {
            if (courseId != CourseId.WanganBayshore) return;

            SplineSample ps = ActiveSpline.SampleAtDistance(460f);
            Quaternion rot = Quaternion.LookRotation(ps.Forward, Vector3.up);
            Vector3 center = ps.Position + ps.Right * (ps.RoadWidth * 0.5f + 16f);

            Transform paRoot = new GameObject("BayshorePAPlaza").transform;
            paRoot.SetParent(_worldRoot.transform, false);

            MeshBatch pa = new MeshBatch();
            pa.AddBox(center + Vector3.down * 0.4f, new Vector3(28f, 0.8f, 88f), rot);
            pa.AddBox(center + ps.Right * 5f + Vector3.up * 6.2f, new Vector3(14f, 0.6f, 52f), rot);
            pa.Flush(paRoot, "TatsumiPABase", _girderMat);

            MeshBatch paLamp = new MeshBatch();
            paLamp.AddBox(center + ps.Right * 5f + Vector3.up * 5.8f, new Vector3(12f, 0.16f, 50f), rot);
            paLamp.Flush(paRoot, "TatsumiPALights", _tunnelSodiumMat);

            string[] showcaseIds = { "nissan_skyline_r34", "toyota_supra_jza80", "mazda_rx7_fd3s", "ferrari_f40" };
            for (int i = 0; i < showcaseIds.Length; i++)
            {
                GameObject pf = Resources.Load<GameObject>($"Prefabs/Cars/{showcaseIds[i]}");
                if (pf == null) continue;
                Vector3 slot = center + ps.Forward * (-18f + i * 12f) + ps.Right * 2f;
                Instantiate(pf, slot, rot * Quaternion.Euler(0f, -32f, 0f), paRoot);
            }
        }

        private SplineSample FindMidBridgeSample()
        {
            IReadOnlyList<SplineSample> samples = ActiveSpline.Samples;
            int first = -1, last = -1;
            for (int i = 0; i < samples.Count; i++)
            {
                if (!samples[i].IsBridge) continue;
                if (first < 0) first = i;
                last = i;
            }
            if (first < 0) return ActiveSpline.SampleAtDistance(ActiveSpline.TotalLength * 0.82f);
            return samples[(first + last) / 2];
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
                lt.intensity = 46f;
                lt.range = 44f;
                lt.color = new Color(1.0f, 0.78f, 0.44f);
                _rollingLights.Add(lt);
            }
            UpdateRollingLights();
        }

        public void UpdateRollingLights()
        {
            if (ActiveSpline == null || _rollingLights.Count == 0) return;
            Camera cam = Camera.main;
            Vector3 refPos = cam != null ? cam.transform.position : Vector3.zero;
            float baseDist = ActiveSpline.ProjectWorldPos(refPos, -1f, out _);
            float snapped = Mathf.Floor(baseDist / 44f) * 44f;

            for (int i = 0; i < _rollingLights.Count; i++)
            {
                Light lt = _rollingLights[i];
                if (lt == null) continue;
                SplineSample s = ActiveSpline.SampleAtDistance(snapped + (i - 1) * 44f);
                lt.transform.position = s.Position + s.Up * (s.IsTunnel ? 6.2f : 8.4f);
                lt.color = s.IsBridge
                    ? new Color(0.84f, 0.92f, 1.0f)
                    : (s.IsTunnel ? new Color(1.0f, 0.68f, 0.26f) : new Color(1.0f, 0.80f, 0.48f));
            }
        }

        private static void AddTunnelQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            AddQuad(tris, idx, idx + 1, idx + 2, idx + 3);
        }

        private static void AddTunnelQuadUv(List<Vector3> verts, List<Vector2> uvs, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u0, float u1)
        {
            int idx = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            uvs.Add(new Vector2(u0, 0f));
            uvs.Add(new Vector2(u0, 1f));
            uvs.Add(new Vector2(u1, 1f));
            uvs.Add(new Vector2(u1, 0f));
            AddQuad(tris, idx, idx + 1, idx + 2, idx + 3);
        }

        private static void ApplyGantrySigns(GameObject gantry, Material leftMat, Material rightMat)
        {
            foreach (Renderer r in gantry.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string mn = mats[i].name;
                    if (leftMat != null && (mn.Contains("Env_Sign_C1") || mn.Contains("Mat_SignC1")))
                    {
                        mats[i] = leftMat;
                        changed = true;
                    }
                    else if (rightMat != null && (mn.Contains("Env_Sign_Wangan") || mn.Contains("Mat_SignWangan")))
                    {
                        mats[i] = rightMat;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static GameObject LoadEnv(string name)
        {
            return Resources.Load<GameObject>($"Prefabs/Environment/{name}");
        }

        private static void AddQuad(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
        }

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
