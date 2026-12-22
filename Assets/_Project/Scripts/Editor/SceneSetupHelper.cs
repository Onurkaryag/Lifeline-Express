using System.IO;
using UnityEditor;
using UnityEngine;
using IronCaravan.Runtime;

namespace IronCaravan.Editor
{
    /* =========================================================================
       IRON CARAVAN - 5 ŞEHİRLİ 3D BOZKIR DÜNYASI & KENNEY MODEL KURUCU
       -------------------------------------------------------------------------
       Unity üst menüden:
         Tools -> Iron Caravan -> Setup Sprint 6 Scene (Branching 5-City World & 3D Models)
       tıklanınca Lokomotif, 3 Vagon Prefab'ı, Haydut Arabası, 2 Kanyon Köprüsü,
       5 Şehir ve Bozkır doğası gerçek Kenney Low-Poly .fbx modelleriyle kurulur.
       ========================================================================= */
    public static class SceneSetupHelper
    {
        private const string MatFolder    = "Assets/_Project/Art/Materials";
        private const string PrefabFolder = "Assets/_Project/Prefabs";
        private const string DataFolder   = "Assets/_Project/Data";
        private const string ModelsRoot   = "Assets/_Project/Art/Models";

        [MenuItem("Tools/Iron Caravan/Setup Sprint 6 Scene (Branching 5-City World & 3D Models)")]
        public static void SetupSprint6Scene()
        {
            if (!Directory.Exists(MatFolder)) Directory.CreateDirectory(MatFolder);
            if (!Directory.Exists(MatFolder + "/Nature")) Directory.CreateDirectory(MatFolder + "/Nature");
            if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);
            if (!Directory.Exists(DataFolder)) Directory.CreateDirectory(DataFolder);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // 1. Kenney Paketleri için URP/Lit Materyalleri (Sıfır Pembe Shader!)
            Material matTrain  = CreateOrGetTexturedMaterial(MatFolder + "/Mat_Kenney_Train.mat",  urpLit, ModelsRoot + "/Train/Textures/colormap.png");
            Material matTown   = CreateOrGetTexturedMaterial(MatFolder + "/Mat_Kenney_Town.mat",   urpLit, ModelsRoot + "/Town/Textures/colormap.png");
            Material matCastle = CreateOrGetTexturedMaterial(MatFolder + "/Mat_Kenney_Castle.mat", urpLit, ModelsRoot + "/Castle/Textures/colormap.png");

            // Zemin, ray, peron, kanyon, tuz havuzu ve tabela materyalleri
            Material matSteel    = CreateOrGetMaterial(MatFolder + "/Mat_Rail_Steel.mat",    urpLit, new Color(0.72f, 0.75f, 0.78f));
            Material matWood     = CreateOrGetMaterial(MatFolder + "/Mat_Wood_Tie.mat",      urpLit, new Color(0.36f, 0.22f, 0.13f));
            Material matGround   = CreateOrGetMaterial(MatFolder + "/Mat_Ground.mat",        urpLit, new Color(0.56f, 0.50f, 0.39f));
            Material matHill     = CreateOrGetMaterial(MatFolder + "/Mat_Steppe_Hill.mat",   urpLit, new Color(0.45f, 0.38f, 0.28f));
            Material matStone    = CreateOrGetMaterial(MatFolder + "/Mat_Station_Stone.mat", urpLit, new Color(0.64f, 0.60f, 0.54f));
            Material matRoof     = CreateOrGetMaterial(MatFolder + "/Mat_Station_Roof.mat",  urpLit, new Color(0.58f, 0.20f, 0.14f));
            Material matSalt     = CreateOrGetMaterial(MatFolder + "/Mat_Salt_White.mat",    urpLit, new Color(0.93f, 0.96f, 0.98f));
            Material matSaltPool = CreateOrGetMaterial(MatFolder + "/Mat_Salt_Pool.mat",     urpLit, new Color(0.56f, 0.85f, 0.90f));
            Material matSilk     = CreateOrGetMaterial(MatFolder + "/Mat_Silk_Gold.mat",     urpLit, new Color(0.88f, 0.66f, 0.20f));
            Material matCoal     = CreateOrGetMaterial(MatFolder + "/Mat_Coal_Dark.mat",     urpLit, new Color(0.16f, 0.16f, 0.18f));
            Material matBridge   = CreateOrGetMaterial(MatFolder + "/Mat_Bridge_Iron.mat",   urpLit, new Color(0.44f, 0.24f, 0.15f));
            Material matCanyon   = CreateOrGetMaterial(MatFolder + "/Mat_Canyon_Dark.mat",   urpLit, new Color(0.12f, 0.09f, 0.08f));
            Material matCityRoof = CreateOrGetMaterial(MatFolder + "/Mat_City_Roof.mat",     urpLit, new Color(0.22f, 0.42f, 0.52f));
            Material matBandit   = CreateOrGetMaterial(MatFolder + "/Mat_Bandit_Red.mat",    urpLit, new Color(0.84f, 0.14f, 0.12f));
            Material matArmored  = CreateOrGetMaterial(MatFolder + "/Mat_Armored_Iron.mat",  urpLit, new Color(0.22f, 0.24f, 0.29f));
            if (matArmored.HasProperty("_Metallic")) matArmored.SetFloat("_Metallic", 0.55f);
            if (matArmored.HasProperty("_Smoothness")) matArmored.SetFloat("_Smoothness", 0.45f);
            Material matSignBg   = CreateOrGetMaterial(MatFolder + "/Mat_Sign_DarkWood.mat", urpLit, new Color(0.12f, 0.10f, 0.09f));
            AssetDatabase.SaveAssets();

            // 2. 3 Vagon Prefab'ını Gerçek Kenney Tren Modelleriyle Yenile!
            GameObject savedCargo     = BuildAndSaveWagonPrefab("Wagon_Cargo",     ModelsRoot + "/Train/train-carriage-container-green.fbx", matTrain,   isArmored: false, matCastle, matArmored, matSteel, matSilk);
            GameObject savedPassenger = BuildAndSaveWagonPrefab("Wagon_Passenger", ModelsRoot + "/Train/train-locomotive-passenger-a.fbx",   matTrain,   isArmored: false, matCastle, matArmored, matSteel, matSilk);
            GameObject savedArmored   = BuildAndSaveWagonPrefab("Wagon_Armored",   ModelsRoot + "/Train/train-carriage-box.fbx",             matArmored, isArmored: true,  matCastle, matArmored, matSteel, matSilk);

            UpdateWagonDefinitionPrefab(DataFolder + "/SO_Wagon_Cargo.asset",     savedCargo);
            UpdateWagonDefinitionPrefab(DataFolder + "/SO_Wagon_Passenger.asset", savedPassenger);
            UpdateWagonDefinitionPrefab(DataFolder + "/SO_Wagon_Armored.asset",   savedArmored);

            // 3. Sahnedeki Lokomotifi ("Black Devotion") Gerçek Kenney Buharlı Lokomotif Yap!
            LocomotiveController loco = Object.FindAnyObjectByType<LocomotiveController>();
            if (loco != null)
            {
                loco.transform.rotation = Quaternion.identity;
                for (int i = loco.transform.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(loco.transform.GetChild(i).gameObject);

                SpawnModelFitLength(loco.transform, "LocomotiveVisual", ModelsRoot + "/Train/train-locomotive-a.fbx",
                    targetLength: 3.9f, localBaseY: -0.40f, yawOffset: 0f, overrideMat: matTrain, stripColliders: true);

                SerializedObject locoSO = new SerializedObject(loco);
                locoSO.FindProperty("cargoWagonPrefab").objectReferenceValue = savedCargo;
                locoSO.FindProperty("passengerWagonPrefab").objectReferenceValue = savedPassenger;
                locoSO.FindProperty("armoredWagonPrefab").objectReferenceValue = savedArmored;
                locoSO.FindProperty("baseSpeed").floatValue = 28f;
                locoSO.FindProperty("currentDistance").floatValue = 0f;
                locoSO.FindProperty("cameraOffset").vector3Value = new Vector3(15f, 22f, -15f);
                locoSO.ApplyModifiedProperties();

                loco.transform.position = SteppeTrackNetwork.CityPositions[0] + new Vector3(0f, 0.5f, 0f);
                Camera cam = Camera.main;
                if (cam != null)
                {
                    cam.transform.position = loco.transform.position + new Vector3(15f, 22f, -15f);
                    cam.transform.rotation = Quaternion.Euler(46f, -40f, 0f);
                }
            }

            // 4. Haydut At Arabası Prefab'ı (Önde Koşan Bozkır Atı + Arkada Kenney Savaş Arabası + Kızıl Sancak!)
            Material matHorse = CreateOrGetMaterial(MatFolder + "/Mat_Bandit_Horse.mat", urpLit, new Color(0.46f, 0.28f, 0.14f));
            AssetDatabase.SaveAssets();
            GameObject savedBuggy = BuildAndSaveBanditPrefab(matTown, matCastle, matWood, matHorse, matCoal);

            // 5. Eski dünya parçalarını temizle ve yeni 5 Şehirli Bozkır Dünyasını kur!
            string[] oldObjects = { "RailTrack", "CanyonAndCity", "Degirmenkoy_Windmill", "SteppeWorld_500m", "SteppeWorld_Branching", "Station_Bozkir" };
            for (int i = 0; i < oldObjects.Length; i++)
            {
                GameObject oldObj = GameObject.Find(oldObjects[i]);
                if (oldObj != null) Object.DestroyImmediate(oldObj);
            }

            GameObject worldRoot = new GameObject("SteppeWorld_Branching");

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "SteppeTerrainPlane";
            ground.transform.parent = worldRoot.transform;
            ground.transform.position = new Vector3(18f, -0.1f, 18f);
            ground.transform.localScale = new Vector3(116f, 1f, 110f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = matGround;

            // Bozkır Doğası (Gerçek Kenney Kaya, Çam, Meşe, Kaktüs, Çalı)
            BuildSteppeEnvironment(worldRoot.transform, urpLit);

            // 6 Dallanan & Kavisli Ray Hattı + 2 Gerçek Kanyon Köprüsü
            GameObject tracksParent = new GameObject("BranchingRailNetwork");
            tracksParent.transform.parent = worldRoot.transform;
            GameObject canyonBridgeRoot = new GameObject("CanyonBridge");
            canyonBridgeRoot.transform.parent = worldRoot.transform;
            GameObject northBridgeRoot = new GameObject("CanyonBridge_North");
            northBridgeRoot.transform.parent = worldRoot.transform;

            for (int e = 0; e < SteppeTrackNetwork.TrackEdges.Length; e++)
            {
                int a = SteppeTrackNetwork.TrackEdges[e].A;
                int b = SteppeTrackNetwork.TrackEdges[e].B;
                bool isSouthCanyon = (a == 0 && b == 1) || (a == 1 && b == 0);
                bool isNorthCanyon = (a == 1 && b == 4) || (a == 4 && b == 1);
                bool isCanyonEdge  = isSouthCanyon || isNorthCanyon;
                Transform targetBridge = isNorthCanyon ? northBridgeRoot.transform : canyonBridgeRoot.transform;

                BuildCurvedRailEdge(tracksParent.transform, targetBridge, a, b, isCanyonEdge,
                    matSteel, matWood, matBridge, matCanyon, matHill, matSaltPool, matCastle, urpLit);
            }

            // 6. 5 Şehir: Gerçek Kenney 3D Modeller + Açık Peron + Dev 3D Tabela!
            BuildCity0Degirmenkoy(worldRoot.transform, matStone, matWood, matRoof, matSignBg, matTown, urpLit);
            BuildCity1Demirkaya(worldRoot.transform, matStone, matWood, matRoof, matSignBg, matTown, matTrain, urpLit);
            BuildCity2Tuzovasi(worldRoot.transform, matSalt, matWood, matCityRoof, matSaltPool, matSignBg, matTown, urpLit);
            BuildCity3Ipekhan(worldRoot.transform, matStone, matWood, matSilk, matSignBg, matCastle, matTown);
            BuildCity4Komurtepe(worldRoot.transform, matCoal, matWood, matBandit, matSignBg, matCastle, matTown, matTrain, urpLit);

            // 7. Yöneticileri Sahneye Bağla (StationManager, TrackEditorManager, BanditWaveManager)
            WireSceneManagers(loco, canyonBridgeRoot, northBridgeRoot, savedBuggy);

            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
            );

            Debug.Log("<color=green><b>[Iron Caravan]</b> 5 Şehirli Bozkır Dünyası + Gerçek Kenney 3D Modelleri Başarıyla Kuruldu!</color>");
        }

        // =====================================================================
        // VAGON & HAYDUT PREFAB KURUCULARI (KENNEY 3D MODELLERİ)
        // =====================================================================
        private static GameObject BuildAndSaveWagonPrefab(
            string prefabName, string fbxPath, Material bodyMat, bool isArmored,
            Material matCastle, Material matArmored, Material matSteel, Material matGold)
        {
            GameObject wagon = new GameObject(prefabName);
            wagon.AddComponent<WagonView>();

            SpawnModelFitLength(wagon.transform, "WagonModel", fbxPath,
                targetLength: 3.3f, localBaseY: -0.40f, yawOffset: 0f, overrideMat: bodyMat, stripColliders: true);

            // Zırhlı Vagon: Çelik zırh kalkanları + mazgallı kale burcu + döner "CannonTurret"!
            if (isArmored)
            {
                // Yan ağır çelik zırh plakaları & altın şerit (ilk bakışta zırhlı olduğu belli olsun!)
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    plate.name = "ArmorSidePlate";
                    plate.transform.SetParent(wagon.transform, false);
                    plate.transform.localPosition = new Vector3(side * 0.72f, 0.45f, 0f);
                    plate.transform.localScale = new Vector3(0.12f, 0.92f, 2.85f);
                    plate.GetComponent<MeshRenderer>().sharedMaterial = matArmored;
                    Object.DestroyImmediate(plate.GetComponent<Collider>());

                    GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    trim.name = "ArmorTrim";
                    trim.transform.SetParent(wagon.transform, false);
                    trim.transform.localPosition = new Vector3(side * 0.77f, 0.80f, 0f);
                    trim.transform.localScale = new Vector3(0.06f, 0.12f, 2.90f);
                    trim.GetComponent<MeshRenderer>().sharedMaterial = matGold;
                    Object.DestroyImmediate(trim.GetComponent<Collider>());
                }

                // Çatıda mazgallı zırhlı kale burcu (Kenney tower-square-top.fbx -> koyu çelik)
                SpawnModelFitHeight(wagon.transform, "ArmorBattlement", ModelsRoot + "/Castle/tower-square-top.fbx",
                    targetHeight: 0.72f, localBaseY: 1.05f, yawOffset: 0f, overrideMat: matArmored, stripColliders: true);

                // Döner Top Kulesi ("CannonTurret" -> LocomotiveController & BanditWaveController bunu döndürür!)
                GameObject turret = new GameObject("CannonTurret");
                turret.transform.SetParent(wagon.transform, false);
                turret.transform.localPosition = new Vector3(0f, 1.52f, 0f);

                SpawnModelFitHeight(turret.transform, "BallistaCannon", ModelsRoot + "/Castle/siege-ballista.fbx",
                    targetHeight: 0.95f, localBaseY: 0f, yawOffset: 90f, overrideMat: matCastle, stripColliders: true);

                // Parlak çelik ağır top namlusu (dönerken çok net görünür!)
                GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barrel.name = "HeavySteelBarrel";
                barrel.transform.SetParent(turret.transform, false);
                barrel.transform.localPosition = new Vector3(0.75f, 0.34f, 0f);
                barrel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                barrel.transform.localScale = new Vector3(0.22f, 0.85f, 0.22f);
                barrel.GetComponent<MeshRenderer>().sharedMaterial = matSteel;
                Object.DestroyImmediate(barrel.GetComponent<Collider>());
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(wagon, PrefabFolder + "/" + prefabName + ".prefab");
            Object.DestroyImmediate(wagon);
            return saved;
        }

        private static GameObject BuildAndSaveBanditPrefab(
            Material matTown, Material matCastle, Material matWood, Material matHorse, Material matDark)
        {
            GameObject root = new GameObject("SteppeBanditBuggy");

            // Fareyle kolay tıklama için hem atı hem arabayı kapsayan geniş BoxCollider (RaycastNonAlloc!)
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.85f, 0.35f);
            col.size = new Vector3(2.8f, 2.6f, 5.4f);

            // 1. ARKA: Kenney Ahşap Savaş Arabası (y = -0.50 -> tekerlekler tam yere basar)
            GameObject cart = SpawnModelFitLength(root.transform, "RaiderCart", ModelsRoot + "/Town/cart-high.fbx",
                targetLength: 2.7f, localBaseY: -0.50f, yawOffset: 0f, overrideMat: matTown, stripColliders: true);
            if (cart != null) cart.transform.localPosition = new Vector3(0f, cart.transform.localPosition.y, -0.85f);

            // Kızıl Haydut Sancağı (arabanın arkasında)
            GameObject banner = SpawnModelFitHeight(root.transform, "RaiderBanner", ModelsRoot + "/Town/banner-red.fbx",
                targetHeight: 2.0f, localBaseY: 0.65f, yawOffset: 0f, overrideMat: matTown, stripColliders: true);
            if (banner != null) banner.transform.localPosition = new Vector3(0f, banner.transform.localPosition.y, -1.75f);

            // Arabanın üstünde mini saldırı balistası
            GameObject weapon = SpawnModelFitHeight(root.transform, "RaiderBallista", ModelsRoot + "/Castle/siege-ballista.fbx",
                targetHeight: 0.90f, localBaseY: 0.82f, yawOffset: 0f, overrideMat: matCastle, stripColliders: true);
            if (weapon != null) weapon.transform.localPosition = new Vector3(0f, weapon.transform.localPosition.y, -0.45f);

            // 2. ORTA: 2 Ahşap Çeki Oku (Arabayı önündeki ata bağlar!)
            for (int side = -1; side <= 1; side += 2)
                CreateVisualBox(root.transform, "HitchShaft", new Vector3(side * 0.42f, 0.18f, 0.90f), Vector3.zero, new Vector3(0.08f, 0.08f, 1.55f), matWood);

            // 3. ÖN: Koşan Bozkır Atı (ayakları y = -0.50 zemine tam basar!)
            CreateVisualBox(root.transform, "HorseBody", new Vector3(0f, 0.42f, 1.90f), Vector3.zero, new Vector3(0.62f, 0.60f, 1.48f), matHorse);
            CreateVisualBox(root.transform, "HorseNeck", new Vector3(0f, 0.88f, 2.54f), new Vector3(28f, 0f, 0f), new Vector3(0.36f, 0.68f, 0.38f), matHorse);
            CreateVisualBox(root.transform, "HorseHead", new Vector3(0f, 1.12f, 2.88f), new Vector3(15f, 0f, 0f), new Vector3(0.32f, 0.30f, 0.62f), matHorse);
            CreateVisualBox(root.transform, "HorseMane", new Vector3(0f, 0.98f, 2.36f), new Vector3(28f, 0f, 0f), new Vector3(0.14f, 0.58f, 0.16f), matDark);
            CreateVisualBox(root.transform, "HorseTail", new Vector3(0f, 0.35f, 1.12f), new Vector3(-25f, 0f, 0f), new Vector3(0.14f, 0.62f, 0.14f), matDark);

            float[] legZs = { 1.36f, 2.40f };
            for (int side = -1; side <= 1; side += 2)
                for (int li = 0; li < 2; li++)
                    CreateVisualBox(root.transform, "HorseLeg", new Vector3(side * 0.22f, -0.14f, legZs[li]), Vector3.zero, new Vector3(0.15f, 0.72f, 0.16f), matDark);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "/SteppeBanditBuggy.prefab");
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void CreateVisualBox(Transform parent, string name, Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPos;
            box.transform.localRotation = Quaternion.Euler(localEuler);
            box.transform.localScale = localScale;
            box.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Object.DestroyImmediate(box.GetComponent<Collider>());
        }

        // =====================================================================
        // KAVİSLİ RAY AĞI & GERÇEK 3D KANYON KÖPRÜLERİ
        // =====================================================================
        private static void BuildCurvedRailEdge(
            Transform parent, Transform bridgeParent, int cityA, int cityB, bool isCanyonEdge,
            Material matSteel, Material matWood, Material matBridge, Material matCanyon,
            Material matHill, Material matWater, Material matCastle, Shader urpLit)
        {
            GameObject edgeRoot = new GameObject($"RailEdge_{cityA}_{cityB}");
            edgeRoot.transform.parent = parent;

            Vector3 p0 = SteppeTrackNetwork.CityPositions[cityA];
            Vector3 p1 = SteppeTrackNetwork.GetEdgeControlPoint(cityA, cityB);
            Vector3 p2 = SteppeTrackNetwork.CityPositions[cityB];

            if (isCanyonEdge)
            {
                Vector3 gorgeCenter = SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, 0.50f);
                Vector3 gorgeNear   = SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, 0.36f);
                Vector3 gorgeFar    = SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, 0.64f);
                Vector3 trackDir    = (gorgeFar - gorgeNear).normalized;
                Quaternion gorgeRot = Quaternion.LookRotation(trackDir);
                Vector3 perpRight   = Vector3.Cross(Vector3.up, trackDir);
                float gorgeLen      = Vector3.Distance(gorgeNear, gorgeFar);

                GameObject gorge = new GameObject("CanyonGorge");
                gorge.transform.parent = edgeRoot.transform;

                CreateBox(gorge.transform, "GorgeOuterRim", new Vector3(gorgeCenter.x, -0.05f, gorgeCenter.z), gorgeRot, new Vector3(48f, 0.06f, gorgeLen + 3.5f), matHill);
                CreateBox(gorge.transform, "GorgeAbyss",    new Vector3(gorgeCenter.x, -0.01f, gorgeCenter.z), gorgeRot, new Vector3(46f, 0.06f, gorgeLen - 1.2f), matCanyon);
                CreateBox(gorge.transform, "GorgeRiver",    new Vector3(gorgeCenter.x,  0.025f, gorgeCenter.z), gorgeRot, new Vector3(46f, 0.04f, 7.0f), matWater);

                // İki kıyıda gerçek Kenney Kanyon Falez Kayaları ve Şelale Kayası!
                Vector3[] banks = { gorgeNear, gorgeFar };
                for (int bIdx = 0; bIdx < banks.Length; bIdx++)
                {
                    Vector3 bank = banks[bIdx];
                    CreateBox(gorge.transform, $"BridgeAbutment_{bIdx}", new Vector3(bank.x, 0.12f, bank.z), gorgeRot, new Vector3(4.6f, 0.55f, 2.4f), matBridge);

                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int r = 1; r <= 3; r++)
                        {
                            Vector3 rockPos = bank + perpRight * (side * (4.8f + r * 6.0f));
                            string cliffPath = (r == 2) ? ModelsRoot + "/Nature/cliff_waterfall_rock.fbx" : ModelsRoot + "/Nature/cliff_large_rock.fbx";
                            SpawnWorldProp(gorge.transform, $"Cliff_{bIdx}_{side}_{r}", cliffPath, rockPos, 6.2f + r * 1.2f, side * 90f, null, urpLit);
                        }
                    }
                }
            }

            const int steps = 120;
            for (int i = 0; i < steps; i++)
            {
                float t0 = (float)i / steps;
                float t1 = (float)(i + 1) / steps;
                float tMid = (t0 + t1) * 0.5f;

                Vector3 a = SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, t0);
                Vector3 b = SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, t1);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = b - a;
                float segLen = dir.magnitude;
                if (segLen < 0.01f) continue;

                Quaternion rot = Quaternion.LookRotation(dir.normalized);
                Vector3 right = Vector3.Cross(Vector3.up, dir.normalized);

                bool inCanyonGap = isCanyonEdge && tMid >= 0.36f && tMid <= 0.64f;
                Transform targetParent = inCanyonGap ? bridgeParent : edgeRoot.transform;

                // Kanyon boşluğunda gerçek Kenney Taş/Kemer Köprü Modülleri!
                if (inCanyonGap)
                {
                    CreateBox(bridgeParent, "BridgeDeck", new Vector3(mid.x, 0.06f, mid.z), rot, new Vector3(3.4f, 0.24f, segLen + 0.35f), matBridge);

                    if (i % 3 == 0)
                    {
                        GameObject seg = SpawnModelFitLength(bridgeParent, $"KenneyBridge_{i}",
                            (i % 6 == 0) ? ModelsRoot + "/Castle/bridge-straight-pillar.fbx" : ModelsRoot + "/Castle/bridge-straight.fbx",
                            targetLength: segLen * 3.1f, localBaseY: -1.1f, yawOffset: 0f, overrideMat: matCastle, stripColliders: true);
                        if (seg != null)
                        {
                            seg.transform.position = new Vector3(mid.x, -0.18f, mid.z);
                            seg.transform.rotation = rot;
                        }
                    }
                }

                // Çelik Raylar & Ahşap Traversler
                float railY = inCanyonGap ? 0.22f : 0.06f;
                for (int side = -1; side <= 1; side += 2)
                {
                    CreateBox(targetParent, side < 0 ? "LeftRail" : "RightRail",
                        mid + right * (side * 0.5f) + new Vector3(0f, railY, 0f), rot,
                        new Vector3(0.1f, 0.1f, segLen + 0.18f), matSteel);
                }

                float tieY = inCanyonGap ? 0.17f : 0.01f;
                CreateBox(targetParent, "Sleeper", mid + new Vector3(0f, tieY, 0f), rot, new Vector3(1.75f, 0.07f, 0.38f), matWood);
            }

            // Her 2 istasyon ucuna 64m GAR MANEVRA RAYI (Siding) + Tampon ekle -> 16 vagona kadar uzun trenler HEP rayda kalır!
            Vector3 startTan = (SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, 1f / 32f) - p0).normalized;
            Vector3 endTan   = (SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, 31f / 32f) - p2).normalized;
            BuildStationTailTrack(edgeRoot.transform, p0, -startTan, 64f, matSteel, matWood, matBridge);
            BuildStationTailTrack(edgeRoot.transform, p2, -endTan,   64f, matSteel, matWood, matBridge);
        }

        private static void BuildStationTailTrack(
            Transform parent, Vector3 startPos, Vector3 dir, float length,
            Material matSteel, Material matWood, Material matBuffer)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            dir.Normalize();

            Quaternion rot = Quaternion.LookRotation(dir);
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            Vector3 center = startPos + dir * (length * 0.5f);

            // Sol ve sağ kesintisiz çelik ray
            for (int side = -1; side <= 1; side += 2)
            {
                CreateBox(parent, "TailRail",
                    center + right * (side * 0.5f) + new Vector3(0f, 0.06f, 0f),
                    rot, new Vector3(0.1f, 0.1f, length), matSteel);
            }

            // Ahşap traversler (2.4m aralıkla)
            for (float d = 1.5f; d < length; d += 2.4f)
            {
                Vector3 tp = startPos + dir * d;
                CreateBox(parent, "TailSleeper", new Vector3(tp.x, 0.01f, tp.z), rot, new Vector3(1.75f, 0.07f, 0.38f), matWood);
            }

            // Ray sonu demir tamponu (Buffer Stop)
            Vector3 endPt = startPos + dir * length;
            CreateBox(parent, "BufferStop", new Vector3(endPt.x, 0.45f, endPt.z), rot, new Vector3(2.1f, 0.75f, 0.45f), matBuffer);
        }

        // =====================================================================
        // 5 ŞEHİR: GERÇEK KENNEY MİMARİSİ + RAYDAN %100 ARINMIŞ PERON & TABELA
        // =====================================================================
        private static void BuildCityPlatformAndSign(
            Transform cityRoot, int cityId, string cityTitle, string citySubtitle, Color titleColor,
            Material matStone, Material matWood, Material matRoof, Material matSignBg)
        {
            Vector3 platCenter = SteppeTrackNetwork.CityPositions[cityId] + SteppeTrackNetwork.CityPlatformOffsets[cityId];

            GameObject platform = new GameObject("PassengerPlatform");
            platform.transform.parent = cityRoot;
            platform.transform.position = platCenter;

            CreateBox(platform.transform, "PlatformDeck", platCenter + new Vector3(0f, 0.25f, 0f), Quaternion.identity, new Vector3(2.8f, 0.5f, 6.2f), matStone);

            float[] pillarZs = { -2.3f, 0f, 2.3f };
            for (int i = 0; i < pillarZs.Length; i++)
                CreateBox(platform.transform, "CanopyPillar", platCenter + new Vector3(-1.05f, 1.75f, pillarZs[i]), Quaternion.identity, new Vector3(0.22f, 2.6f, 0.22f), matWood);

            CreateBox(platform.transform, "CanopyRoof", platCenter + new Vector3(-0.95f, 3.1f, 0f), Quaternion.identity, new Vector3(1.6f, 0.22f, 6.6f), matRoof);

            // Dev 3D Şehir Tabelası (Peronun hemen yanında — üst menüyle çakışmadan net okunur!)
            Vector3 signBase = platCenter + new Vector3(-4.2f, 0f, 2.6f);
            GameObject signRoot = new GameObject("CitySignboard");
            signRoot.transform.parent = cityRoot;
            signRoot.transform.position = signBase + new Vector3(0f, 6.8f, 0f);
            signRoot.transform.rotation = Quaternion.Euler(42f, -40f, 0f);

            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "SignPost";
            post.transform.parent = cityRoot;
            post.transform.position = signBase + new Vector3(0f, 3.2f, 0f);
            post.transform.localScale = new Vector3(0.32f, 3.2f, 0.32f);
            post.GetComponent<MeshRenderer>().sharedMaterial = matWood;

            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "SignBacking";
            board.transform.parent = signRoot.transform;
            board.transform.localPosition = new Vector3(0f, 0f, 0.25f);
            board.transform.localScale = new Vector3(11.5f, 3.2f, 0.25f);
            board.GetComponent<MeshRenderer>().sharedMaterial = matSignBg;

            GameObject textObj = new GameObject("SignText");
            textObj.transform.parent = signRoot.transform;
            textObj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            TextMesh tm = textObj.AddComponent<TextMesh>();
            tm.text = $"{cityTitle}\n{citySubtitle}";
            tm.fontSize = 64;
            tm.characterSize = 0.17f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = titleColor;
        }

        // ŞEHİR 0: DEĞİRMENKÖY (Köy Evleri, Yel Değirmeni, Buğday Tarlası, Çitler & Zengin Başlangıç Çevresi!)
        private static void BuildCity0Degirmenkoy(Transform parent, Material matStone, Material matWood, Material matRoof, Material matSignBg, Material matTown, Shader urpLit)
        {
            Vector3 c = SteppeTrackNetwork.CityPositions[0];
            GameObject root = new GameObject("City0_Degirmenkoy");
            root.transform.parent = parent;
            BuildCityPlatformAndSign(root.transform, 0, "DEĞİRMENKÖY", "[Gıda & Yel Değirmeni]", new Color(1f, 0.90f, 0.40f), matStone, matWood, matRoof, matSignBg);

            // 1. KUZEYBATI KÖY MERKEZİ (Tamamen rayların arkasında -> kamerayı asla kapatmaz!)
            BuildVillageHouse(root.transform, "BakeryHouse",  c + new Vector3(-11f, 0f, 15f), 140f, 3.6f, matTown);
            BuildVillageHouse(root.transform, "VillageHall",  c + new Vector3(-25f, 0f, 25f), 160f, 4.4f, matTown);
            BuildVillageHouse(root.transform, "MillerHouse",  c + new Vector3(-31f, 0f, 15f), 115f, 3.5f, matTown);

            SpawnWorldProp(root.transform, "KenneyWindmill", ModelsRoot + "/Town/windmill.fbx",    c + new Vector3(-19f, 0f, 20f), 11.5f, 135f, matTown, urpLit);
            SpawnWorldProp(root.transform, "WindmillBlade",  ModelsRoot + "/Town/blade.fbx",       c + new Vector3(-17.2f, 6.2f, 18.2f), 6.5f, 135f, matTown, urpLit, groundAtZero: false);
            SpawnWorldProp(root.transform, "GrainMill",      ModelsRoot + "/Town/watermill.fbx",   c + new Vector3(-14f, 0f, 28f), 6.2f, 120f, matTown, urpLit);
            SpawnWorldProp(root.transform, "MarketStall",    ModelsRoot + "/Town/stall-green.fbx", c + new Vector3(-12f, 0f, 10f), 3.4f, 135f, matTown, urpLit);
            SpawnWorldProp(root.transform, "FarmCart",       ModelsRoot + "/Town/cart.fbx",        c + new Vector3(-16f, 0f,  9f), 2.2f, 45f,  matTown, urpLit);
            SpawnWorldProp(root.transform, "TownLantern1",   ModelsRoot + "/Town/lantern.fbx",     c + new Vector3( -7f, 0f,  9f), 2.8f, 0f,   matTown, urpLit);
            SpawnWorldProp(root.transform, "TownLantern2",   ModelsRoot + "/Town/lantern.fbx",     c + new Vector3(-10f, 0f, 12f), 2.8f, 0f,   matTown, urpLit);

            // Altın Buğday Tarlası + Ahşap Çitler
            for (int gx = 0; gx < 3; gx++)
                for (int gz = 0; gz < 2; gz++)
                    SpawnWorldProp(root.transform, $"Wheat_{gx}_{gz}", ModelsRoot + "/Nature/crops_wheatStageB.fbx",
                        c + new Vector3(-23f - gx * 4.0f, 0f, 9f + gz * 4.0f), 2.6f, 0f, null, urpLit);

            for (int f = 0; f < 3; f++)
                SpawnWorldProp(root.transform, $"FarmFence_{f}", ModelsRoot + "/Nature/fence_simple.fbx",
                    c + new Vector3(-21f - f * 4.5f, 0f, 6.8f), 1.4f, 0f, null, urpLit);

            SpawnWorldProp(root.transform, "VillageOak1",  ModelsRoot + "/Nature/tree_oak.fbx",          c + new Vector3(-29f, 0f, 27f), 7.5f, 0f,  null, urpLit);
            SpawnWorldProp(root.transform, "VillageOak2",  ModelsRoot + "/Nature/tree_oak.fbx",          c + new Vector3(-18f, 0f, 34f), 6.5f, 40f, null, urpLit);
            SpawnWorldProp(root.transform, "VillagePine1", ModelsRoot + "/Nature/tree_pineDefaultA.fbx", c + new Vector3(-36f, 0f, 21f), 7.2f, 20f, null, urpLit);

            // 2. KUZEYDOĞU KORULUĞU (İlk açılış sahnesindeki sağ-üst boşluğu şıkça doldurur — 0 ray çakışması!)
            SpawnWorldProp(root.transform, "IntroOak1",    ModelsRoot + "/Nature/tree_oak.fbx",          c + new Vector3(14f, 0f, 19f), 6.8f, 15f,  null, urpLit);
            SpawnWorldProp(root.transform, "IntroPine1",   ModelsRoot + "/Nature/tree_pineDefaultA.fbx", c + new Vector3(21f, 0f, 24f), 7.6f, 50f,  null, urpLit);
            SpawnWorldProp(root.transform, "IntroOak2",    ModelsRoot + "/Nature/tree_oak.fbx",          c + new Vector3(26f, 0f, 15f), 5.8f, 90f,  null, urpLit);
            SpawnWorldProp(root.transform, "IntroRock1",   ModelsRoot + "/Nature/rock_largeA.fbx",       c + new Vector3(16f, 0f, 13f), 2.8f, 30f,  null, urpLit);
            SpawnWorldProp(root.transform, "IntroLogs",    ModelsRoot + "/Nature/log_stack.fbx",         c + new Vector3(11f, 0f, 14f), 1.9f, 25f,  null, urpLit);
            SpawnWorldProp(root.transform, "IntroStump",   ModelsRoot + "/Nature/stump_round.fbx",       c + new Vector3(19f, 0f, 11f), 1.1f, 0f,   null, urpLit);
            SpawnWorldProp(root.transform, "IntroBush1",   ModelsRoot + "/Nature/plant_bushLarge.fbx",   c + new Vector3(12f, 0f, 23f), 2.0f, 0f,   null, urpLit);
            SpawnWorldProp(root.transform, "IntroWheat1",  ModelsRoot + "/Nature/crops_wheatStageB.fbx", c + new Vector3(22f, 0f, 10f), 2.2f, 10f,  null, urpLit);

            // 3. ÖN PLAN ALÇAK BOZKIR DETAYLARI (Sadece 0.7-1.4m alçak ot/çiçek/taş -> kamerayı ve treni ASLA kapatmaz!)
            Vector3[] lowIntroSpots =
            {
                new Vector3( 10f, 0f, -11f), new Vector3( 16f, 0f, -15f), new Vector3( 22f, 0f,  -8f),
                new Vector3(-10f, 0f, -12f), new Vector3(-16f, 0f, -16f), new Vector3( -8f, 0f, -20f),
                new Vector3(  8f, 0f,  10f), new Vector3( 15f, 0f,   8f), new Vector3( 25f, 0f,  -4f),
                new Vector3(-18f, 0f,  -8f), new Vector3( 12f, 0f, -21f), new Vector3( 27f, 0f,  20f)
            };
            string[] lowFbx =
            {
                ModelsRoot + "/Nature/grass_large.fbx",
                ModelsRoot + "/Nature/flower_yellowA.fbx",
                ModelsRoot + "/Nature/rock_smallA.fbx",
                ModelsRoot + "/Nature/plant_bushLarge.fbx"
            };
            for (int i = 0; i < lowIntroSpots.Length; i++)
            {
                Vector3 wp = c + lowIntroSpots[i];
                if (IsTooCloseToAnyRailOrCity(wp, 6.5f, checkCities: false)) continue;
                int pick = i % lowFbx.Length;
                float h = pick == 3 ? 1.35f : (pick == 2 ? 0.95f : 0.85f);
                SpawnWorldProp(root.transform, $"IntroLow_{i}", lowFbx[pick], wp, h, i * 41f, null, urpLit);
            }
        }

        // ŞEHİR 1: DEMİRKAYA (Tamamen raysız Güneybatı (-X,-Z) & Kuzey (+Z) güvenli bölgelerine kurulu!)
        private static void BuildCity1Demirkaya(Transform parent, Material matStone, Material matWood, Material matRoof, Material matSignBg, Material matTown, Material matTrain, Shader urpLit)
        {
            Vector3 c = SteppeTrackNetwork.CityPositions[1];
            GameObject root = new GameObject("City1_Demirkaya");
            root.transform.parent = parent;
            BuildCityPlatformAndSign(root.transform, 1, "DEMİRKAYA", "[Demir & Maden Ocağı]", new Color(1f, 0.62f, 0.38f), matStone, matWood, matRoof, matSignBg);

            // Güneybatı (-142° güvenli sektör): Maden Mağarası, Madenci Evleri & Kayalar
            BuildVillageHouse(root.transform, "ForgeHouse",  c + new Vector3(-15f, 0f, -15f), 45f, 3.8f, matTown);
            BuildVillageHouse(root.transform, "MinerHouse",  c + new Vector3(-19f, 0f, -22f), 20f, 3.4f, matTown);
            SpawnWorldProp(root.transform, "MineCave",     ModelsRoot + "/Nature/cliff_cave_rock.fbx",   c + new Vector3(-26f, 0f, -16f), 11f,  45f, null, urpLit);
            SpawnWorldProp(root.transform, "MineCliff1",   ModelsRoot + "/Nature/cliff_block_rock.fbx",  c + new Vector3(-32f, 0f, -12f), 9.5f, 30f, null, urpLit);
            SpawnWorldProp(root.transform, "MineCliff2",   ModelsRoot + "/Nature/cliff_large_rock.fbx",  c + new Vector3(-24f, 0f, -26f), 9.0f, 80f, null, urpLit);
            SpawnWorldProp(root.transform, "OreWagon",     ModelsRoot + "/Train/train-carriage-dirt.fbx", c + new Vector3(-14f, 0f, -10f), 3.2f, 40f, matTrain, urpLit);
            SpawnWorldProp(root.transform, "MineLogs",     ModelsRoot + "/Nature/log_stack.fbx",         c + new Vector3(-12f, 0f, -16f), 2.4f, 45f, null, urpLit);
            SpawnWorldProp(root.transform, "OreRockA",     ModelsRoot + "/Nature/rock_largeA.fbx",       c + new Vector3(-29f, 0f, -22f), 4.2f, 15f, null, urpLit);

            // Kuzey (+97° güvenli sektör): İkiz Dökümhane Bacaları + Demirci Atölyesi
            BuildVillageHouse(root.transform, "SmelterHall", c + new Vector3( 2f,  0f,  23f), 180f, 4.0f, matTown);
            SpawnWorldProp(root.transform, "SmelterChim1", ModelsRoot + "/Town/chimney.fbx",             c + new Vector3(-3f,  0f,  25f), 9.5f, 0f, matTown, urpLit);
            SpawnWorldProp(root.transform, "SmelterChim2", ModelsRoot + "/Town/chimney-top.fbx",         c + new Vector3(-6f,  0f,  28f), 7.5f, 0f, matTown, urpLit);
        }

        // ŞEHİR 2: TUZOVASI (Tamamen raysız Batı (-X, -Z) güvenli bölgesine kurulu!)
        private static void BuildCity2Tuzovasi(Transform parent, Material matSalt, Material matWood, Material matCityRoof, Material matSaltPool, Material matSignBg, Material matTown, Shader urpLit)
        {
            Vector3 c = SteppeTrackNetwork.CityPositions[2];
            GameObject root = new GameObject("City2_Tuzovasi");
            root.transform.parent = parent;
            BuildCityPlatformAndSign(root.transform, 2, "TUZOVASI", "[Tuz Havuzları & Kamp]", new Color(0.75f, 0.96f, 1f), matSalt, matWood, matCityRoof, matSignBg);

            // Tuz Ambarı Evi + Beyaz Tuz Kayaları & Obeliskleri
            BuildVillageHouse(root.transform, "SaltKeeperHouse", c + new Vector3(-17f, 0f, -13f), 65f, 3.6f, matTown);
            SpawnWorldProp(root.transform, "SaltCrystal1", ModelsRoot + "/Nature/stone_tallA.fbx",    c + new Vector3(-26f, 0f,  -4f), 7.5f, 10f, matSalt, urpLit);
            SpawnWorldProp(root.transform, "SaltCrystal2", ModelsRoot + "/Nature/stone_tallB.fbx",    c + new Vector3(-30f, 0f, -10f), 6.2f, 40f, matSalt, urpLit);
            SpawnWorldProp(root.transform, "SaltObelisk",  ModelsRoot + "/Nature/statue_obelisk.fbx", c + new Vector3(-24f, 0f, -14f), 7.0f, 0f,  matSalt, urpLit);

            // Bozkır Tuz Kampı Çadırları & Ateş
            SpawnWorldProp(root.transform, "SaltTent1",    ModelsRoot + "/Nature/tent_detailedOpen.fbx",   c + new Vector3(-19f, 0f, -7f), 4.6f, 45f, null, urpLit);
            SpawnWorldProp(root.transform, "SaltTent2",    ModelsRoot + "/Nature/tent_detailedClosed.fbx", c + new Vector3(-21f, 0f, -2f), 4.2f, 20f, null, urpLit);
            SpawnWorldProp(root.transform, "SaltCampfire", ModelsRoot + "/Nature/campfire_stones.fbx",     c + new Vector3(-14f, 0f, -7f), 1.4f, 0f,  null, urpLit);
            SpawnWorldProp(root.transform, "SaltStall",    ModelsRoot + "/Town/stall.fbx",                 c + new Vector3(-15f, 0f, -2f), 3.6f, 90f, matTown, urpLit);

            // 2 Turkuaz Tuz Buharlaştırma Havuzu
            for (int p = 0; p < 2; p++)
                CreateBox(root.transform, $"SaltPool_{p}", c + new Vector3(-37f, 0.08f, -5f - p * 9f), Quaternion.identity, new Vector3(8.5f, 0.25f, 6.8f), matSaltPool);
        }

        // ŞEHİR 3: İPEKHAN (Tamamen raysız Kuzeybatı (-26, +16) güvenli bölgesine kurulu!)
        private static void BuildCity3Ipekhan(Transform parent, Material matStone, Material matWood, Material matSilk, Material matSignBg, Material matCastle, Material matTown)
        {
            Vector3 c = SteppeTrackNetwork.CityPositions[3];
            GameObject root = new GameObject("City3_Ipekhan");
            root.transform.parent = parent;
            BuildCityPlatformAndSign(root.transform, 3, "İPEKHAN", "[Kubbeli Kervansaray]", new Color(1f, 0.84f, 0.30f), matStone, matWood, matSilk, matSignBg);

            Vector3 han = c + new Vector3(-26f, 0f, 16f);
            SpawnWorldProp(root.transform, "HanGate",     ModelsRoot + "/Castle/gate.fbx",   han + new Vector3(6f,  0f, 0f),  7.5f, -90f, matCastle, null);
            SpawnWorldProp(root.transform, "HanWallN",    ModelsRoot + "/Castle/wall.fbx",   han + new Vector3(0f,  0f, 7f),  6.2f, 0f,   matCastle, null);
            SpawnWorldProp(root.transform, "HanWallS",    ModelsRoot + "/Castle/wall.fbx",   han + new Vector3(0f,  0f, -7f), 6.2f, 180f, matCastle, null);
            SpawnWorldProp(root.transform, "HanWallW",    ModelsRoot + "/Castle/wall.fbx",   han + new Vector3(-6f, 0f, 0f),  6.2f, -90f, matCastle, null);
            SpawnWorldProp(root.transform, "HanFountain", ModelsRoot + "/Town/fountain-round.fbx", han, 2.4f, 0f, matTown, null);

            float[] ox = { -6.5f, 6.5f };
            float[] oz = { -7.0f, 7.0f };
            foreach (float x in ox)
            {
                foreach (float z in oz)
                {
                    Vector3 tp = han + new Vector3(x, 0f, z);
                    SpawnWorldProp(root.transform, "HanTowerBase", ModelsRoot + "/Castle/tower-square-base.fbx", tp, 4.5f, 0f, matCastle, null);
                    SpawnWorldProp(root.transform, "HanTowerMid",  ModelsRoot + "/Castle/tower-square-mid.fbx",  tp + new Vector3(0f, 4.2f, 0f), 4.0f, 0f, matCastle, null, groundAtZero: false);
                    SpawnWorldProp(root.transform, "HanTowerDome", ModelsRoot + "/Castle/tower-square-top-roof-rounded.fbx", tp + new Vector3(0f, 7.6f, 0f), 4.5f, 0f, matCastle, null, groundAtZero: false);
                }
            }

            SpawnWorldProp(root.transform, "SilkStall1",  ModelsRoot + "/Town/stall-red.fbx",  han + new Vector3(10f, 0f, -6f), 3.6f, 90f,  matTown, null);
            SpawnWorldProp(root.transform, "SilkStall2",  ModelsRoot + "/Town/stall-red.fbx",  han + new Vector3(10f, 0f,  6f), 3.6f, 90f,  matTown, null);
            SpawnWorldProp(root.transform, "SilkBanner1", ModelsRoot + "/Town/banner-red.fbx", han + new Vector3(7.2f, 0f, -4f), 4.5f, -90f, matTown, null);
            SpawnWorldProp(root.transform, "SilkBanner2", ModelsRoot + "/Town/banner-red.fbx", han + new Vector3(7.2f, 0f,  4f), 4.5f, -90f, matTown, null);
        }

        // ŞEHİR 4: KÖMÜRTEPE (Tamamen raysız Kuzey (+6, +26) güvenli bölgesine kurulu!)
        private static void BuildCity4Komurtepe(Transform parent, Material matCoal, Material matWood, Material matBandit, Material matSignBg, Material matCastle, Material matTown, Material matTrain, Shader urpLit)
        {
            Vector3 c = SteppeTrackNetwork.CityPositions[4];
            GameObject root = new GameObject("City4_Komurtepe");
            root.transform.parent = parent;
            BuildCityPlatformAndSign(root.transform, 4, "KÖMÜRTEPE", "[Kömür Siloları & Sanayi]", new Color(0.86f, 0.88f, 0.94f), matCoal, matWood, matBandit, matSignBg);

            Vector3 basePos = c + new Vector3(6f, 0f, 26f);
            BuildVillageHouse(root.transform, "CoalOffice", basePos + new Vector3(-11f, 0f, -4f), 160f, 3.8f, matTown);

            for (int s = -1; s <= 1; s++)
            {
                Vector3 sp = basePos + new Vector3(s * 6.0f, 0f, 0f);
                SpawnWorldProp(root.transform, $"SiloBase_{s}", ModelsRoot + "/Castle/tower-hexagon-base.fbx", sp, 4.8f, 0f, matCoal, urpLit);
                SpawnWorldProp(root.transform, $"SiloMid_{s}",  ModelsRoot + "/Castle/tower-hexagon-mid.fbx",  sp + new Vector3(0f, 4.5f, 0f), 4.8f, 0f, matCoal, urpLit, groundAtZero: false);
                SpawnWorldProp(root.transform, $"SiloRoof_{s}", ModelsRoot + "/Castle/tower-hexagon-roof.fbx", sp + new Vector3(0f, 9.0f, 0f), 3.6f, 0f, matCastle, urpLit, groundAtZero: false);
            }

            SpawnWorldProp(root.transform, "CoalChimney", ModelsRoot + "/Town/chimney.fbx",             basePos + new Vector3(-12f, 0f,  5f), 10.5f, 0f,  matTown, urpLit);
            SpawnWorldProp(root.transform, "CoalCar1",    ModelsRoot + "/Train/train-carriage-coal.fbx", basePos + new Vector3(11f,  0f,  2f), 3.4f,  15f, matTrain, urpLit);
            SpawnWorldProp(root.transform, "CoalCar2",    ModelsRoot + "/Train/train-carriage-coal.fbx", basePos + new Vector3(14f,  0f, -2f), 3.4f,  35f, matTrain, urpLit);
            SpawnWorldProp(root.transform, "CoalPeak",    ModelsRoot + "/Nature/rock_tallA.fbx",         basePos + new Vector3(11f,  0f,  8f), 7.5f,  0f,  matCoal, urpLit);
            SpawnWorldProp(root.transform, "CoalFlag",    ModelsRoot + "/Castle/flag-banner-long.fbx",   basePos + new Vector3(-8f,  0f, -2f), 6.5f,  0f,  matCastle, urpLit);
        }

        // Kenney Modüler Köy / Kasaba Evi (Kapı, Panjurlu Pencereler, Dik Çatı & Baca!)
        private static void BuildVillageHouse(Transform parent, string name, Vector3 worldPos, float yaw, float scale, Material matTown)
        {
            GameObject house = new GameObject(name);
            house.transform.SetParent(parent, false);
            house.transform.position = worldPos;
            house.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            house.transform.localScale = Vector3.one * scale;

            PlaceModularPart(house.transform, "Core",   ModelsRoot + "/Town/wall-block.fbx",                Vector3.zero,                   0f,   matTown);
            PlaceModularPart(house.transform, "Front",  ModelsRoot + "/Town/wall-wood-door.fbx",            new Vector3(0f, 0f,  0.50f),    0f,   matTown);
            PlaceModularPart(house.transform, "Back",   ModelsRoot + "/Town/wall-wood.fbx",                 new Vector3(0f, 0f, -0.50f),  180f,   matTown);
            PlaceModularPart(house.transform, "Left",   ModelsRoot + "/Town/wall-wood-window-shutters.fbx", new Vector3(-0.50f, 0f, 0f),  -90f,   matTown);
            PlaceModularPart(house.transform, "Right",  ModelsRoot + "/Town/wall-wood-window-shutters.fbx", new Vector3( 0.50f, 0f, 0f),   90f,   matTown);
            PlaceModularPart(house.transform, "Roof",   ModelsRoot + "/Town/roof-high-gable.fbx",           new Vector3(0f, 0.98f, 0f),     0f,   matTown);
            PlaceModularPart(house.transform, "Chim",   ModelsRoot + "/Town/chimney-top.fbx",               new Vector3(0.26f, 1.35f, -0.15f), 0f, matTown);
        }

        private static void PlaceModularPart(Transform parent, string name, string fbxPath, Vector3 localPos, float localYaw, Material mat)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (asset == null) return;
            GameObject inst = Object.Instantiate(asset);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = Quaternion.Euler(0f, localYaw, 0f);
            inst.transform.localScale = Vector3.one;
            ApplyMaterialsAndCleanup(inst, mat, null, stripColliders: true);
        }

        // =====================================================================
        // BOZKIR DOĞASI (KAMERA & HAYDUT GÖRÜŞÜNÜ KAPATMAYAN ZENGİN ÇEVRE!)
        // =====================================================================
        private static void BuildSteppeEnvironment(Transform parent, Shader urpLit)
        {
            GameObject env = new GameObject("SteppeEnvironment");
            env.transform.parent = parent;

            Vector3[] hillSpots =
            {
                new Vector3(-395f, 0f, -340f), new Vector3(-415f, 0f,  40f),  new Vector3(-380f, 0f, 380f),
                new Vector3( -50f, 0f,  415f), new Vector3( 345f, 0f, 415f),  new Vector3( 455f, 0f, 110f),
                new Vector3( 430f, 0f, -270f), new Vector3( 160f, 0f, -400f), new Vector3(-160f, 0f, -400f),
                new Vector3(  10f, 0f,   35f), new Vector3(-110f, 0f,  -60f), new Vector3( 140f, 0f,  80f),
                new Vector3( -55f, 0f,  175f), new Vector3( 210f, 0f, -155f)
            };

            for (int i = 0; i < hillSpots.Length; i++)
            {
                if (IsTooCloseToAnyRailOrCity(hillSpots[i], 46f)) continue;
                string rockFbx = (i % 2 == 0) ? ModelsRoot + "/Nature/cliff_large_rock.fbx" : ModelsRoot + "/Nature/rock_tallA.fbx";
                float h = (i < 9) ? 26f : 13f;
                SpawnWorldProp(env.transform, $"SteppeButte_{i}", rockFbx, hillSpots[i], h, i * 47f, null, urpLit);
            }

            // 6 Uzun Ray Hattının Kenarlarına Görüşü Kapatmayan Alçak Ot/Çalı/Kaktüs + Arka Planda Ağaçlar!
            string[] lowRoadsideFbx =
            {
                ModelsRoot + "/Nature/grass_large.fbx",
                ModelsRoot + "/Nature/flower_yellowA.fbx",
                ModelsRoot + "/Nature/rock_smallA.fbx",
                ModelsRoot + "/Nature/plant_bushLarge.fbx",
                ModelsRoot + "/Nature/cactus_short.fbx",
                ModelsRoot + "/Nature/stump_round.fbx"
            };
            string[] tallBackFbx =
            {
                ModelsRoot + "/Nature/tree_pineDefaultA.fbx",
                ModelsRoot + "/Nature/tree_oak.fbx",
                ModelsRoot + "/Nature/tree_plateau.fbx",
                ModelsRoot + "/Nature/rock_largeB.fbx",
                ModelsRoot + "/Nature/cactus_tall.fbx"
            };

            int propIdx = 0;
            for (int e = 0; e < SteppeTrackNetwork.TrackEdges.Length; e++)
            {
                int a = SteppeTrackNetwork.TrackEdges[e].A;
                int b = SteppeTrackNetwork.TrackEdges[e].B;
                Vector3 p0 = SteppeTrackNetwork.CityPositions[a];
                Vector3 p1 = SteppeTrackNetwork.GetEdgeControlPoint(a, b);
                Vector3 p2 = SteppeTrackNetwork.CityPositions[b];

                for (int s = 2; s <= 12; s++)
                {
                    float t = s / 14f;
                    Vector3 pt = SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, t);
                    Vector3 nextPt = SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, Mathf.Min(1f, t + 0.03f));
                    Vector3 dir = (nextPt - pt).normalized;
                    Vector3 perp = Vector3.Cross(Vector3.up, dir);

                    for (int side = -1; side <= 1; side += 2)
                    {
                        float distOff = 18f + ((propIdx * 7) % 14);
                        Vector3 cand = pt + perp * (side * distOff);
                        if (IsTooCloseToAnyRailOrCity(cand, 17f)) continue;

                        // Kameranın baktığı ön taraf (+X,-Z) ise SADECE alçak (<1.6m) dekor koy -> haydut & tren %100 görünür!
                        bool isBackgroundSide = (cand.x - pt.x) < 0f || (cand.z - pt.z) > 0f;
                        if (isBackgroundSide && (propIdx % 3 == 0) && !IsTooCloseToAnyRailOrCity(cand, 25f))
                        {
                            int pick = propIdx % tallBackFbx.Length;
                            float h = pick == 4 ? 3.8f : (pick == 3 ? 3.4f : 6.8f);
                            SpawnWorldProp(env.transform, $"SteppeTall_{propIdx}", tallBackFbx[pick], cand, h, propIdx * 53f, null, urpLit);
                        }
                        else
                        {
                            int pick = propIdx % lowRoadsideFbx.Length;
                            float h = pick == 3 ? 1.5f : (pick == 4 ? 1.8f : 1.0f);
                            SpawnWorldProp(env.transform, $"SteppeLow_{propIdx}", lowRoadsideFbx[pick], cand, h, propIdx * 37f, null, urpLit);
                        }
                        propIdx++;
                    }
                }
            }
        }

        // Çevre kaya/ağaçlarının 6 kavisli raydan, 12 adet 64m manevra rayından veya 5 şehirden hiçbirinin üstüne düşmemesini garanti eder!
        private static bool IsTooCloseToAnyRailOrCity(Vector3 pos, float minClearance, bool checkCities = true)
        {
            float minSq = minClearance * minClearance;
            if (checkCities)
            {
                float cityMinSq = Mathf.Max(minClearance, 34f) * Mathf.Max(minClearance, 34f);
                for (int c = 0; c < SteppeTrackNetwork.CityPositions.Length; c++)
                {
                    Vector3 d = pos - SteppeTrackNetwork.CityPositions[c];
                    d.y = 0f;
                    if (d.sqrMagnitude < cityMinSq) return true;
                }
            }

            for (int e = 0; e < SteppeTrackNetwork.TrackEdges.Length; e++)
            {
                int a = SteppeTrackNetwork.TrackEdges[e].A;
                int b = SteppeTrackNetwork.TrackEdges[e].B;
                Vector3 p0 = SteppeTrackNetwork.CityPositions[a];
                Vector3 p1 = SteppeTrackNetwork.GetEdgeControlPoint(a, b);
                Vector3 p2 = SteppeTrackNetwork.CityPositions[b];

                for (int s = 0; s <= 32; s++)
                {
                    Vector3 pt = SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, s / 32f);
                    Vector3 d = pos - pt;
                    d.y = 0f;
                    if (d.sqrMagnitude < minSq) return true;
                }

                // 64m gar manevra raylarını da kontrol et!
                Vector3 startTailDir = -(SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, 1f / 32f) - p0).normalized;
                Vector3 endTailDir   = -(SteppeTrackNetwork.EvalQuadraticBezier(p0, p1, p2, 31f / 32f) - p2).normalized;
                for (float td = 4f; td <= 64f; td += 8f)
                {
                    Vector3 d1 = pos - (p0 + startTailDir * td); d1.y = 0f;
                    if (d1.sqrMagnitude < minSq) return true;
                    Vector3 d2 = pos - (p2 + endTailDir * td); d2.y = 0f;
                    if (d2.sqrMagnitude < minSq) return true;
                }
            }
            return false;
        }

        // =====================================================================
        // YÖNETİCİ BAĞLANTILARI & MODEL YARDIMCI METOTLARI
        // =====================================================================
        private static void WireSceneManagers(LocomotiveController loco, GameObject southBridge, GameObject northBridge, GameObject savedBuggy)
        {
            GameObject existingStationMgr = GameObject.Find("StationManager");
            if (existingStationMgr != null) Object.DestroyImmediate(existingStationMgr);

            GameObject stationMgr = new GameObject("StationManager");
            StationController stationCtrl = stationMgr.AddComponent<StationController>();
            StationDefinition stationDef = AssetDatabase.LoadAssetAtPath<StationDefinition>(DataFolder + "/SO_Station_Bozkir.asset");
            SerializedObject sso = new SerializedObject(stationCtrl);
            sso.FindProperty("stationDefinition").objectReferenceValue = stationDef;
            sso.FindProperty("locomotive").objectReferenceValue = loco;
            sso.ApplyModifiedProperties();

            TrackEditorController editorCtrl = Object.FindAnyObjectByType<TrackEditorController>();
            if (editorCtrl == null)
            {
                GameObject teObj = new GameObject("TrackEditorManager");
                editorCtrl = teObj.AddComponent<TrackEditorController>();
            }
            SerializedObject teSO = new SerializedObject(editorCtrl);
            teSO.FindProperty("canyonBridgeVisual").objectReferenceValue = southBridge;
            teSO.FindProperty("northCanyonBridgeVisual").objectReferenceValue = northBridge;
            teSO.ApplyModifiedProperties();

            GameObject existingBanditMgr = GameObject.Find("BanditWaveManager");
            if (existingBanditMgr != null) Object.DestroyImmediate(existingBanditMgr);

            GameObject banditMgr = new GameObject("BanditWaveManager");
            BanditWaveController banditCtrl = banditMgr.AddComponent<BanditWaveController>();
            SerializedObject bso = new SerializedObject(banditCtrl);
            bso.FindProperty("locomotive").objectReferenceValue = loco;
            bso.FindProperty("banditPrefab").objectReferenceValue = savedBuggy;
            bso.ApplyModifiedProperties();
        }

        private static GameObject SpawnWorldProp(
            Transform parent, string name, string fbxPath, Vector3 worldPos, float targetHeight,
            float yaw, Material overrideMat, Shader urpLit, bool groundAtZero = true)
        {
            GameObject obj = SpawnModelFitHeight(parent, name, fbxPath, targetHeight, 0f, yaw, overrideMat, stripColliders: false, urpLit: urpLit);
            if (obj == null) return null;

            float yAdjust = groundAtZero ? obj.transform.localPosition.y : 0f;
            obj.transform.position = new Vector3(worldPos.x, worldPos.y + yAdjust, worldPos.z);
            return obj;
        }

        private static GameObject SpawnModelFitLength(
            Transform parent, string name, string fbxPath, float targetLength, float localBaseY,
            float yawOffset, Material overrideMat, bool stripColliders)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (asset == null)
            {
                Debug.LogWarning($"[Iron Caravan] Model bulunamadı: {fbxPath}");
                return null;
            }

            GameObject inst = Object.Instantiate(asset);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f);
            inst.transform.localScale = Vector3.one;

            ApplyMaterialsAndCleanup(inst, overrideMat, null, stripColliders);

            if (TryGetCombinedBounds(inst, out Bounds b))
            {
                // Eğer modelin uzun kenarı X eksenindeyse otomatik 90° çevirip ray eksenine (Z) hizala!
                if (b.size.x > b.size.z * 1.15f)
                {
                    inst.transform.localRotation = Quaternion.Euler(0f, yawOffset + 90f, 0f);
                    TryGetCombinedBounds(inst, out b);
                }

                float len = Mathf.Max(b.size.z, 0.01f);
                float scale = targetLength / len;
                inst.transform.localScale = Vector3.one * scale;

                if (TryGetCombinedBounds(inst, out Bounds scaled))
                {
                    float bottomOffset = inst.transform.position.y - scaled.min.y;
                    inst.transform.localPosition = new Vector3(0f, localBaseY + bottomOffset, 0f);
                }
            }

            return inst;
        }

        private static GameObject SpawnModelFitHeight(
            Transform parent, string name, string fbxPath, float targetHeight, float localBaseY,
            float yawOffset, Material overrideMat, bool stripColliders, Shader urpLit = null)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (asset == null)
            {
                Debug.LogWarning($"[Iron Caravan] Model bulunamadı: {fbxPath}");
                return null;
            }

            GameObject inst = Object.Instantiate(asset);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f);
            inst.transform.localScale = Vector3.one;

            ApplyMaterialsAndCleanup(inst, overrideMat, urpLit, stripColliders);

            if (TryGetCombinedBounds(inst, out Bounds b))
            {
                float h = Mathf.Max(b.size.y, 0.01f);
                float scale = targetHeight / h;
                inst.transform.localScale = Vector3.one * scale;

                if (TryGetCombinedBounds(inst, out Bounds scaled))
                {
                    float bottomOffset = inst.transform.position.y - scaled.min.y;
                    inst.transform.localPosition = new Vector3(0f, localBaseY + bottomOffset, 0f);
                }
            }

            return inst;
        }

        private static void ApplyMaterialsAndCleanup(GameObject root, Material overrideMat, Shader urpLit, bool stripColliders)
        {
            if (stripColliders)
            {
                Collider[] cols = root.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) Object.DestroyImmediate(cols[i]);
            }

            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int r = 0; r < renderers.Length; r++)
            {
                MeshRenderer mr = renderers[r];
                Material[] mats = mr.sharedMaterials;
                bool changed = false;

                for (int m = 0; m < mats.Length; m++)
                {
                    if (overrideMat != null)
                    {
                        mats[m] = overrideMat;
                        changed = true;
                    }
                    else if (mats[m] != null && urpLit != null && mats[m].shader != urpLit)
                    {
                        // Nature Kit gömülü materyallerini URP/Lit'e güvenle yükselt (Pembe shader önlenir!)
                        string cleanName = mats[m].name.Replace(" (Instance)", "").Replace("/", "_");
                        Color col = mats[m].HasProperty("_BaseColor") ? mats[m].GetColor("_BaseColor")
                                  : (mats[m].HasProperty("_Color") ? mats[m].GetColor("_Color") : Color.gray);
                        mats[m] = CreateOrGetMaterial($"{MatFolder}/Nature/Mat_Nat_{cleanName}.mat", urpLit, col);
                        changed = true;
                    }
                }

                if (changed) mr.sharedMaterials = mats;
            }
        }

        private static bool TryGetCombinedBounds(GameObject root, out Bounds bounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                bounds = default;
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return true;
        }

        private static GameObject CreateBox(Transform parent, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.parent = parent;
            box.transform.SetPositionAndRotation(pos, rot);
            box.transform.localScale = scale;
            box.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return box;
        }

        private static void UpdateWagonDefinitionPrefab(string assetPath, GameObject prefab)
        {
            WagonDefinition def = AssetDatabase.LoadAssetAtPath<WagonDefinition>(assetPath);
            if (def == null || prefab == null) return;
            SerializedObject so = new SerializedObject(def);
            so.FindProperty("prefab").objectReferenceValue = prefab;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(def);
        }

        private static Material CreateOrGetMaterial(string path, Shader shader, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { color = color };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }

        private static Material CreateOrGetTexturedMaterial(string path, Shader shader, string texturePath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (mat == null)
            {
                mat = new Material(shader) { color = Color.white };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (tex != null)
            {
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }
    }
}
