using UnityEngine;
using KanoAyuWGMT.Core;

namespace KanoAyuWGMT.Vehicle
{
    public static class CarDressUpBuilder
    {
        public static void RebuildAttachments(
            Transform vehicleRoot,
            GameObject modelRoot,
            CarGarageCard card,
            Color bodyPaint,
            GameObject factoryWing)
        {
            if (vehicleRoot == null || modelRoot == null || card == null)
            {
                return;
            }

            // Always parent DressUpRoot to vehicleRoot (guaranteed Unity Y-up, +Z forward!)
            Transform existing = vehicleRoot.Find("DressUpRoot");
            if (existing != null)
            {
                SafeDestroy(existing.gameObject);
            }

            Transform oldNested = modelRoot.transform.Find("DressUpRoot");
            if (oldNested != null)
            {
                SafeDestroy(oldNested.gameObject);
            }

            WingCustomType wing = (WingCustomType)Mathf.Clamp(card.wingType, 0, 5);
            if (factoryWing != null)
            {
                factoryWing.SetActive(wing == WingCustomType.Stock);
            }

            Bounds b = MeasureBodyBounds(vehicleRoot, modelRoot);
            if (b.size.sqrMagnitude < 0.05f)
            {
                return;
            }

            GameObject dressRoot = new GameObject("DressUpRoot");
            dressRoot.transform.SetParent(vehicleRoot, false);
            dressRoot.transform.localPosition = Vector3.zero;
            dressRoot.transform.localRotation = Quaternion.identity;

            Material carbon = LoadTemplateCopy("Materials/Template_CarbonTrim", new Color(0.14f, 0.16f, 0.19f));
            Material paint = LoadTemplateCopy("Materials/Template_CarPaint_ClearCoat", bodyPaint);
            Material chrome = LoadTemplateCopy("Materials/Template_Chrome", new Color(0.88f, 0.90f, 0.94f));

            BuildAeroKit(dressRoot.transform, b, (AeroKitType)card.aeroKit, carbon, chrome);
            BuildCustomWing(dressRoot.transform, b, wing, carbon, paint, chrome);
            BuildHoodVents(dressRoot.transform, b, (HoodCustomType)card.hoodType, carbon);
            BuildUnderglow(dressRoot.transform, b, (UnderglowType)card.underglow);
        }

        private static void BuildAeroKit(
            Transform parent,
            Bounds b,
            AeroKitType aero,
            Material carbon,
            Material chrome)
        {
            if (aero == AeroKitType.Stock)
            {
                return;
            }

            float w = b.size.x;
            float l = b.size.z;
            float frontZ = b.max.z;
            float rearZ = b.min.z;
            float yLow = b.min.y + 0.06f;

            // Front splitter lip hugging nose
            float lipDepth = aero == AeroKitType.StreetSpecA ? 0.22f : (aero == AeroKitType.WanganSpecB ? 0.30f : 0.38f);
            float lipWidth = aero == AeroKitType.TimeAttackGtC ? w * 0.92f : w * 0.86f;
            AddPart(parent, "FrontLip", new Vector3(b.center.x, yLow, frontZ - lipDepth * 0.30f), new Vector3(lipWidth, 0.035f, lipDepth), carbon);

            // Side aero skirt blades
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = b.center.x + side * (w * 0.45f);
                AddPart(parent, $"SideSkirt_{side}", new Vector3(sx, yLow + 0.015f, b.center.z), new Vector3(0.09f, 0.04f, l * 0.44f), carbon);
            }

            // Rear diffuser fins tucked cleanly beneath kicked-up bumper
            int finCount = aero == AeroKitType.StreetSpecA ? 2 : (aero == AeroKitType.WanganSpecB ? 4 : 6);
            float diffY = b.min.y + 0.14f;
            for (int i = 0; i < finCount; i++)
            {
                float t = finCount == 1 ? 0f : (i / (float)(finCount - 1)) * 2f - 1f;
                float fx = b.center.x + t * (w * 0.28f);
                AddPart(parent, $"DiffFin_{i}", new Vector3(fx, diffY, rearZ + 0.11f), new Vector3(0.022f, 0.12f, 0.20f), carbon);
            }

            if (aero == AeroKitType.WanganSpecB || aero == AeroKitType.TimeAttackGtC)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    AddPart(parent, $"SplitterRod_{side}", new Vector3(b.center.x + side * w * 0.24f, yLow + 0.09f, frontZ + 0.02f), new Vector3(0.014f, 0.16f, 0.014f), chrome, Quaternion.Euler(-16f, 0f, 0f));
                    AddPart(parent, $"CanardLo_{side}", new Vector3(b.center.x + side * w * 0.43f, yLow + 0.16f, frontZ - 0.16f), new Vector3(0.13f, 0.020f, 0.20f), carbon, Quaternion.Euler(18f, side * -12f, side * 14f));
                }
            }

            if (aero == AeroKitType.TimeAttackGtC)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    AddPart(parent, $"CanardHi_{side}", new Vector3(b.center.x + side * w * 0.43f, yLow + 0.26f, frontZ - 0.20f), new Vector3(0.12f, 0.020f, 0.16f), carbon, Quaternion.Euler(22f, side * -12f, side * 16f));
                    AddPart(parent, $"RearEndplate_{side}", new Vector3(b.center.x + side * w * 0.36f, diffY + 0.01f, rearZ + 0.11f), new Vector3(0.022f, 0.14f, 0.24f), carbon);
                }

                AddPart(parent, "GtDiffuserBoard", new Vector3(b.center.x, diffY - 0.05f, rearZ + 0.14f), new Vector3(w * 0.66f, 0.028f, 0.30f), carbon);
            }
        }

        private static void BuildCustomWing(
            Transform parent,
            Bounds b,
            WingCustomType wing,
            Material carbon,
            Material paint,
            Material chrome)
        {
            if (wing == WingCustomType.Stock || wing == WingCustomType.Wingless)
            {
                return;
            }

            float w = b.size.x;
            float rearZ = b.min.z;
            float deckY = Mathf.Lerp(b.min.y, b.max.y, 0.62f);
            float wy = rearZ + 0.24f;

            if (wing == WingCustomType.CarbonDucktail)
            {
                AddPart(parent, "DucktailBlade", new Vector3(b.center.x, deckY + 0.05f, rearZ + 0.14f), new Vector3(w * 0.82f, 0.09f, 0.16f), carbon, Quaternion.Euler(-34f, 0f, 0f));
                return;
            }

            if (wing == WingCustomType.LowGtWing)
            {
                float h = 0.22f;
                AddPart(parent, "LowGtBlade", new Vector3(b.center.x, deckY + h, wy), new Vector3(w * 0.92f, 0.034f, 0.25f), carbon, Quaternion.Euler(-8f, 0f, 0f));

                for (int side = -1; side <= 1; side += 2)
                {
                    AddPart(parent, $"LowGtStay_{side}", new Vector3(b.center.x + side * w * 0.26f, deckY + h * 0.5f, wy + 0.02f), new Vector3(0.030f, h, 0.15f), carbon);
                    AddPart(parent, $"LowGtEnd_{side}", new Vector3(b.center.x + side * w * 0.46f, deckY + h, wy), new Vector3(0.020f, 0.13f, 0.28f), carbon);
                }

                return;
            }

            if (wing == WingCustomType.SwanNeckGt)
            {
                float h = 0.34f;
                AddPart(parent, "SwanBlade", new Vector3(b.center.x, deckY + h, wy - 0.03f), new Vector3(w * 1.02f, 0.038f, 0.29f), carbon, Quaternion.Euler(-11f, 0f, 0f));

                for (int side = -1; side <= 1; side += 2)
                {
                    AddPart(parent, $"SwanPylon_{side}", new Vector3(b.center.x + side * w * 0.25f, deckY + h * 0.54f, wy + 0.04f), new Vector3(0.032f, h * 1.08f, 0.15f), chrome, Quaternion.Euler(14f, 0f, 0f));
                    AddPart(parent, $"SwanEnd_{side}", new Vector3(b.center.x + side * w * 0.51f, deckY + h, wy - 0.03f), new Vector3(0.022f, 0.18f, 0.34f), carbon);
                }

                return;
            }

            float hTwin = 0.28f;
            AddPart(parent, "TwinBladeLo", new Vector3(b.center.x, deckY + hTwin * 0.62f, wy + 0.02f), new Vector3(w * 0.88f, 0.034f, 0.21f), paint, Quaternion.Euler(-6f, 0f, 0f));
            AddPart(parent, "TwinBladeHi", new Vector3(b.center.x, deckY + hTwin, wy - 0.03f), new Vector3(w * 0.94f, 0.036f, 0.24f), carbon, Quaternion.Euler(-10f, 0f, 0f));

            for (int side = -1; side <= 1; side += 2)
            {
                AddPart(parent, $"TwinStay_{side}", new Vector3(b.center.x + side * w * 0.34f, deckY + hTwin * 0.5f, wy + 0.01f), new Vector3(0.040f, hTwin, 0.22f), paint);
                AddPart(parent, $"TwinEnd_{side}", new Vector3(b.center.x + side * w * 0.47f, deckY + hTwin * 0.85f, wy), new Vector3(0.020f, 0.20f, 0.28f), carbon);
            }
        }

        private static void BuildHoodVents(
            Transform parent,
            Bounds b,
            HoodCustomType hood,
            Material carbon)
        {
            if (hood != HoodCustomType.VentedCarbon)
            {
                return;
            }

            float vy = Mathf.Lerp(b.min.y, b.max.y, 0.56f);
            float vz = b.max.z - b.size.z * 0.22f;

            for (int side = -1; side <= 1; side += 2)
            {
                AddPart(parent, $"HoodVent_{side}", new Vector3(b.center.x + side * b.size.x * 0.16f, vy, vz), new Vector3(0.20f, 0.032f, 0.32f), carbon, Quaternion.Euler(8f, 0f, 0f));
            }
        }

        private static void BuildUnderglow(
            Transform parent,
            Bounds b,
            UnderglowType glow)
        {
            if (glow == UnderglowType.Off)
            {
                return;
            }

            Color col = WmmtProgressionSystem.GetUnderglowColor(glow);
            Material neonMat = LoadTemplateCopy("Materials/Template_URP_Lit_Emissive", col);
            if (neonMat != null)
            {
                neonMat.EnableKeyword("_EMISSION");
                neonMat.SetColor("_EmissionColor", col * 5.2f);
            }

            float yTube = b.min.y + 0.04f;
            float w = b.size.x;
            float l = b.size.z;

            for (int side = -1; side <= 1; side += 2)
            {
                AddPart(parent, $"NeonSide_{side}", new Vector3(b.center.x + side * (w * 0.40f), yTube, b.center.z), new Vector3(0.04f, 0.022f, l * 0.52f), neonMat);
            }

            AddPart(parent, "NeonRear", new Vector3(b.center.x, yTube + 0.04f, b.min.z + 0.34f), new Vector3(w * 0.54f, 0.022f, 0.04f), neonMat);

            GameObject ltObj = new GameObject("UnderglowLight");
            ltObj.transform.SetParent(parent, false);
            ltObj.transform.localPosition = new Vector3(b.center.x, yTube + 0.18f, b.center.z);

            Light lt = ltObj.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = col;
            lt.intensity = 15.0f;
            lt.range = 6.5f;
        }

        private static Bounds MeasureBodyBounds(Transform vehicleRoot, GameObject modelRoot)
        {
            Transform body = FindNamedChild(modelRoot.transform, "Body");
            if (body != null)
            {
                MeshFilter mf = body.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    return TransformBoundsToSpace(mf.sharedMesh.bounds, body, vehicleRoot);
                }
            }

            Bounds combined = new Bounds(Vector3.zero, Vector3.zero);
            bool init = false;

            foreach (MeshFilter mf in modelRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.name.Contains("FactoryWing"))
                {
                    continue;
                }

                Bounds lb = TransformBoundsToSpace(mf.sharedMesh.bounds, mf.transform, vehicleRoot);
                if (!init)
                {
                    combined = lb;
                    init = true;
                }
                else
                {
                    combined.Encapsulate(lb);
                }
            }

            return combined;
        }

        private static Bounds TransformBoundsToSpace(Bounds localBounds, Transform from, Transform to)
        {
            Vector3 c = localBounds.center;
            Vector3 e = localBounds.extents;
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);

            for (int ix = -1; ix <= 1; ix += 2)
            {
                for (int iy = -1; iy <= 1; iy += 2)
                {
                    for (int iz = -1; iz <= 1; iz += 2)
                    {
                        Vector3 corner = new Vector3(c.x + e.x * ix, c.y + e.y * iy, c.z + e.z * iz);
                        Vector3 worldP = from.TransformPoint(corner);
                        Vector3 targetP = to.InverseTransformPoint(worldP);
                        min = Vector3.Min(min, targetP);
                        max = Vector3.Max(max, targetP);
                    }
                }
            }

            return new Bounds((min + max) * 0.5f, max - min);
        }

        private static Transform FindNamedChild(Transform root, string targetName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == targetName)
                {
                    return t;
                }
            }

            return null;
        }

        private static void AddPart(
            Transform parent,
            string name,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            Quaternion? rot = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = localScale;
            SafeDestroy(go.GetComponent<Collider>());

            if (mat != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
        }

        private static Material LoadTemplateCopy(string resPath, Color col)
        {
            Material tpl = Resources.Load<Material>(resPath);
            if (tpl == null)
            {
                return null;
            }

            Material copy = new Material(tpl);
            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", col);
            if (copy.HasProperty("_Color")) copy.SetColor("_Color", col);
            return copy;
        }

        private static void SafeDestroy(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(obj);
            }
            else
            {
                Object.DestroyImmediate(obj);
            }
        }
    }
}
