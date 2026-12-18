using System.Collections.Generic;
using UnityEngine;

namespace StudioKarya.ARVR
{
    /// <summary>
    /// Membangun 5 model 3D multi-komponen yang dapat dibedah (Exploded View)
    /// beserta beacon penunjuk komponen 3D untuk setiap langkah instruksi.
    /// </summary>
    public static class ProceduralModelsFactory
    {
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();

        private static Material MakeMat(string key, Color color, float smoothness = 0.4f, float metallic = 0.05f, string textureResource = null, Color emission = default)
        {
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Shader shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Unlit/Color");
            Material mat = new Material(shader) { name = key, color = color };

            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (!string.IsNullOrEmpty(textureResource))
            {
                Texture2D tex = Resources.Load<Texture2D>("ModelTextures/" + textureResource);
                if (tex != null) mat.mainTexture = tex;
            }

            if (emission.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
            }

            MaterialCache[key] = mat;
            return mat;
        }

        private static GameObject AddPart(Transform parent, string partName, PrimitiveType type, Vector3 localPos, Vector3 localScale, Vector3 localEuler, Material mat, Vector3 explodeOffset, Vector3 explodeEuler = default)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = Quaternion.Euler(localEuler);

            Collider col = go.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);

            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null && mat != null) rend.sharedMaterial = mat;

            if (explodeOffset.sqrMagnitude > 0.000001f || explodeEuler.sqrMagnitude > 0.0001f)
            {
                ExplodablePart ep = go.AddComponent<ExplodablePart>();
                ep.Initialize(partName, explodeOffset, explodeEuler);
            }
            return go;
        }

        public static GameObject CreateModelForTarget(string targetId, Transform parent = null)
        {
            GameObject root = new GameObject("Model_" + targetId);
            if (parent != null) root.transform.SetParent(parent, false);

            switch (targetId)
            {
                case "Atlas_Geologi_Bumi":
                    BuildAtlasGeologi(root.transform);
                    break;
                case "Kamera_Analog_SLR":
                    BuildKameraSLR(root.transform);
                    break;
                case "Multimeter_Digital":
                    BuildMultimeter(root.transform);
                    break;
                case "Mikroskop_Monokuler":
                    BuildMikroskop(root.transform);
                    break;
                case "Speaker_Audio_Silinder":
                    BuildSpeaker(root.transform);
                    break;
                default:
                    BuildAtlasGeologi(root.transform);
                    break;
            }

            // Tambahkan BoxCollider utama agar Tap-to-Focus bekerja responsif
            BoxCollider bc = root.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.055f, 0f);
            bc.size = new Vector3(0.14f, 0.12f, 0.14f);

            // Tambahkan Callout Beacon 3D yang bergerak sesuai langkah instruksi
            CreateCalloutBeacon(root.transform);

            return root;
        }

        private static void CreateCalloutBeacon(Transform root)
        {
            GameObject beacon = new GameObject("CalloutBeacon");
            beacon.transform.SetParent(root, false);
            beacon.transform.localPosition = new Vector3(0f, 0.04f, 0f);

            Material matAmber = MakeMat("Mat_BeaconAmber", new Color(0.95f, 0.50f, 0.15f), 0.7f, 0.2f, null, new Color(0.9f, 0.42f, 0.08f) * 1.4f);
            Material matWhite = MakeMat("Mat_BeaconWhite", new Color(0.98f, 0.96f, 0.92f), 0.5f, 0.1f, null, new Color(0.7f, 0.65f, 0.55f));

            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "BeaconCore";
            core.transform.SetParent(beacon.transform, false);
            core.transform.localScale = Vector3.one * 0.011f;
            Object.DestroyImmediate(core.GetComponent<Collider>());
            core.GetComponent<Renderer>().sharedMaterial = matAmber;

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "BeaconHalo";
            ring.transform.SetParent(beacon.transform, false);
            ring.transform.localScale = new Vector3(0.024f, 0.0012f, 0.024f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.GetComponent<Renderer>().sharedMaterial = matWhite;
        }

        private static void BuildAtlasGeologi(Transform root)
        {
            Material matCover = MakeMat("Mat_AtlasCover", Color.white, 0.45f, 0.05f, "Tex_AtlasCover");
            Material matBoard = MakeMat("Mat_AtlasBack", new Color(0.13f, 0.20f, 0.25f), 0.35f, 0.1f);
            Material matPages = MakeMat("Mat_AtlasPages", new Color(0.95f, 0.93f, 0.87f), 0.15f, 0f);
            Material matSea = MakeMat("Mat_TopoSea", new Color(0.16f, 0.42f, 0.56f), 0.6f, 0.1f);
            Material matLand = MakeMat("Mat_TopoLand", new Color(0.76f, 0.44f, 0.20f), 0.35f, 0.05f);
            Material matPeak = MakeMat("Mat_TopoPeak", new Color(0.94f, 0.88f, 0.78f), 0.25f, 0f);
            Material matBrass = MakeMat("Mat_Brass", new Color(0.84f, 0.66f, 0.26f), 0.85f, 0.88f);

            // Alas sampul belakang & punggung jilid
            AddPart(root, "SampulBelakang", PrimitiveType.Cube, new Vector3(0f, 0.004f, 0f), new Vector3(0.145f, 0.005f, 0.185f), Vector3.zero, matBoard, new Vector3(0f, -0.025f, 0f));
            AddPart(root, "PunggungJilid", PrimitiveType.Cube, new Vector3(-0.071f, 0.015f, 0f), new Vector3(0.008f, 0.024f, 0.185f), Vector3.zero, matBoard, new Vector3(-0.045f, 0f, 0f));

            // Blok halaman kertas
            AddPart(root, "BlokHalaman", PrimitiveType.Cube, new Vector3(0.002f, 0.015f, 0f), new Vector3(0.136f, 0.016f, 0.176f), Vector3.zero, matPages, new Vector3(0f, 0.008f, 0f));

            // Peta Relief Topografi 3D di atas halaman
            GameObject reliefGroup = new GameObject("PetaReliefTopografi");
            reliefGroup.transform.SetParent(root, false);
            reliefGroup.transform.localPosition = new Vector3(0.004f, 0.026f, 0f);
            reliefGroup.AddComponent<ExplodablePart>().Initialize("PetaReliefTopografi", new Vector3(0f, 0.042f, 0f));

            AddPart(reliefGroup.transform, "LempengSamudra", PrimitiveType.Cube, Vector3.zero, new Vector3(0.115f, 0.004f, 0.145f), Vector3.zero, matSea, Vector3.zero);
            AddPart(reliefGroup.transform, "PunggungTektonik1", PrimitiveType.Cube, new Vector3(-0.018f, 0.009f, 0.022f), new Vector3(0.048f, 0.014f, 0.056f), new Vector3(0f, 18f, 0f), matLand, Vector3.zero);
            AddPart(reliefGroup.transform, "PuncakOrogenik", PrimitiveType.Cube, new Vector3(0.022f, 0.014f, -0.025f), new Vector3(0.032f, 0.022f, 0.036f), new Vector3(0f, -24f, 0f), matPeak, Vector3.zero);

            // Sampul depan berlapis & emblem kompas kuningan
            AddPart(root, "SampulDepan", PrimitiveType.Cube, new Vector3(0f, 0.036f, 0f), new Vector3(0.145f, 0.005f, 0.185f), Vector3.zero, matCover, new Vector3(0f, 0.095f, 0.015f), new Vector3(-18f, 0f, 0f));
            AddPart(root, "KompasKuningan", PrimitiveType.Cylinder, new Vector3(0.038f, 0.041f, -0.052f), new Vector3(0.028f, 0.0025f, 0.028f), Vector3.zero, matBrass, new Vector3(0.015f, 0.125f, -0.015f));
        }

        private static void BuildKameraSLR(Transform root)
        {
            Material matBody = MakeMat("Mat_CamBody", Color.white, 0.35f, 0.15f, "Tex_CameraBody");
            Material matSilver = MakeMat("Mat_CamSilver", new Color(0.82f, 0.84f, 0.87f), 0.85f, 0.90f);
            Material matBlack = MakeMat("Mat_CamBlack", new Color(0.11f, 0.12f, 0.14f), 0.45f, 0.20f);
            Material matGlass = MakeMat("Mat_LensGlass", new Color(0.18f, 0.45f, 0.62f), 0.96f, 0.35f, null, new Color(0.04f, 0.15f, 0.25f));
            Material matAmberRing = MakeMat("Mat_LensAmber", new Color(0.85f, 0.42f, 0.15f), 0.7f, 0.3f);

            // Bodi utama kamera
            AddPart(root, "BodiKamera", PrimitiveType.Cube, new Vector3(0f, 0.032f, 0f), new Vector3(0.125f, 0.058f, 0.046f), Vector3.zero, matBody, Vector3.zero);
            // Pelat atas perak & kubah pentaprisma
            AddPart(root, "PelatAtasPerak", PrimitiveType.Cube, new Vector3(0f, 0.064f, 0f), new Vector3(0.125f, 0.012f, 0.046f), Vector3.zero, matSilver, new Vector3(0f, 0.038f, 0f));
            AddPart(root, "Pentaprisma", PrimitiveType.Cube, new Vector3(0f, 0.078f, -0.002f), new Vector3(0.044f, 0.020f, 0.042f), Vector3.zero, matSilver, new Vector3(0f, 0.072f, 0f));
            // Dial kecepatan & tombol rana
            AddPart(root, "DialShutter", PrimitiveType.Cylinder, new Vector3(0.038f, 0.074f, 0.005f), new Vector3(0.022f, 0.006f, 0.022f), Vector3.zero, matBlack, new Vector3(0.01f, 0.075f, 0f));
            AddPart(root, "TuasFilm", PrimitiveType.Cylinder, new Vector3(-0.042f, 0.074f, 0.005f), new Vector3(0.020f, 0.005f, 0.020f), Vector3.zero, matSilver, new Vector3(-0.01f, 0.075f, 0f));

            // Rakitan Lensa 50mm terpisah dalam Bedah 3D
            AddPart(root, "MountLensa", PrimitiveType.Cylinder, new Vector3(0f, 0.032f, 0.028f), new Vector3(0.056f, 0.008f, 0.056f), new Vector3(90f, 0f, 0f), matSilver, new Vector3(0f, 0f, 0.028f));
            AddPart(root, "TabungLensa", PrimitiveType.Cylinder, new Vector3(0f, 0.032f, 0.050f), new Vector3(0.052f, 0.018f, 0.052f), new Vector3(90f, 0f, 0f), matBlack, new Vector3(0f, 0f, 0.068f));
            AddPart(root, "CincinDiafragma", PrimitiveType.Cylinder, new Vector3(0f, 0.032f, 0.052f), new Vector3(0.055f, 0.004f, 0.055f), new Vector3(90f, 0f, 0f), matAmberRing, new Vector3(0f, 0f, 0.095f));
            AddPart(root, "ElemenKacaOptik", PrimitiveType.Cylinder, new Vector3(0f, 0.032f, 0.066f), new Vector3(0.042f, 0.004f, 0.042f), new Vector3(90f, 0f, 0f), matGlass, new Vector3(0f, 0f, 0.128f));
        }

        private static void BuildMultimeter(Transform root)
        {
            Material matHolster = MakeMat("Mat_MultiYellow", new Color(0.92f, 0.65f, 0.12f), 0.35f, 0.05f);
            Material matChassis = MakeMat("Mat_MultiSlate", new Color(0.18f, 0.20f, 0.24f), 0.45f, 0.15f);
            Material matLCD = MakeMat("Mat_MultiLCD", Color.white, 0.85f, 0.05f, "Tex_MultimeterLCD");
            Material matDial = MakeMat("Mat_MultiDial", new Color(0.11f, 0.12f, 0.14f), 0.55f, 0.15f);
            Material matRed = MakeMat("Mat_ProbeRed", new Color(0.84f, 0.20f, 0.18f), 0.5f, 0.1f);
            Material matBlack = MakeMat("Mat_ProbeBlack", new Color(0.12f, 0.12f, 0.14f), 0.5f, 0.1f);
            Material matMetal = MakeMat("Mat_ProbeMetal", new Color(0.85f, 0.88f, 0.92f), 0.9f, 0.92f);

            // Holster pelindung kuning
            AddPart(root, "HolsterKaret", PrimitiveType.Cube, new Vector3(0f, 0.014f, 0f), new Vector3(0.092f, 0.026f, 0.155f), Vector3.zero, matHolster, new Vector3(0f, -0.032f, 0f));
            // Bodi utama
            AddPart(root, "BodiMultimeter", PrimitiveType.Cube, new Vector3(0f, 0.022f, 0f), new Vector3(0.080f, 0.024f, 0.142f), Vector3.zero, matChassis, Vector3.zero);
            // Layar LCD
            AddPart(root, "LayarLCD", PrimitiveType.Cube, new Vector3(0f, 0.035f, 0.042f), new Vector3(0.062f, 0.004f, 0.036f), Vector3.zero, matLCD, new Vector3(0f, 0.045f, 0.015f));
            // Dial putar 12 posisi
            AddPart(root, "DialSelektor", PrimitiveType.Cylinder, new Vector3(0f, 0.036f, -0.005f), new Vector3(0.044f, 0.006f, 0.044f), Vector3.zero, matDial, new Vector3(0f, 0.068f, 0f));
            AddPart(root, "TuasPenunjukDial", PrimitiveType.Cube, new Vector3(0f, 0.043f, -0.005f), new Vector3(0.008f, 0.007f, 0.038f), new Vector3(0f, 25f, 0f), matHolster, new Vector3(0f, 0.088f, 0f));

            // Soket dan Probe Merah + Hitam
            AddPart(root, "ProbeMerah", PrimitiveType.Cylinder, new Vector3(0.056f, 0.020f, -0.025f), new Vector3(0.011f, 0.045f, 0.011f), new Vector3(90f, 0f, 0f), matRed, new Vector3(0.048f, 0.02f, -0.02f));
            AddPart(root, "UjungJarumMerah", PrimitiveType.Cylinder, new Vector3(0.056f, 0.020f, 0.032f), new Vector3(0.003f, 0.016f, 0.003f), new Vector3(90f, 0f, 0f), matMetal, new Vector3(0.048f, 0.02f, 0.01f));
            AddPart(root, "ProbeHitam", PrimitiveType.Cylinder, new Vector3(-0.056f, 0.020f, -0.025f), new Vector3(0.011f, 0.045f, 0.011f), new Vector3(90f, 0f, 0f), matBlack, new Vector3(-0.048f, 0.02f, -0.02f));
            AddPart(root, "UjungJarumHitam", PrimitiveType.Cylinder, new Vector3(-0.056f, 0.020f, 0.032f), new Vector3(0.003f, 0.016f, 0.003f), new Vector3(90f, 0f, 0f), matMetal, new Vector3(-0.048f, 0.02f, 0.01f));
        }

        private static void BuildMikroskop(Transform root)
        {
            Material matBody = MakeMat("Mat_ScopeWhite", new Color(0.92f, 0.91f, 0.88f), 0.6f, 0.1f);
            Material matDark = MakeMat("Mat_ScopeDark", new Color(0.14f, 0.16f, 0.19f), 0.5f, 0.25f);
            Material matChrome = MakeMat("Mat_ScopeChrome", new Color(0.84f, 0.87f, 0.90f), 0.9f, 0.92f);
            Material matEmerald = MakeMat("Mat_ScopeRing", new Color(0.16f, 0.62f, 0.45f), 0.7f, 0.3f);
            Material matMirror = MakeMat("Mat_ScopeMirror", new Color(0.75f, 0.90f, 0.96f), 0.98f, 0.85f, null, new Color(0.1f, 0.2f, 0.24f));

            // Kaki tapal kuda & cermin bawah
            AddPart(root, "KakiDasar", PrimitiveType.Cube, new Vector3(0f, 0.008f, 0f), new Vector3(0.088f, 0.014f, 0.115f), Vector3.zero, matDark, new Vector3(0f, -0.025f, 0f));
            AddPart(root, "CerminCekung", PrimitiveType.Cylinder, new Vector3(0f, 0.024f, 0.020f), new Vector3(0.026f, 0.003f, 0.026f), new Vector3(25f, 0f, 0f), matMirror, new Vector3(0f, 0f, 0.038f));

            // Lengan C & roda fokus
            AddPart(root, "TiangLengan", PrimitiveType.Cube, new Vector3(0f, 0.068f, -0.034f), new Vector3(0.020f, 0.110f, 0.022f), new Vector3(-8f, 0f, 0f), matBody, Vector3.zero);
            AddPart(root, "RodaFokus", PrimitiveType.Cylinder, new Vector3(0f, 0.072f, -0.034f), new Vector3(0.026f, 0.034f, 0.026f), new Vector3(0f, 0f, 90f), matDark, new Vector3(0.035f, 0f, 0f));

            // Meja preparat
            AddPart(root, "MejaPreparat", PrimitiveType.Cube, new Vector3(0f, 0.050f, 0.012f), new Vector3(0.074f, 0.007f, 0.074f), Vector3.zero, matDark, new Vector3(0f, 0f, 0.042f));
            AddPart(root, "KacaPreparat", PrimitiveType.Cube, new Vector3(0f, 0.055f, 0.018f), new Vector3(0.040f, 0.002f, 0.018f), Vector3.zero, matMirror, new Vector3(0f, 0.015f, 0.055f));

            // Revolver 3 lensa objektif
            AddPart(root, "TurretRevolver", PrimitiveType.Cylinder, new Vector3(0f, 0.094f, 0.018f), new Vector3(0.036f, 0.007f, 0.036f), Vector3.zero, matChrome, new Vector3(0f, 0.025f, 0.030f));
            AddPart(root, "LensaObjektif40x", PrimitiveType.Cylinder, new Vector3(0f, 0.078f, 0.020f), new Vector3(0.010f, 0.014f, 0.010f), Vector3.zero, matEmerald, new Vector3(0f, 0.015f, 0.046f));
            AddPart(root, "LensaObjektif10x", PrimitiveType.Cylinder, new Vector3(0.014f, 0.080f, 0.012f), new Vector3(0.009f, 0.012f, 0.009f), new Vector3(0f, 0f, -15f), matChrome, new Vector3(0.024f, 0.015f, 0.034f));

            // Tabung okuler miring
            AddPart(root, "KepalaLengan", PrimitiveType.Cube, new Vector3(0f, 0.114f, -0.005f), new Vector3(0.024f, 0.018f, 0.062f), Vector3.zero, matBody, new Vector3(0f, 0.045f, 0f));
            AddPart(root, "TabungOkuler", PrimitiveType.Cylinder, new Vector3(0f, 0.142f, -0.008f), new Vector3(0.018f, 0.028f, 0.018f), new Vector3(-22f, 0f, 0f), matChrome, new Vector3(0f, 0.088f, -0.015f));
            AddPart(root, "CincinOkuler", PrimitiveType.Cylinder, new Vector3(0f, 0.165f, -0.018f), new Vector3(0.022f, 0.005f, 0.022f), new Vector3(-22f, 0f, 0f), matDark, new Vector3(0f, 0.105f, -0.022f));
        }

        private static void BuildSpeaker(Transform root)
        {
            Material matGrille = MakeMat("Mat_SpeakerGrille", Color.white, 0.35f, 0.15f, "Tex_SpeakerGrille");
            Material matRubber = MakeMat("Mat_SpeakerRubber", new Color(0.11f, 0.12f, 0.14f), 0.25f, 0.05f);
            Material matCopper = MakeMat("Mat_SpeakerCopper", new Color(0.84f, 0.45f, 0.22f), 0.85f, 0.90f);
            Material matCone = MakeMat("Mat_SpeakerCone", new Color(0.24f, 0.26f, 0.30f), 0.55f, 0.25f);
            Material matLed = MakeMat("Mat_SpeakerLED", new Color(0.92f, 0.46f, 0.16f), 0.7f, 0.2f, null, new Color(0.95f, 0.48f, 0.12f) * 1.3f);

            // Alas karet anti-resonansi
            AddPart(root, "AlasKaret", PrimitiveType.Cylinder, new Vector3(0f, 0.008f, 0f), new Vector3(0.078f, 0.008f, 0.078f), Vector3.zero, matRubber, new Vector3(0f, -0.032f, 0f));
            // Inti kumparan suara tembaga & magnet (terlihat jelas saat dibedah!)
            AddPart(root, "IntiMagnet", PrimitiveType.Cylinder, new Vector3(0f, 0.040f, 0f), new Vector3(0.044f, 0.020f, 0.044f), Vector3.zero, matCone, Vector3.zero);
            AddPart(root, "KumparanTembaga", PrimitiveType.Cylinder, new Vector3(0f, 0.074f, 0f), new Vector3(0.038f, 0.022f, 0.038f), Vector3.zero, matCopper, new Vector3(0f, 0.022f, 0f));
            // Kisi silinder pelindung luar (terangkat ke samping/atas saat Bedah 3D)
            AddPart(root, "KisiSilinderLuar", PrimitiveType.Cylinder, new Vector3(0f, 0.068f, 0f), new Vector3(0.074f, 0.054f, 0.074f), Vector3.zero, matGrille, new Vector3(0.088f, 0.015f, 0f));
            // Cincin LED & radiator bass atas
            AddPart(root, "CincinLED", PrimitiveType.Cylinder, new Vector3(0f, 0.125f, 0f), new Vector3(0.076f, 0.004f, 0.076f), Vector3.zero, matLed, new Vector3(0f, 0.075f, 0f));
            AddPart(root, "RadiatorBassAtas", PrimitiveType.Cylinder, new Vector3(0f, 0.132f, 0f), new Vector3(0.062f, 0.005f, 0.062f), Vector3.zero, matRubber, new Vector3(0f, 0.105f, 0f));
        }
    }
}
