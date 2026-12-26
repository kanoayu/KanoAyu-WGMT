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
        private Material _soundPanelMat;
        private Material _catEyeMat;
        private Material _chevronMat;
        private Material _tunnelWallMat;
        private Material _tunnelSodiumMat;
        private Material _tunnelExitMat;
        private Material _neonCyanMat;
        private Material _neonAmberMat;
        private Material _bayWaterMat;
        private Material _urbanGroundMat;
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

            if (_soundPanelMat == null && tplEm != null)
            {
                _soundPanelMat = MakeEmissive(tplEm, new Color(0.08f, 0.20f, 0.30f), new Color(0.08f, 0.36f, 0.56f) * 0.45f);
            }

            if (_catEyeMat == null && tplUnlit != null)
            {
                _catEyeMat = new Material(tplUnlit);
                if (_catEyeMat.HasProperty("_BaseColor")) _catEyeMat.SetColor("_BaseColor", new Color(1.0f, 0.74f, 0.18f));
            }

            if (_chevronMat == null && tplEm != null)
            {
                _chevronMat = MakeEmissive(tplEm, new Color(1.0f, 0.78f, 0.10f), new Color(1.0f, 0.72f, 0.08f) * 3.8f);
            }

            if (_tunnelWallMat == null && tplLit != null)
            {
                _tunnelWallMat = new Material(tplLit);
                if (_tunnelWallMat.HasProperty("_BaseColor")) _tunnelWallMat.SetColor("_BaseColor", new Color(0.18f, 0.17f, 0.16f));
                if (_tunnelWallMat.HasProperty("_Smoothness")) _tunnelWallMat.SetFloat("_Smoothness", 0.35f);
            }

            if (_tunnelSodiumMat == null && tplEm != null)
            {
                _tunnelSodiumMat = MakeEmissive(tplEm, new Color(1.0f, 0.72f, 0.28f), new Color(1.0f, 0.68f, 0.22f) * 6.5f);
            }

            if (_tunnelExitMat == null && tplEm != null)
            {
                _tunnelExitMat = MakeEmissive(tplEm, new Color(0.12f, 0.92f, 0.44f), new Color(0.10f, 0.95f, 0.42f) * 4.5f);
            }

            if (_neonCyanMat == null && tplEm != null)
            {
                _neonCyanMat = MakeEmissive(tplEm, new Color(0.24f, 0.85f, 1.0f), new Color(0.22f, 0.84f, 1.0f) * 4.2f);
            }

            if (_neonAmberMat == null && tplEm != null)
            {
                _neonAmberMat = MakeEmissive(tplEm, new Color(1.0f, 0.62f, 0.18f), new Color(1.0f, 0.56f, 0.14f) * 3.6f);
            }

            if (_bayWaterMat == null && tplLit != null)
            {
                _bayWaterMat = new Material(tplLit);
                if (_bayWaterMat.HasProperty("_BaseColor")) _bayWaterMat.SetColor("_BaseColor", new Color(0.008f, 0.015f, 0.034f));
                if (_bayWaterMat.HasProperty("_Metallic")) _bayWaterMat.SetFloat("_Metallic", 0.35f);
                if (_bayWaterMat.HasProperty("_Smoothness")) _bayWaterMat.SetFloat("_Smoothness", 0.88f);
            }

            if (_urbanGroundMat == null && tplLit != null)
            {
                _urbanGroundMat = new Material(tplLit);
                if (_urbanGroundMat.HasProperty("_BaseColor")) _urbanGroundMat.SetColor("_BaseColor", new Color(0.014f, 0.018f, 0.030f));
                if (_urbanGroundMat.HasProperty("_Smoothness")) _urbanGroundMat.SetFloat("_Smoothness", 0.32f);
            }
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
                RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
                RenderSettings.customReflectionTexture = cube;
                RenderSettings.reflectionIntensity = 0.92f;
            }

            bool isWangan = courseId == CourseId.WanganBayshore;
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = isWangan ? "TokyoBayPlane" : "TokyoUrbanGround";
            ground.transform.SetParent(_worldRoot.transform, false);
            ground.transform.position = new Vector3(isWangan ? 600f : 120f, -12f, isWangan ? 1050f : 180f);
            ground.transform.localScale = new Vector3(580f, 1f, 580f);
            Renderer gr = ground.GetComponent<Renderer>();
            if (gr != null) gr.sharedMaterial = isWangan ? _bayWaterMat : _urbanGroundMat;
            SafeDestroy(ground.GetComponent<Collider>());

            // 都市部の地上大通りライトライン（C1高架下のにぎやかさ演出）
            if (!isWangan)
            {
                Transform avenues = new GameObject("UrbanAvenueGlows").transform;
                avenues.SetParent(_worldRoot.transform, false);

                for (int i = -6; i <= 6; i++)
                {
                    CreateBox(avenues, $"AvX_{i}", new Vector3(i * 190f, -11.6f, 200f), new Vector3(4.5f, 0.25f, 2400f), Quaternion.identity, _tunnelSodiumMat);
                    CreateBox(avenues, $"AvZ_{i}", new Vector3(120f, -11.6f, i * 190f), new Vector3(2400f, 0.25f, 4.5f), Quaternion.identity, _neonCyanMat);
                }
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.007f, 0.012f, 0.028f);
            RenderSettings.fogDensity = isWangan ? 0.00085f : 0.00125f;
            RenderSettings.ambientLight = new Color(0.055f, 0.075f, 0.125f);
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

            List<Vector3> tVerts = new List<Vector3>();
            List<int> tTris = new List<int>();

            float wallHeight = 1.15f;
            float wallThick = 0.55f;
            float tunnelHeight = 7.4f;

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

                if (i >= n)
                {
                    continue;
                }

                int ri = i * 2;
                rTris.Add(ri);
                rTris.Add(ri + 2);
                rTris.Add(ri + 1);
                rTris.Add(ri + 1);
                rTris.Add(ri + 2);
                rTris.Add(ri + 3);

                int bi = i * 6;
                int bn = (i + 1) * 6;
                AddQuad(bTris, bi + 0, bn + 0, bn + 1, bi + 1);
                AddQuad(bTris, bi + 1, bn + 1, bn + 2, bi + 2);
                AddQuad(bTris, bi + 4, bn + 4, bn + 3, bi + 3);
                AddQuad(bTris, bi + 5, bn + 5, bn + 4, bi + 4);

                if (!s.IsTunnel)
                {
                    continue;
                }

                SplineSample sn = samples[(i + 1) % n];
                Vector3 nLeft = sn.Position - sn.Right * (sn.RoadWidth * 0.5f);
                Vector3 nRight = sn.Position + sn.Right * (sn.RoadWidth * 0.5f);
                Vector3 lTop = left + s.Up * tunnelHeight;
                Vector3 rTop = right + s.Up * tunnelHeight;
                Vector3 nlTop = nLeft + sn.Up * tunnelHeight;
                Vector3 nrTop = nRight + sn.Up * tunnelHeight;

                // 天井＋両側トンネル壁の完全3D筐体
                AddTunnelQuad(tVerts, tTris, lTop, rTop, nrTop, nlTop);
                AddTunnelQuad(tVerts, tTris, left, lTop, nlTop, nLeft);
                AddTunnelQuad(tVerts, tTris, rTop, right, nRight, nrTop);
            }

            CreateMeshObject("ShutoRoadDeck", rVerts, rUvs, rTris, _asphaltMat, true);
            CreateMeshObject("ShutoConcreteBarriers", bVerts, bUvs, bTris, _barrierMat, false);

            if (tVerts.Count > 0)
            {
                CreateMeshObject("ShutoTunnelShell", tVerts, null, tTris, _tunnelWallMat, false);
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
            Mesh mesh = new Mesh { name = objName };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            if (uvs != null) mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject go = new GameObject(objName);
            go.transform.SetParent(_worldRoot.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;

            if (addCollider)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        private void PlaceHighwayProps(CourseId courseId)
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
            bool isC1 = courseId != CourseId.WanganBayshore;

            for (float d = 0f; d < len; d += 18f)
            {
                SplineSample s = ActiveSpline.SampleAtDistance(d);
                Quaternion rot = Quaternion.LookRotation(s.Forward, Vector3.up);
                int idx = Mathf.RoundToInt(d / 18f);

                // トンネル内部: 頭上ナトリウム照明バー＆60m間隔の緑色非常口パネル
                if (s.IsTunnel)
                {
                    CreateBox(propsParent, $"TunLamp_{idx}", s.Position + s.Up * 6.95f, new Vector3(s.RoadWidth * 0.62f, 0.16f, 0.55f), rot, _tunnelSodiumMat);

                    if (idx % 3 == 0)
                    {
                        for (float sx = -1f; sx <= 1f; sx += 2f)
                        {
                            Vector3 ePos = s.Position + s.Right * (sx * (s.RoadWidth * 0.485f)) + s.Up * 2.2f;
                            CreateBox(propsParent, $"TunExit_{idx}_{sx}", ePos, new Vector3(0.18f, 1.3f, 0.9f), rot, _tunnelExitMat);
                        }
                    }
                }
                else
                {
                    // 高速コーナー外側: 視認性バツグンの発光イエローシェブロン矢印板
                    if (Mathf.Abs(s.SignedCurvature) > 0.22f)
                    {
                        float outSign = s.SignedCurvature > 0f ? -1f : 1f;
                        Vector3 chPos = s.Position + s.Right * (outSign * (s.RoadWidth * 0.5f + 0.15f)) + s.Up * 1.95f;
                        CreateBox(propsParent, $"Chevron_{idx}", chPos, new Vector3(0.18f, 0.95f, 1.65f), rot, _chevronMat);
                    }

                    // 首都高名物の半透明シアン防音壁パネル（C1都市区間を交互に配置）
                    if (isC1 && !s.IsBridge && (idx / 6) % 2 == 0)
                    {
                        for (float sx = -1f; sx <= 1f; sx += 2f)
                        {
                            Vector3 spPos = s.Position + s.Right * (sx * (s.RoadWidth * 0.5f + 0.25f)) + s.Up * 2.45f;
                            CreateBox(propsParent, $"SoundWall_{idx}_{sx}", spPos, new Vector3(0.14f, 2.55f, 17.5f), rot, _soundPanelMat);
                        }
                    }

                    if (lampPrefab != null && idx % 2 == 0)
                    {
                        float side = ((idx / 2) % 2 == 0) ? 1f : -1f;
                        Vector3 lPos = s.Position + s.Right * (side * (s.RoadWidth * 0.5f + 0.5f));
                        Instantiate(lampPrefab, lPos, rot, propsParent);
                    }

                    if (pillarPrefab != null && !s.IsBridge && idx % 4 == 0 && s.Position.y > 4f)
                    {
                        Vector3 pPos = new Vector3(s.Position.x, s.Position.y - 15.2f, s.Position.z);
                        Instantiate(pillarPrefab, pPos, rot, propsParent);
                    }
                }

                // 肩部オレンジ発光キャッツアイ
                if (idx % 2 == 0)
                {
                    for (float sx = -1f; sx <= 1f; sx += 2f)
                    {
                        Vector3 stPos = s.Position + s.Right * (sx * (s.RoadWidth * 0.48f)) + s.Up * 0.9f;
                        CreateBox(propsParent, $"CatEye_{idx}_{sx}", stPos, new Vector3(0.18f, 0.28f, 0.45f), rot, _catEyeMat);
                    }
                }

                // トンネル坑口（入口は運転手側へ向けて配置）
                if (portalPrefab != null && s.IsTunnel != prevTunnel)
                {
                    Quaternion pRot = s.IsTunnel ? Quaternion.LookRotation(-s.Forward, Vector3.up) : rot;
                    Instantiate(portalPrefab, s.Position, pRot, propsParent);
                }

                prevTunnel = s.IsTunnel;
            }

            // 漢字入り首都高案内標識（運転手から正面に見える向きへ反転配置！）
            if (gantryPrefab != null)
            {
                for (float d = 155f; d < len; d += 340f)
                {
                    SplineSample s = ActiveSpline.SampleAtDistance(d);
                    if (s.IsTunnel) continue;

                    Quaternion facingDriver = Quaternion.LookRotation(-s.Forward, Vector3.up);
                    GameObject g = Instantiate(gantryPrefab, s.Position, facingDriver, propsParent);
                    g.transform.localScale = new Vector3(s.RoadWidth / 14.5f, 1f, 1f);
                }
            }

            // 大井ETC本線料金所（漢字「ETC 本線料金所 専用レーン」が正面に見える向き！）
            if (tollPrefab != null)
            {
                float tollDist = courseId == CourseId.WanganBayshore ? 290f : 230f;
                SplineSample ts = ActiveSpline.SampleAtDistance(tollDist);
                Instantiate(tollPrefab, ts.Position, Quaternion.LookRotation(-ts.Forward, Vector3.up), propsParent);
            }
        }

        private void PlaceFlyoversAndStartArch()
        {
            Transform archRoot = new GameObject("FlyoversAndStartArch").transform;
            archRoot.SetParent(_worldRoot.transform, false);

            // スタート／フィニッシュ ネオン計測ゲート
            SplineSample start = ActiveSpline.SampleAtDistance(6f);
            Quaternion sRot = Quaternion.LookRotation(start.Forward, Vector3.up);
            float span = start.RoadWidth + 2.4f;

            for (float sx = -1f; sx <= 1f; sx += 2f)
            {
                Vector3 pillarPos = start.Position + start.Right * (sx * span * 0.5f) + start.Up * 4.5f;
                CreateBox(archRoot, $"StartPillar_{sx}", pillarPos, new Vector3(1.1f, 9.0f, 1.4f), sRot, _barrierMat);
            }

            CreateBox(archRoot, "StartBeam", start.Position + start.Up * 8.6f, new Vector3(span + 1.2f, 1.25f, 1.4f), sRot, _barrierMat);
            CreateBox(archRoot, "StartNeonCyan", start.Position + start.Up * 8.1f, new Vector3(span - 0.6f, 0.28f, 1.6f), sRot, _neonCyanMat);
            CreateBox(archRoot, "StartNeonAmber", start.Position + start.Up * 9.15f, new Vector3(span - 0.6f, 0.22f, 1.6f), sRot, _neonAmberMat);

            // 頭上を交差する多層JCT高架フライオーバー（3箇所）
            float[] ratios = { 0.22f, 0.52f, 0.79f };

            for (int i = 0; i < ratios.Length; i++)
            {
                SplineSample fs = ActiveSpline.SampleAtDistance(ActiveSpline.TotalLength * ratios[i]);
                if (fs.IsTunnel || fs.IsBridge) continue;

                Quaternion crossRot = Quaternion.LookRotation(fs.Right, Vector3.up);
                Vector3 deckPos = fs.Position + Vector3.up * 8.8f;
                CreateBox(archRoot, $"FlyoverDeck_{i}", deckPos, new Vector3(12f, 1.8f, 150f), crossRot, _barrierMat);
                CreateBox(archRoot, $"FlyoverGlow_{i}", deckPos + Vector3.down * 0.95f, new Vector3(6f, 0.16f, 148f), crossRot, _tunnelSodiumMat);

                for (float sx = -1f; sx <= 1f; sx += 2f)
                {
                    Vector3 supPos = fs.Position + fs.Right * (sx * 24f) + Vector3.up * 4.0f;
                    CreateBox(archRoot, $"FlyoverPillar_{i}_{sx}", supPos, new Vector3(2.8f, 18f, 2.8f), crossRot, _barrierMat);
                }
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
                    ? new Vector3(-290f, -12f, 760f)
                    : new Vector3(380f, -12f, 200f);
                GameObject rt = Instantiate(redTower, tPos, Quaternion.identity, city);
                rt.transform.localScale = Vector3.one * 1.55f;
            }

            // お台場吊橋を橋梁区間の中央にバッチリ整列させて下を通過できるように！
            if (bridge != null)
            {
                SplineSample bs = FindMidBridgeSample();
                Vector3 bPos = new Vector3(bs.Position.x, bs.Position.y - 18.2f, bs.Position.z);
                Quaternion bRot = Quaternion.LookRotation(bs.Forward, Vector3.up);
                GameObject br = Instantiate(bridge, bPos, bRot, city);
                br.transform.localScale = new Vector3(1.15f, 1.25f, 1.55f);
            }

            if (crane != null && courseId == CourseId.WanganBayshore)
            {
                for (float d = 320f; d < ActiveSpline.TotalLength; d += 320f)
                {
                    SplineSample cs = ActiveSpline.SampleAtDistance(d);
                    if (cs.IsTunnel || cs.IsBridge) continue;

                    Vector3 cranePos = cs.Position + cs.Right * 185f;
                    cranePos.y = -12f;
                    Instantiate(crane, cranePos, Quaternion.LookRotation(-cs.Right, Vector3.up), city);
                }
            }

            System.Random rng = new System.Random((int)courseId * 7919 + 42);
            float len = ActiveSpline.TotalLength;

            for (float d = 0f; d < len; d += 115f)
            {
                SplineSample s = ActiveSpline.SampleAtDistance(d);
                if (s.IsTunnel || s.IsBridge) continue;

                for (int side = -1; side <= 1; side += 2)
                {
                    if (courseId == CourseId.WanganBayshore && side < 0 && rng.NextDouble() < 0.45) continue;

                    GameObject prefab = towers[rng.Next(towers.Length)];
                    if (prefab == null) continue;

                    float offset = 68f + (float)rng.NextDouble() * 145f;
                    Vector3 pos = s.Position + s.Right * (side * offset);
                    pos.y = -12f;

                    float hScale = 0.72f + (float)rng.NextDouble() * 1.25f;
                    GameObject bld = Instantiate(prefab, pos, Quaternion.Euler(0f, rng.Next(0, 4) * 90f, 0f), city);
                    bld.transform.localScale = new Vector3(1.0f + (float)rng.NextDouble() * 0.45f, hScale, 1.0f + (float)rng.NextDouble() * 0.45f);
                }
            }
        }

        private void PlaceBayshorePlaza(CourseId courseId)
        {
            if (courseId != CourseId.WanganBayshore)
            {
                return;
            }

            // 辰巳・大黒PA風ライトアップ休憩広場＆展示マシン4台
            SplineSample ps = ActiveSpline.SampleAtDistance(460f);
            Quaternion rot = Quaternion.LookRotation(ps.Forward, Vector3.up);
            Vector3 center = ps.Position + ps.Right * (ps.RoadWidth * 0.5f + 16f);

            Transform paRoot = new GameObject("BayshorePAPlaza").transform;
            paRoot.SetParent(_worldRoot.transform, false);

            CreateBox(paRoot, "PAApron", center + Vector3.down * 0.4f, new Vector3(28f, 0.8f, 88f), rot, _urbanGroundMat);
            CreateBox(paRoot, "PACanopy", center + ps.Right * 5f + Vector3.up * 6.2f, new Vector3(14f, 0.6f, 52f), rot, _barrierMat);
            CreateBox(paRoot, "PALedCyan", center + ps.Right * 5f + Vector3.up * 5.8f, new Vector3(12f, 0.18f, 50f), rot, _neonCyanMat);
            CreateBox(paRoot, "PALedAmber", center + ps.Right * 12f + Vector3.up * 5.8f, new Vector3(0.4f, 0.25f, 50f), rot, _neonAmberMat);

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
            int first = -1;
            int last = -1;

            for (int i = 0; i < samples.Count; i++)
            {
                if (!samples[i].IsBridge) continue;
                if (first < 0) first = i;
                last = i;
            }

            if (first < 0)
            {
                return ActiveSpline.SampleAtDistance(ActiveSpline.TotalLength * 0.6f);
            }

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
                lt.intensity = 42f;
                lt.range = 40f;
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
                lt.transform.position = s.Position + s.Up * (s.IsTunnel ? 6.2f : 8.2f);
                lt.color = s.IsBridge
                    ? new Color(0.76f, 0.90f, 1.0f)
                    : (s.IsTunnel ? new Color(1.0f, 0.66f, 0.22f) : new Color(1.0f, 0.78f, 0.44f));
            }
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            SafeDestroy(go.GetComponent<Collider>());
            return go;
        }

        private static void AddTunnelQuad(List<Vector3> verts, List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int idx = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            verts.Add(d);
            AddQuad(tris, idx, idx + 1, idx + 2, idx + 3);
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

        private static void SafeDestroy(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
