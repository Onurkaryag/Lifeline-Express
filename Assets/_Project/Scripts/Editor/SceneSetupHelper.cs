using System.IO;
using UnityEditor;
using UnityEngine;
using IronCaravan.Runtime;

namespace IronCaravan.Editor
{
    public static class SceneSetupHelper
    {
        [MenuItem("Tools/Iron Caravan/Setup Sprint 2 Scene (Wagons & Train Chain)")]
        public static void SetupSprint2Scene()
        {
            // 1. Klasörleri hazırla
            string matFolder = "Assets/_Project/Art/Materials";
            string prefabFolder = "Assets/_Project/Prefabs";
            string dataFolder = "Assets/_Project/Data";
            if (!Directory.Exists(matFolder)) Directory.CreateDirectory(matFolder);
            if (!Directory.Exists(prefabFolder)) Directory.CreateDirectory(prefabFolder);
            if (!Directory.Exists(dataFolder)) Directory.CreateDirectory(dataFolder);

            // 2. Materyalleri hazırla
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material matBlack = CreateOrGetMaterial(matFolder + "/Mat_Locomotive_Black.mat", shader, new Color(0.12f, 0.12f, 0.14f));
            Material matOrange = CreateOrGetMaterial(matFolder + "/Mat_Cabin_Orange.mat", shader, new Color(0.92f, 0.55f, 0.22f));
            Material matSteel = CreateOrGetMaterial(matFolder + "/Mat_Rail_Steel.mat", shader, new Color(0.7f, 0.72f, 0.75f));
            Material matWood = CreateOrGetMaterial(matFolder + "/Mat_Wood_Tie.mat", shader, new Color(0.35f, 0.22f, 0.14f));
            Material matGround = CreateOrGetMaterial(matFolder + "/Mat_Ground.mat", shader, new Color(0.48f, 0.44f, 0.38f));
            Material matCargo = CreateOrGetMaterial(matFolder + "/Mat_Cargo_Teal.mat", shader, new Color(0.2f, 0.45f, 0.55f));
            Material matArmored = CreateOrGetMaterial(matFolder + "/Mat_Armored_Iron.mat", shader, new Color(0.28f, 0.28f, 0.32f));

            AssetDatabase.SaveAssets();

            // 3. Kargo Vagonu Prefab'ı Oluştur (Slayt 8)
            GameObject cargoPrefabObj = CreateWagonModel("Wagon_Cargo", matCargo, matBlack, matSteel, isArmored: false);
            string cargoPrefabPath = prefabFolder + "/Wagon_Cargo.prefab";
            GameObject savedCargoPrefab = PrefabUtility.SaveAsPrefabAsset(cargoPrefabObj, cargoPrefabPath);
            Object.DestroyImmediate(cargoPrefabObj);

            // 4. Zırhlı Vagon Prefab'ı Oluştur (Slayt 8)
            GameObject armoredPrefabObj = CreateWagonModel("Wagon_Armored", matArmored, matBlack, matSteel, isArmored: true);
            string armoredPrefabPath = prefabFolder + "/Wagon_Armored.prefab";
            GameObject savedArmoredPrefab = PrefabUtility.SaveAsPrefabAsset(armoredPrefabObj, armoredPrefabPath);
            Object.DestroyImmediate(armoredPrefabObj);

            // 5. Slayt 11: ScriptableObject Veri Dosyalarını Oluştur
            CreateWagonDefinitionAsset(dataFolder + "/SO_Wagon_Cargo.asset", "Ağır Yük Vagonu", WagonKind.Cargo, 15f, 50, savedCargoPrefab);
            CreateWagonDefinitionAsset(dataFolder + "/SO_Wagon_Armored.asset", "Korumalı Zırhlı Vagon", WagonKind.Armored, 25f, 10, savedArmoredPrefab);

            // 6. Sahnedeki Lokomotifi bul ve Prefab referanslarını bağla
            GameObject loco = GameObject.Find("Black Devotion");
            if (loco != null)
            {
                var controller = loco.GetComponent<LocomotiveController>();
                if (controller != null)
                {
                    SerializedObject so = new SerializedObject(controller);
                    so.FindProperty("cargoWagonPrefab").objectReferenceValue = savedCargoPrefab;
                    so.FindProperty("armoredWagonPrefab").objectReferenceValue = savedArmoredPrefab;
                    so.FindProperty("speed").floatValue = 10f;
                    so.FindProperty("cameraOffset").vector3Value = new Vector3(14f, 15f, -14f);
                    so.ApplyModifiedProperties();
                }
            }

            // Ray hattını uzat ve telgraf direklerini ekle (hareket hissi için)
            ExtendTrackAndAddPoles(matSteel, matWood);

            // Kamerayı geniş açılı pozisyona al
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(14f, 15f, -14f);
                cam.transform.rotation = Quaternion.Euler(35f, -40f, 0f);
            }

            // Sahneyi kaydet
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
            );

            Debug.Log("<color=green><b>[Iron Caravan]</b> 2. Aşama (Geniş Kamera & Vagon Zinciri) Başarıyla Güncellendi!</color>");
        }

        [MenuItem("Tools/Iron Caravan/Setup Sprint 3 Scene (Station, Platform & Telegraph)")]
        public static void SetupSprint3Scene()
        {
            string matFolder = "Assets/_Project/Art/Materials";
            string prefabFolder = "Assets/_Project/Prefabs";
            string dataFolder = "Assets/_Project/Data";
            if (!Directory.Exists(matFolder)) Directory.CreateDirectory(matFolder);
            if (!Directory.Exists(prefabFolder)) Directory.CreateDirectory(prefabFolder);
            if (!Directory.Exists(dataFolder)) Directory.CreateDirectory(dataFolder);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material matStone = CreateOrGetMaterial(matFolder + "/Mat_Station_Stone.mat", shader, new Color(0.62f, 0.58f, 0.52f));
            Material matWood = CreateOrGetMaterial(matFolder + "/Mat_Wood_Tie.mat", shader, new Color(0.35f, 0.22f, 0.14f));
            Material matRoof = CreateOrGetMaterial(matFolder + "/Mat_Station_Roof.mat", shader, new Color(0.55f, 0.22f, 0.16f));
            Material matPassenger = CreateOrGetMaterial(matFolder + "/Mat_Passenger_Coat.mat", shader, new Color(0.18f, 0.35f, 0.65f));
            Material matSkin = CreateOrGetMaterial(matFolder + "/Mat_Passenger_Head.mat", shader, new Color(0.92f, 0.78f, 0.65f));
            Material matPassengerWagon = CreateOrGetMaterial(matFolder + "/Mat_Wagon_Passenger_Green.mat", shader, new Color(0.18f, 0.52f, 0.30f));
            Material matWindow = CreateOrGetMaterial(matFolder + "/Mat_Wagon_Window.mat", shader, new Color(0.95f, 0.88f, 0.55f));
            Material matBlack = CreateOrGetMaterial(matFolder + "/Mat_Locomotive_Black.mat", shader, new Color(0.12f, 0.12f, 0.14f));
            Material matSteel = CreateOrGetMaterial(matFolder + "/Mat_Rail_Steel.mat", shader, new Color(0.7f, 0.72f, 0.75f));

            AssetDatabase.SaveAssets();

            // 1. Yeşil Yolcu Vagonu Prefab'ı + ScriptableObject (Slayt 8 & 11)
            GameObject passWagonTemp = CreatePassengerWagonModel("Wagon_Passenger", matPassengerWagon, matBlack, matSteel, matWindow);
            GameObject savedPassWagonPrefab = PrefabUtility.SaveAsPrefabAsset(passWagonTemp, prefabFolder + "/Wagon_Passenger.prefab");
            Object.DestroyImmediate(passWagonTemp);

            CreateWagonDefinitionAsset(dataFolder + "/SO_Wagon_Passenger.asset", "Yolcu Vagonu", WagonKind.Passenger, 12f, 4, savedPassWagonPrefab);

            // Lokomotife Yolcu Vagonu prefab'ını bağla
            LocomotiveController loco = Object.FindFirstObjectByType<LocomotiveController>();
            if (loco != null)
            {
                SerializedObject locoSO = new SerializedObject(loco);
                locoSO.FindProperty("passengerWagonPrefab").objectReferenceValue = savedPassWagonPrefab;
                locoSO.FindProperty("seatsPerPassengerWagon").intValue = 4;
                locoSO.ApplyModifiedProperties();
            }

            // 2. Basit Low-Poly Yolcu Prefab'ı oluştur
            GameObject passengerTemp = CreatePassengerModel("Passenger_Base", matPassenger, matSkin);
            string passengerPrefabPath = prefabFolder + "/Passenger_Base.prefab";
            GameObject savedPassengerPrefab = PrefabUtility.SaveAsPrefabAsset(passengerTemp, passengerPrefabPath);
            Object.DestroyImmediate(passengerTemp);

            // 3. Slayt 7 & 11: StationDefinition ScriptableObject oluştur
            string stationAssetPath = dataFolder + "/SO_Station_Bozkir.asset";
            StationDefinition stationDef = AssetDatabase.LoadAssetAtPath<StationDefinition>(stationAssetPath);
            if (stationDef == null)
            {
                stationDef = ScriptableObject.CreateInstance<StationDefinition>();
                AssetDatabase.CreateAsset(stationDef, stationAssetPath);
            }

            SerializedObject stationSO = new SerializedObject(stationDef);
            stationSO.FindProperty("stationName").stringValue = "Bozkır İstasyonu";
            stationSO.FindProperty("platformDistance").floatValue = 20f;
            stationSO.FindProperty("stopRadius").floatValue = 6f;
            stationSO.FindProperty("passengerPatience").floatValue = 20f;
            stationSO.FindProperty("passengerPrefab").objectReferenceValue = savedPassengerPrefab;
            stationSO.ApplyModifiedProperties();
            EditorUtility.SetDirty(stationDef);
            AssetDatabase.SaveAssets();

            // 4. İstasyonu RAYIN SOL TARAFINA (X = -3.4) kur -> Kameraya %100 açık!
            GameObject existingStation = GameObject.Find("Station_Bozkir");
            if (existingStation != null) Object.DestroyImmediate(existingStation);

            GameObject stationRoot = new GameObject("Station_Bozkir");
            stationRoot.transform.position = new Vector3(-3.4f, 0f, 20f);

            // Açık Taş Peron Platformu (Ön kenarı tamamen açık, yolcular net görünür!)
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "PlatformDeck";
            deck.transform.parent = stationRoot.transform;
            deck.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            deck.transform.localScale = new Vector3(3.6f, 0.5f, 12f);
            deck.GetComponent<MeshRenderer>().sharedMaterial = matStone;

            // Arka Tarafta Ahşap Çatı Direkleri (Yolcuların önünü kapatmaz!)
            float[] zPillars = { -4.8f, 0f, 4.8f };
            foreach (float pz in zPillars)
            {
                GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = "Pillar";
                pillar.transform.parent = stationRoot.transform;
                pillar.transform.localPosition = new Vector3(-1.3f, 1.75f, pz);
                pillar.transform.localScale = new Vector3(0.25f, 2.5f, 0.25f);
                pillar.GetComponent<MeshRenderer>().sharedMaterial = matWood;
            }

            // Arka Sundurma Çatısı (Sadece peronun arkasını örter, ön kenar kameraya açık)
            GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "CanopyRoof";
            roof.transform.parent = stationRoot.transform;
            roof.transform.localPosition = new Vector3(-1.2f, 3.0f, 0f);
            roof.transform.localScale = new Vector3(1.8f, 0.22f, 12.4f);
            roof.GetComponent<MeshRenderer>().sharedMaterial = matRoof;

            // İstasyon Tabelası
            GameObject sign = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sign.name = "StationSign";
            sign.transform.parent = stationRoot.transform;
            sign.transform.localPosition = new Vector3(-0.35f, 2.55f, 0f);
            sign.transform.localScale = new Vector3(0.12f, 0.55f, 3.6f);
            sign.GetComponent<MeshRenderer>().sharedMaterial = matWood;

            // 5. StationController bileşenini ekle ve bağlantıları kur
            StationController controller = stationRoot.AddComponent<StationController>();

            SerializedObject ctrlSO = new SerializedObject(controller);
            ctrlSO.FindProperty("stationDefinition").objectReferenceValue = stationDef;
            ctrlSO.FindProperty("locomotive").objectReferenceValue = loco;
            ctrlSO.FindProperty("platformX").floatValue = -2.2f;
            ctrlSO.FindProperty("passengerSpacing").floatValue = 1.2f;
            ctrlSO.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(stationRoot, prefabFolder + "/Station_Bozkir.prefab");

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
            );

            Debug.Log("<color=green><b>[Iron Caravan]</b> 3. Aşama (Sol Açık Peron, Yolcu Vagonu, Sabır Sayacı & Telgraf Defteri) Kuruldu!</color>");
        }

        [MenuItem("Tools/Iron Caravan/Setup Sprint 4 Scene (Track Editor & Menu Stack)")]
        public static void SetupSprint4Scene()
        {
            string matFolder = "Assets/_Project/Art/Materials";
            if (!Directory.Exists(matFolder)) Directory.CreateDirectory(matFolder);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material matSteel = CreateOrGetMaterial(matFolder + "/Mat_Rail_Steel.mat", shader, new Color(0.7f, 0.72f, 0.75f));
            Material matWood = CreateOrGetMaterial(matFolder + "/Mat_Wood_Tie.mat", shader, new Color(0.35f, 0.22f, 0.14f));
            Material matGround = CreateOrGetMaterial(matFolder + "/Mat_Ground.mat", shader, new Color(0.48f, 0.44f, 0.38f));
            Material matCanyon = CreateOrGetMaterial(matFolder + "/Mat_Canyon_Dark.mat", shader, new Color(0.14f, 0.11f, 0.10f));
            Material matBridge = CreateOrGetMaterial(matFolder + "/Mat_Bridge_Iron.mat", shader, new Color(0.42f, 0.24f, 0.16f));
            Material matCityWall = CreateOrGetMaterial(matFolder + "/Mat_City_Wall.mat", shader, new Color(0.76f, 0.68f, 0.54f));
            Material matCityRoof = CreateOrGetMaterial(matFolder + "/Mat_City_Roof.mat", shader, new Color(0.22f, 0.42f, 0.52f));
            AssetDatabase.SaveAssets();

            // 1. Mevcut ray hattını 60. metrede kes (60m - 100m arası Kanyon Uçurumu olsun!)
            GameObject trackRoot = GameObject.Find("RailTrack");
            if (trackRoot != null)
            {
                Transform ground = trackRoot.transform.Find("Ground");
                if (ground != null)
                {
                    ground.position = new Vector3(0f, -0.1f, 20f);
                    ground.localScale = new Vector3(6f, 1f, 8f); // -20m .. +60m arası
                }

                Transform leftRail = trackRoot.transform.Find("LeftRail");
                Transform rightRail = trackRoot.transform.Find("RightRail");
                if (leftRail != null)
                {
                    leftRail.position = new Vector3(-0.5f, 0.05f, 20f);
                    leftRail.localScale = new Vector3(0.08f, 0.1f, 80f);
                }
                if (rightRail != null)
                {
                    rightRail.position = new Vector3(0.5f, 0.05f, 20f);
                    rightRail.localScale = new Vector3(0.08f, 0.1f, 80f);
                }

                // 60. metreden sonraki eski travers ve direkleri temizle
                CleanupPastZ(trackRoot.transform.Find("Sleepers"), 60f);
                CleanupPastZ(trackRoot.transform.Find("TelegraphPoles"), 60f);
            }

            // 2. Kanyon Uçurumu (60m - 100m) + Karşı Kıyı & Kanyon Şehri (100m - 135m)
            GameObject existingCanyon = GameObject.Find("CanyonAndCity");
            if (existingCanyon != null) Object.DestroyImmediate(existingCanyon);

            GameObject canyonRoot = new GameObject("CanyonAndCity");

            // Koyu renkli Kanyon Uçurumu tabanı (60m - 100m arası)
            GameObject chasm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chasm.name = "CanyonChasm";
            chasm.transform.parent = canyonRoot.transform;
            chasm.transform.position = new Vector3(0f, -3.5f, 80f);
            chasm.transform.localScale = new Vector3(60f, 0.5f, 40f);
            chasm.GetComponent<MeshRenderer>().sharedMaterial = matCanyon;

            // Karşı Kıyı Zemini (100m - 140m)
            GameObject farGround = GameObject.CreatePrimitive(PrimitiveType.Plane);
            farGround.name = "FarGround";
            farGround.transform.parent = canyonRoot.transform;
            farGround.transform.position = new Vector3(0f, -0.1f, 120f);
            farGround.transform.localScale = new Vector3(6f, 1f, 4f);
            farGround.GetComponent<MeshRenderer>().sharedMaterial = matGround;

            // Karşı Kıyı Rayları (100m - 130m)
            CreateRailSegment(canyonRoot.transform, "FarLeftRail", -0.5f, 115f, 30f, matSteel);
            CreateRailSegment(canyonRoot.transform, "FarRightRail", 0.5f, 115f, 30f, matSteel);
            for (float z = 101f; z <= 128f; z += 1.5f)
            {
                GameObject tie = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tie.name = "FarSleeper";
                tie.transform.parent = canyonRoot.transform;
                tie.transform.position = new Vector3(0f, 0f, z);
                tie.transform.localScale = new Vector3(1.6f, 0.06f, 0.35f);
                tie.GetComponent<MeshRenderer>().sharedMaterial = matWood;
            }

            // Hedef Şehir: DEMİRKAYA MADEN ŞEHRİ (Z = 110m, rayın sol tarafında kameraya açık!)
            GameObject cityGroup = new GameObject("City_Demirkaya");
            cityGroup.transform.parent = canyonRoot.transform;
            cityGroup.transform.position = new Vector3(-4.5f, 0f, 112f);

            // Maden & Sanayi Binaları (Fırın, Depo ve Yüksek Maden Bacası) + Yolcu Peronu
            CreateCityBuilding(cityGroup.transform, "SmelterHall", new Vector3(-2.5f, 0f, 0f), new Vector3(4f, 4.5f, 6f), matCityWall, matCityRoof);
            CreateCityBuilding(cityGroup.transform, "OreDepot", new Vector3(-3.0f, 0f, -7f), new Vector3(3.5f, 3.2f, 4.5f), matCityWall, matCityRoof);
            CreateCityBuilding(cityGroup.transform, "MineChimney", new Vector3(-3.2f, 0f, 6.5f), new Vector3(2.2f, 8.0f, 2.2f), matBridge, matCanyon);

            // Demirkaya Açık Taş Yolcu Peronu (110. metre — yolcular net görünür!)
            GameObject demirkayaDeck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            demirkayaDeck.name = "DemirkayaPlatformDeck";
            demirkayaDeck.transform.parent = canyonRoot.transform;
            demirkayaDeck.transform.position = new Vector3(-3.4f, 0.25f, 110f);
            demirkayaDeck.transform.localScale = new Vector3(3.6f, 0.5f, 12f);
            demirkayaDeck.GetComponent<MeshRenderer>().sharedMaterial = matCityWall;

            // Değirmenköy (20m) arkasına belirgin bir DEĞİRMEN KULESİ + KANATLARI ekle!
            GameObject existingMill = GameObject.Find("Degirmenkoy_Windmill");
            if (existingMill != null) Object.DestroyImmediate(existingMill);

            GameObject mill = new GameObject("Degirmenkoy_Windmill");
            mill.transform.position = new Vector3(-8.5f, 0f, 20f);
            CreateCityBuilding(mill.transform, "MillTower", Vector3.zero, new Vector3(3.2f, 6.5f, 3.2f), matCityWall, matCityRoof);

            // Çapraz Değirmen Kanatları (Gıda şehri olduğu ilk bakışta belli olsun!)
            GameObject blade1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade1.name = "MillBlade_1";
            blade1.transform.parent = mill.transform;
            blade1.transform.localPosition = new Vector3(1.8f, 4.8f, 0f);
            blade1.transform.localRotation = Quaternion.Euler(45f, 0f, 0f);
            blade1.transform.localScale = new Vector3(0.2f, 5.5f, 0.7f);
            blade1.GetComponent<MeshRenderer>().sharedMaterial = matWood;

            GameObject blade2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade2.name = "MillBlade_2";
            blade2.transform.parent = mill.transform;
            blade2.transform.localPosition = new Vector3(1.8f, 4.8f, 0f);
            blade2.transform.localRotation = Quaternion.Euler(-45f, 0f, 0f);
            blade2.transform.localScale = new Vector3(0.2f, 5.5f, 0.7f);
            blade2.GetComponent<MeshRenderer>().sharedMaterial = matWood;

            // 3. 3D KANYON KÖPRÜSÜ (60m - 100m arası) -> Editörde yol tamamlanınca aktif olur!
            GameObject bridge = new GameObject("CanyonBridge");
            bridge.transform.parent = canyonRoot.transform;

            GameObject bridgeDeck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bridgeDeck.name = "BridgeDeck";
            bridgeDeck.transform.parent = bridge.transform;
            bridgeDeck.transform.position = new Vector3(0f, -0.2f, 80f);
            bridgeDeck.transform.localScale = new Vector3(2.6f, 0.35f, 40f);
            bridgeDeck.GetComponent<MeshRenderer>().sharedMaterial = matBridge;

            // Köprü yan korkulukları
            CreateRailSegment(bridge.transform, "BridgeRailLeft", -0.5f, 80f, 40f, matSteel);
            CreateRailSegment(bridge.transform, "BridgeRailRight", 0.5f, 80f, 40f, matSteel);

            // Köprü ayakları
            float[] pillarZs = { 66f, 75f, 85f, 94f };
            foreach (float pz in pillarZs)
            {
                GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                leg.name = "BridgePillar";
                leg.transform.parent = bridge.transform;
                leg.transform.position = new Vector3(0f, -1.9f, pz);
                leg.transform.localScale = new Vector3(2.0f, 3.2f, 0.8f);
                leg.GetComponent<MeshRenderer>().sharedMaterial = matBridge;
            }

            // 4. TrackEditorManager'ı kur ve 3D köprüyü bağla
            GameObject existing = GameObject.Find("TrackEditorManager");
            if (existing != null) Object.DestroyImmediate(existing);

            GameObject manager = new GameObject("TrackEditorManager");
            TrackEditorController editorCtrl = manager.AddComponent<TrackEditorController>();

            SerializedObject so = new SerializedObject(editorCtrl);
            so.FindProperty("canyonBridgeVisual").objectReferenceValue = bridge;
            so.ApplyModifiedProperties();

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
            );

            Debug.Log("<color=green><b>[Iron Caravan]</b> 4. Aşama (3D Kanyon Köprüsü, Hedef Şehir & Ray Editörü) Kuruldu!</color>");
        }

        [MenuItem("Tools/Iron Caravan/Setup Sprint 6 Scene (Branching 5-City World & Final Demo)")]
        public static void SetupSprint6Scene()
        {
            string matFolder = "Assets/_Project/Art/Materials";
            string prefabFolder = "Assets/_Project/Prefabs";
            string dataFolder = "Assets/_Project/Data";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material matBlack    = CreateOrGetMaterial(matFolder + "/Mat_Locomotive_Black.mat", shader, new Color(0.12f, 0.12f, 0.14f));
            Material matSteel    = CreateOrGetMaterial(matFolder + "/Mat_Rail_Steel.mat", shader, new Color(0.72f, 0.75f, 0.78f));
            Material matWood     = CreateOrGetMaterial(matFolder + "/Mat_Wood_Tie.mat", shader, new Color(0.36f, 0.22f, 0.13f));
            Material matGround   = CreateOrGetMaterial(matFolder + "/Mat_Ground.mat", shader, new Color(0.56f, 0.50f, 0.39f));
            Material matHill     = CreateOrGetMaterial(matFolder + "/Mat_Steppe_Hill.mat", shader, new Color(0.45f, 0.38f, 0.28f));
            Material matPine     = CreateOrGetMaterial(matFolder + "/Mat_Steppe_Pine.mat", shader, new Color(0.18f, 0.40f, 0.20f));
            Material matWheat    = CreateOrGetMaterial(matFolder + "/Mat_Wheat_Gold.mat", shader, new Color(0.88f, 0.72f, 0.22f));
            Material matStone    = CreateOrGetMaterial(matFolder + "/Mat_Station_Stone.mat", shader, new Color(0.64f, 0.60f, 0.54f));
            Material matRoof     = CreateOrGetMaterial(matFolder + "/Mat_Station_Roof.mat", shader, new Color(0.58f, 0.20f, 0.14f));
            Material matArmored  = CreateOrGetMaterial(matFolder + "/Mat_Armored_Iron.mat", shader, new Color(0.28f, 0.28f, 0.32f));
            Material matBandit   = CreateOrGetMaterial(matFolder + "/Mat_Bandit_Red.mat", shader, new Color(0.84f, 0.14f, 0.12f));
            Material matSalt     = CreateOrGetMaterial(matFolder + "/Mat_Salt_White.mat", shader, new Color(0.93f, 0.96f, 0.98f));
            Material matSaltPool = CreateOrGetMaterial(matFolder + "/Mat_Salt_Pool.mat", shader, new Color(0.56f, 0.85f, 0.90f));
            Material matSilk     = CreateOrGetMaterial(matFolder + "/Mat_Silk_Gold.mat", shader, new Color(0.88f, 0.66f, 0.20f));
            Material matCoal     = CreateOrGetMaterial(matFolder + "/Mat_Coal_Dark.mat", shader, new Color(0.16f, 0.16f, 0.18f));
            Material matBridge   = CreateOrGetMaterial(matFolder + "/Mat_Bridge_Iron.mat", shader, new Color(0.44f, 0.24f, 0.15f));
            Material matCanyon   = CreateOrGetMaterial(matFolder + "/Mat_Canyon_Dark.mat", shader, new Color(0.12f, 0.09f, 0.08f));
            Material matCityWall = CreateOrGetMaterial(matFolder + "/Mat_City_Wall.mat", shader, new Color(0.78f, 0.70f, 0.56f));
            Material matCityRoof = CreateOrGetMaterial(matFolder + "/Mat_City_Roof.mat", shader, new Color(0.22f, 0.42f, 0.52f));
            Material matSignBg   = CreateOrGetMaterial(matFolder + "/Mat_Sign_DarkWood.mat", shader, new Color(0.12f, 0.10f, 0.09f));
            AssetDatabase.SaveAssets();

            // 1. Zırhlı Vagon Prefab'ını üstündeki DÖNER TOP NAMLUSU ile yenile!
            GameObject armoredTemp = CreateWagonModel("Wagon_Armored", matArmored, matBlack, matSteel, isArmored: true);
            GameObject savedArmored = PrefabUtility.SaveAsPrefabAsset(armoredTemp, prefabFolder + "/Wagon_Armored.prefab");
            Object.DestroyImmediate(armoredTemp);

            LocomotiveController loco = Object.FindAnyObjectByType<LocomotiveController>();
            if (loco != null)
            {
                SerializedObject locoSO = new SerializedObject(loco);
                locoSO.FindProperty("armoredWagonPrefab").objectReferenceValue = savedArmored;
                locoSO.FindProperty("baseSpeed").floatValue = 28f;
                locoSO.FindProperty("currentDistance").floatValue = 0f;
                locoSO.FindProperty("cameraOffset").vector3Value = new Vector3(14f, 16f, -14f);
                locoSO.ApplyModifiedProperties();

                // Lokomotifi başlangıç şehri Değirmenköy'e yerleştir
                loco.transform.position = SteppeTrackNetwork.CityPositions[0] + new Vector3(0f, 0.5f, 0f);
                Camera cam = Camera.main;
                if (cam != null)
                {
                    cam.transform.position = loco.transform.position + new Vector3(14f, 16f, -14f);
                    cam.transform.rotation = Quaternion.Euler(36f, -40f, 0f);
                }
            }

            // 2. 3D HAYDUT AT ARABASI Prefab'ı oluştur (Önde bozkır atı, arkada kırmızı tenteli at arabası + bayrak!)
            Material matHorse = CreateOrGetMaterial(matFolder + "/Mat_Bandit_Horse.mat", shader, new Color(0.46f, 0.28f, 0.14f));
            AssetDatabase.SaveAssets();
            GameObject buggyTemp = CreateBanditBuggyModel("SteppeBanditBuggy", matBandit, matWood, matHorse, matBlack);
            GameObject savedBuggy = PrefabUtility.SaveAsPrefabAsset(buggyTemp, prefabFolder + "/SteppeBanditBuggy.prefab");
            Object.DestroyImmediate(buggyTemp);

            // 3. Eski doğrusal yol sahne parçalarını temizle (temiz halka + dallanan haritaya geç!)
            string[] oldObjects = { "RailTrack", "CanyonAndCity", "Degirmenkoy_Windmill", "SteppeWorld_500m", "SteppeWorld_Branching", "Station_Bozkir" };
            for (int i = 0; i < oldObjects.Length; i++)
            {
                GameObject oldObj = GameObject.Find(oldObjects[i]);
                if (oldObj != null) Object.DestroyImmediate(oldObj);
            }

            // 4. GENİŞ, DÖNMELİ VE DALLANAN 950m x 880m 3D BOZKIR DÜNYASI (Şehirler arası 11-15 sn!)
            GameObject worldRoot = new GameObject("SteppeWorld_Branching");

            // Geniş Bozkır Zemini (1160m x 1100m)
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "SteppeTerrainPlane";
            ground.transform.parent = worldRoot.transform;
            ground.transform.position = new Vector3(18f, -0.1f, 18f);
            ground.transform.localScale = new Vector3(116f, 1f, 110f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = matGround;

            // Çevre Tepeler, Kayalar ve Bozkır Çamları (Dünya derinliği ve hız hissi!)
            BuildSteppeEnvironment(worldRoot.transform, matHill, matWood, matPine, matCoal);

            // 5. TÜM 6 DALLANAN & KAVİSLİ 3D RAY HATTINI + 2 KANYON KÖPRÜSÜNÜ ÇİZ!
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
                    matSteel, matWood, matBridge, matCanyon, matHill, matSaltPool);
            }

            // 6. 5 ŞEHRİN TAMAMI: AÇIK TAŞ YOLCU PERONU + DEV 3D TABELA + DETAYLI ÇOK PARÇALI MİMARİ!
            BuildCity0Degirmenkoy(worldRoot.transform, matStone, matWood, matRoof, matCityWall, matCityRoof, matWheat, matSignBg);
            BuildCity1Demirkaya(worldRoot.transform, matStone, matWood, matRoof, matCityWall, matBridge, matCoal, matBandit, matSignBg);
            BuildCity2Tuzovasi(worldRoot.transform, matStone, matWood, matRoof, matSalt, matSaltPool, matCityRoof, matSignBg);
            BuildCity3Ipekhan(worldRoot.transform, matStone, matWood, matRoof, matCityWall, matSilk, matBandit, matSignBg);
            BuildCity4Komurtepe(worldRoot.transform, matStone, matWood, matRoof, matCoal, matBridge, matSteel, matBandit, matSignBg);

            // 7. StationManager (Tüm 5 şehir peronunu yöneten StationController)
            GameObject existingStationMgr = GameObject.Find("StationManager");
            if (existingStationMgr != null) Object.DestroyImmediate(existingStationMgr);

            GameObject stationMgr = new GameObject("StationManager");
            StationController stationCtrl = stationMgr.AddComponent<StationController>();
            StationDefinition stationDef = AssetDatabase.LoadAssetAtPath<StationDefinition>(dataFolder + "/SO_Station_Bozkir.asset");
            SerializedObject sso = new SerializedObject(stationCtrl);
            sso.FindProperty("stationDefinition").objectReferenceValue = stationDef;
            sso.FindProperty("locomotive").objectReferenceValue = loco;
            sso.ApplyModifiedProperties();

            // 8. TrackEditorManager'ı hem Güney hem Kuzey 3D Kanyon Köprülerine bağla!
            TrackEditorController editorCtrl = Object.FindAnyObjectByType<TrackEditorController>();
            if (editorCtrl == null)
            {
                GameObject teObj = new GameObject("TrackEditorManager");
                editorCtrl = teObj.AddComponent<TrackEditorController>();
            }
            SerializedObject teSO = new SerializedObject(editorCtrl);
            teSO.FindProperty("canyonBridgeVisual").objectReferenceValue = canyonBridgeRoot;
            teSO.FindProperty("northCanyonBridgeVisual").objectReferenceValue = northBridgeRoot;
            teSO.ApplyModifiedProperties();

            // 9. BanditWaveManager'ı kur ve yeni Tekerlekli Haydut Aracı prefab'ını bağla
            GameObject existingBanditMgr = GameObject.Find("BanditWaveManager");
            if (existingBanditMgr != null) Object.DestroyImmediate(existingBanditMgr);

            GameObject manager = new GameObject("BanditWaveManager");
            BanditWaveController banditCtrl = manager.AddComponent<BanditWaveController>();
            SerializedObject bso = new SerializedObject(banditCtrl);
            bso.FindProperty("locomotive").objectReferenceValue = loco;
            bso.FindProperty("banditPrefab").objectReferenceValue = savedBuggy;
            bso.ApplyModifiedProperties();

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
            );

            Debug.Log("<color=green><b>[Iron Caravan]</b> 6. Aşama (260x240m Halka & Dallanan 5 Şehirli Dünya, 5 Yolcu Peronu, Dev Tabelalar & Fareli Top) Kuruldu!</color>");
        }

        private static void BuildCurvedRailEdge(
            Transform parent, Transform bridgeParent, int cityA, int cityB, bool isCanyonEdge,
            Material matSteel, Material matWood, Material matBridge, Material matCanyon, Material matHill, Material matWater)
        {
            GameObject edgeRoot = new GameObject($"RailEdge_{cityA}_{cityB}");
            edgeRoot.transform.parent = parent;

            Vector3 p0 = SteppeTrackNetwork.CityPositions[cityA];
            Vector3 p1 = SteppeTrackNetwork.GetEdgeControlPoint(cityA, cityB);
            Vector3 p2 = SteppeTrackNetwork.CityPositions[cityB];

            // Kanyon hattıysa: Z-fighting SIFIR olan, kayalık kenarlı ve dere yataklı gerçek 3D Kanyon Uçurumu!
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

                // 1) Dış kayalık kanyon kenar bandı (Y = -0.05 -> zeminle Z-fighting olmaz!)
                GameObject outerRim = GameObject.CreatePrimitive(PrimitiveType.Cube);
                outerRim.name = "GorgeOuterRim";
                outerRim.transform.parent = gorge.transform;
                outerRim.transform.SetPositionAndRotation(new Vector3(gorgeCenter.x, -0.05f, gorgeCenter.z), gorgeRot);
                outerRim.transform.localScale = new Vector3(46f, 0.06f, gorgeLen + 3.5f);
                outerRim.GetComponent<MeshRenderer>().sharedMaterial = matHill;

                // 2) Derin siyah uçurum yarığı (Y = -0.01 -> net ve kesintisiz!)
                GameObject abyss = GameObject.CreatePrimitive(PrimitiveType.Cube);
                abyss.name = "GorgeAbyss";
                abyss.transform.parent = gorge.transform;
                abyss.transform.SetPositionAndRotation(new Vector3(gorgeCenter.x, -0.01f, gorgeCenter.z), gorgeRot);
                abyss.transform.localScale = new Vector3(44f, 0.06f, gorgeLen - 1.2f);
                abyss.GetComponent<MeshRenderer>().sharedMaterial = matCanyon;

                // 3) Kanyonun ortasından geçen mavi dere şeridi (Y = +0.025)
                GameObject river = GameObject.CreatePrimitive(PrimitiveType.Cube);
                river.name = "GorgeRiver";
                river.transform.parent = gorge.transform;
                river.transform.SetPositionAndRotation(new Vector3(gorgeCenter.x, 0.025f, gorgeCenter.z), gorgeRot);
                river.transform.localScale = new Vector3(44f, 0.04f, 6.5f);
                river.GetComponent<MeshRenderer>().sharedMaterial = matWater;

                // 4) İki kıyıdaki yüksek kanyon uçurum kayaları + taş köprü başı ayakları!
                Vector3[] bankCenters = { gorgeNear, gorgeFar };
                for (int bIdx = 0; bIdx < bankCenters.Length; bIdx++)
                {
                    Vector3 bank = bankCenters[bIdx];
                    // Taş Köprü Başı Platformu (Rayların uçurum kenarındaki sağlam dayanağı)
                    GameObject abut = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    abut.name = $"BridgeAbutment_{bIdx}";
                    abut.transform.parent = gorge.transform;
                    abut.transform.SetPositionAndRotation(new Vector3(bank.x, 0.12f, bank.z), gorgeRot);
                    abut.transform.localScale = new Vector3(4.2f, 0.55f, 2.2f);
                    abut.GetComponent<MeshRenderer>().sharedMaterial = matBridge;

                    // Uçurumun sol ve sağ kıyısını çevreleyen kayalık falezler
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int r = 1; r <= 3; r++)
                        {
                            Vector3 rockPos = bank + perpRight * (side * (4.5f + r * 5.2f));
                            CreateSteppedPyramid(gorge.transform, $"CliffRock_{bIdx}_{side}_{r}", rockPos, 4.6f + r * 0.6f, 2.8f + (r % 2) * 1.4f, matHill);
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
                Vector3 dir = (b - a);
                float segLen = dir.magnitude;
                if (segLen < 0.01f) continue;

                Quaternion rot = Quaternion.LookRotation(dir.normalized);
                Vector3 right = Vector3.Cross(Vector3.up, dir.normalized);

                bool inCanyonGap = isCanyonEdge && tMid >= 0.36f && tMid <= 0.64f;
                Transform targetParent = inCanyonGap ? bridgeParent : edgeRoot.transform;

                // 3D Demir Kafesli Kanyon Köprüsü (Editör tamamlanınca uçurumun üstüne kurulur!)
                if (inCanyonGap)
                {
                    GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    deck.name = "BridgeDeck";
                    deck.transform.parent = bridgeParent;
                    deck.transform.SetPositionAndRotation(new Vector3(mid.x, 0.06f, mid.z), rot);
                    deck.transform.localScale = new Vector3(3.2f, 0.24f, segLen + 0.35f);
                    deck.GetComponent<MeshRenderer>().sharedMaterial = matBridge;

                    // Sağ ve sol demir köprü korkulukları + dikme direkleri!
                    for (int side = -1; side <= 1; side += 2)
                    {
                        GameObject railGuard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        railGuard.name = "BridgeGuardRail";
                        railGuard.transform.parent = bridgeParent;
                        railGuard.transform.SetPositionAndRotation(mid + right * (side * 1.55f) + new Vector3(0f, 0.95f, 0f), rot);
                        railGuard.transform.localScale = new Vector3(0.16f, 0.16f, segLen + 0.30f);
                        railGuard.GetComponent<MeshRenderer>().sharedMaterial = matBridge;

                        if (i % 2 == 0)
                        {
                            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                            post.name = "BridgePost";
                            post.transform.parent = bridgeParent;
                            post.transform.SetPositionAndRotation(mid + right * (side * 1.55f) + new Vector3(0f, 0.50f, 0f), rot);
                            post.transform.localScale = new Vector3(0.18f, 0.95f, 0.18f);
                            post.GetComponent<MeshRenderer>().sharedMaterial = matBridge;
                        }
                    }
                }

                // Sol ve Sağ Çelik Raylar
                float railY = inCanyonGap ? 0.22f : 0.06f;
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    rail.name = side < 0 ? "LeftRail" : "RightRail";
                    rail.transform.parent = targetParent;
                    rail.transform.SetPositionAndRotation(mid + right * (side * 0.5f) + new Vector3(0f, railY, 0f), rot);
                    rail.transform.localScale = new Vector3(0.1f, 0.1f, segLen + 0.18f);
                    rail.GetComponent<MeshRenderer>().sharedMaterial = matSteel;
                }

                // Ahşap Travers (Her adımda 1 travers)
                float tieY = inCanyonGap ? 0.17f : 0.01f;
                GameObject tie = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tie.name = "Sleeper";
                tie.transform.parent = targetParent;
                tie.transform.SetPositionAndRotation(mid + new Vector3(0f, tieY, 0f), rot);
                tie.transform.localScale = new Vector3(1.75f, 0.07f, 0.38f);
                tie.GetComponent<MeshRenderer>().sharedMaterial = matWood;
            }
        }

        private static void BuildCityPlatformAndSign(
            Transform cityRoot, Vector3 cityCenter, string cityTitle, string citySubtitle, Color titleColor,
            Material matStone, Material matWood, Material matRoof, Material matSignBg)
        {
            // 1. AÇIK TAŞ YOLCU PERONU (SteppeTrackNetwork.GetCityPlatformPassengerPos ile birebir eşleşir!)
            GameObject platform = new GameObject("PassengerPlatform");
            platform.transform.parent = cityRoot;
            platform.transform.position = cityCenter + new Vector3(-4.2f, 0f, 0f);

            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "PlatformDeck";
            deck.transform.parent = platform.transform;
            deck.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            deck.transform.localScale = new Vector3(3.8f, 0.5f, 13.5f);
            deck.GetComponent<MeshRenderer>().sharedMaterial = matStone;

            float[] pillarZs = { -5.2f, 0f, 5.2f };
            for (int i = 0; i < pillarZs.Length; i++)
            {
                GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = "CanopyPillar";
                pillar.transform.parent = platform.transform;
                pillar.transform.localPosition = new Vector3(-1.45f, 1.75f, pillarZs[i]);
                pillar.transform.localScale = new Vector3(0.26f, 2.6f, 0.26f);
                pillar.GetComponent<MeshRenderer>().sharedMaterial = matWood;
            }

            GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "CanopyRoof";
            roof.transform.parent = platform.transform;
            roof.transform.localPosition = new Vector3(-1.35f, 3.1f, 0f);
            roof.transform.localScale = new Vector3(1.9f, 0.24f, 14.0f);
            roof.GetComponent<MeshRenderer>().sharedMaterial = matRoof;

            // 2. DEV 3D ŞEHİR TABELASI (İzometrik kameraya tam dönük, uzaktan şıp diye okunur!)
            GameObject signRoot = new GameObject("CitySignboard");
            signRoot.transform.parent = cityRoot;
            signRoot.transform.position = cityCenter + new Vector3(-5.8f, 7.2f, 4.8f);
            signRoot.transform.rotation = Quaternion.Euler(36f, -40f, 0f);

            // Tabela Direği
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = "SignPost";
            post.transform.parent = cityRoot;
            post.transform.position = cityCenter + new Vector3(-5.8f, 3.4f, 4.8f);
            post.transform.localScale = new Vector3(0.32f, 3.4f, 0.32f);
            post.GetComponent<MeshRenderer>().sharedMaterial = matWood;

            // Koyu Arka Levha
            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "SignBacking";
            board.transform.parent = signRoot.transform;
            board.transform.localPosition = new Vector3(0f, 0f, 0.25f);
            board.transform.localScale = new Vector3(11.5f, 3.2f, 0.25f);
            board.GetComponent<MeshRenderer>().sharedMaterial = matSignBg;

            // Büyük 3D Yazı (TextMesh)
            GameObject textObj = new GameObject("SignText");
            textObj.transform.parent = signRoot.transform;
            textObj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            textObj.transform.localRotation = Quaternion.identity;
            TextMesh tm = textObj.AddComponent<TextMesh>();
            tm.text = $"{cityTitle}\n{citySubtitle}";
            tm.fontSize = 64;
            tm.characterSize = 0.17f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = titleColor;
        }

        // ŞEHİR 0: DEĞİRMENKÖY (Yel Değirmeni, Buğday Tarlası, Kırmızı Ahır, Tahıl Silosu)
        private static void BuildCity0Degirmenkoy(
            Transform parent, Material matStone, Material matWood, Material matRoof,
            Material matWall, Material matCityRoof, Material matWheat, Material matSignBg)
        {
            Vector3 c = SteppeTrackNetwork.CityPositions[0];
            GameObject root = new GameObject("City0_Degirmenkoy");
            root.transform.parent = parent;
            BuildCityPlatformAndSign(root.transform, c, "DEĞİRMENKÖY", "[Gıda & Yel Değirmeni]", new Color(1f, 0.90f, 0.40f), matStone, matWood, matRoof, matSignBg);

            // Çok Parçalı Yel Değirmeni Kulesi
            Vector3 millPos = c + new Vector3(-12.5f, 0f, -2f);
            CreateCylinderPart(root.transform, "WindmillBase", millPos + new Vector3(0f, 3.5f, 0f), new Vector3(4.2f, 3.5f, 4.2f), matWall);
            CreateCylinderPart(root.transform, "WindmillTop", millPos + new Vector3(0f, 7.6f, 0f), new Vector3(3.2f, 1.2f, 3.2f), matCityRoof);
            CreateCylinderPart(root.transform, "WindmillCap", millPos + new Vector3(0f, 9.1f, 0f), new Vector3(1.8f, 0.9f, 1.8f), matRoof);
            CreateCylinderPart(root.transform, "WindmillBalcony", millPos + new Vector3(0f, 5.2f, 0f), new Vector3(5.0f, 0.25f, 5.0f), matWood);

            // 4 Büyük Çapraz Değirmen Kanadı
            GameObject hub = CreateCylinderPart(root.transform, "BladeHub", millPos + new Vector3(2.2f, 6.8f, 0f), new Vector3(0.6f, 0.6f, 0.6f), matWood);
            hub.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            float[] angles = { 35f, 125f };
            for (int i = 0; i < angles.Length; i++)
            {
                GameObject sail = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sail.name = "WindmillSail";
                sail.transform.parent = root.transform;
                sail.transform.position = millPos + new Vector3(2.55f, 6.8f, 0f);
                sail.transform.rotation = Quaternion.Euler(angles[i], 0f, 0f);
                sail.transform.localScale = new Vector3(0.22f, 8.8f, 1.15f);
                sail.GetComponent<MeshRenderer>().sharedMaterial = matWood;
            }

            // Altın Buğday Tarlası + Kırmızı Ahır + Tahıl Silosu
            GameObject field = GameObject.CreatePrimitive(PrimitiveType.Cube);
            field.name = "WheatField";
            field.transform.parent = root.transform;
            field.transform.position = c + new Vector3(-14f, 0.12f, -12.5f);
            field.transform.localScale = new Vector3(12f, 0.35f, 9f);
            field.GetComponent<MeshRenderer>().sharedMaterial = matWheat;

            CreateCityBuilding(root.transform, "RedBarn", c + new Vector3(-14f, 0f, 9f), new Vector3(5.5f, 4.2f, 8.0f), matRoof, matWood);
            CreateCylinderPart(root.transform, "GrainSilo", c + new Vector3(-10f, 3.2f, 11f), new Vector3(3.0f, 3.2f, 3.0f), matStone);
        }

        // ŞEHİR 1: DEMİRKAYA (Dökümhane, İkiz Bacalar, Maden Kulesi, Demir Cevheri Tepeleri)
        private static void BuildCity1Demirkaya(
            Transform parent, Material matStone, Material matWood, Material matRoof,
            Material matWall, Material matBridge, Material matCoal, Material matBandit, Material matSignBg)
        {
            Vector3 c = SteppeTrackNetwork.CityPositions[1];
            GameObject root = new GameObject("City1_Demirkaya");
            root.transform.parent = parent;
            BuildCityPlatformAndSign(root.transform, c, "DEMİRKAYA", "[Demir & Dökümhane]", new Color(1f, 0.62f, 0.38f), matStone, matWood, matRoof, matSignBg);

            // Büyük Sanayi Dökümhanesi + Çatı Kirişi
            CreateCityBuilding(root.transform, "SmelterMain", c + new Vector3(-13.5f, 0f, 1f), new Vector3(7.5f, 5.2f, 11f), matWall, matBridge);
            CreateCityBuilding(root.transform, "SmelterVent", c + new Vector3(-13.5f, 5.2f, 1f), new Vector3(3.0f, 1.6f, 8.5f), matCoal, matBridge);

            // İkiz Yüksek Dökümhane Bacaları
            CreateCylinderPart(root.transform, "Chimney1", c + new Vector3(-16.5f, 6.2f, 7.5f), new Vector3(1.8f, 6.2f, 1.8f), matBridge);
            CreateCylinderPart(root.transform, "Chimney2", c + new Vector3(-12.5f, 5.5f, 8.8f), new Vector3(1.5f, 5.5f, 1.5f), matBridge);
            CreateCylinderPart(root.transform, "ChimneyRim1", c + new Vector3(-16.5f, 12.2f, 7.5f), new Vector3(2.2f, 0.4f, 2.2f), matCoal);

            // Maden Kuyusu Kulesi (Headframe) + Demir Cevheri Yığınları
            CreateCityBuilding(root.transform, "MineHeadframe", c + new Vector3(-13f, 0f, -9.5f), new Vector3(4.2f, 8.5f, 4.2f), matWood, matBandit);
            CreateOreMound(root.transform, "IronOreMound1", c + new Vector3(-19f, 0f, -6f), 4.5f, matCoal);
            CreateOreMound(root.transform, "IronOreMound2", c + new Vector3(-19f, 0f, -12f), 3.6f, matBridge);
        }

        // ŞEHİR 2: TUZOVASI (Beyaz Tuz Piramitleri, Turkuaz Tuz Havuzları, Tuz Ambarı)
        private static void BuildCity2Tuzovasi(
            Transform parent, Material matStone, Material matWood, Material matRoof,
            Material matSalt, Material matSaltPool, Material matCityRoof, Material matSignBg)
        {
            Vector3 c = SteppeTrackNetwork.CityPositions[2];
            GameObject root = new GameObject("City2_Tuzovasi");
            root.transform.parent = parent;
            BuildCityPlatformAndSign(root.transform, c, "TUZOVASI", "[Tuz Havuzları & Depo]", new Color(0.75f, 0.96f, 1f), matSalt, matWood, matCityRoof, matSignBg);

            // 3 Basamaklı Parlak Beyaz Tuz Piramidi
            CreateSteppedPyramid(root.transform, "SaltPyramid_Big", c + new Vector3(-10f, 0f, -14f), 7.0f, 5.4f, matSalt);
            CreateSteppedPyramid(root.transform, "SaltPyramid_Mid", c + new Vector3(-1f, 0f, -17f), 5.5f, 4.2f, matSalt);
            CreateSteppedPyramid(root.transform, "SaltPyramid_Small", c + new Vector3(7f, 0f, -15f), 4.6f, 3.4f, matSalt);

            // Turkuaz Tuz Buharlaştırma Havuzları + Ahşap Yürüyüş Köprüsü
            for (int p = 0; p < 2; p++)
            {
                GameObject pool = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pool.name = "SaltEvaporationPool";
                pool.transform.parent = root.transform;
                pool.transform.position = c + new Vector3(-13f + (p * 11f), 0.08f, -24f);
                pool.transform.localScale = new Vector3(9.0f, 0.25f, 7.0f);
                pool.GetComponent<MeshRenderer>().sharedMaterial = matSaltPool;
            }

            // Tuz Ambarı
            CreateCityBuilding(root.transform, "SaltWarehouse", c + new Vector3(10f, 0f, -9f), new Vector3(6.5f, 3.8f, 8.5f), matSalt, matCityRoof);
        }

        // ŞEHİR 3: İPEKHAN (Surlu Kervansaray, 4 Köşe Kule, Dev Altın Kubbe, İpek Çadırları)
        private static void BuildCity3Ipekhan(
            Transform parent, Material matStone, Material matWood, Material matRoof,
            Material matWall, Material matSilk, Material matBandit, Material matSignBg)
        {
            Vector3 c = SteppeTrackNetwork.CityPositions[3];
            GameObject root = new GameObject("City3_Ipekhan");
            root.transform.parent = parent;
            BuildCityPlatformAndSign(root.transform, c, "İPEKHAN", "[Altın Kubbeli Kervansaray]", new Color(1f, 0.84f, 0.30f), matStone, matWood, matSilk, matSignBg);

            // Büyük Kervansaray Ana Gövdesi + 4 Köşe Kulesi + Dev Altın Kubbe
            Vector3 hanCenter = c + new Vector3(14f, 0f, 0f);
            CreateCityBuilding(root.transform, "CaravanseraiHall", hanCenter, new Vector3(12f, 4.6f, 14f), matWall, matSilk);

            // Dev Altın Kubbe (Kasnak + Küre Kubbe + Alem)
            CreateCylinderPart(root.transform, "DomeDrum", hanCenter + new Vector3(0f, 5.4f, 0f), new Vector3(6.4f, 1.0f, 6.4f), matWall);
            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "GoldenDome";
            dome.transform.parent = root.transform;
            dome.transform.position = hanCenter + new Vector3(0f, 6.8f, 0f);
            dome.transform.localScale = new Vector3(6.2f, 4.8f, 6.2f);
            dome.GetComponent<MeshRenderer>().sharedMaterial = matSilk;
            CreateCylinderPart(root.transform, "DomeSpire", hanCenter + new Vector3(0f, 9.8f, 0f), new Vector3(0.35f, 1.2f, 0.35f), matSilk);

            // 4 Köşe Burç Kulesi
            float[] ox = { -6.2f, 6.2f };
            float[] oz = { -7.2f, 7.2f };
            foreach (float x in ox)
            {
                foreach (float z in oz)
                {
                    CreateCylinderPart(root.transform, "CornerTurret", hanCenter + new Vector3(x, 3.6f, z), new Vector3(2.4f, 3.6f, 2.4f), matWall);
                    CreateCylinderPart(root.transform, "TurretCap", hanCenter + new Vector3(x, 7.4f, z), new Vector3(2.8f, 0.45f, 2.8f), matSilk);
                }
            }

            // Renkli İpek Pazar Tenteleri
            CreateCityBuilding(root.transform, "SilkTent1", hanCenter + new Vector3(-9f, 0f, -8f), new Vector3(3.6f, 2.4f, 4.0f), matBandit, matSilk);
            CreateCityBuilding(root.transform, "SilkTent2", hanCenter + new Vector3(-9f, 0f, 8f), new Vector3(3.6f, 2.4f, 4.0f), matSilk, matBandit);
        }

        // ŞEHİR 4: KÖMÜRTEPE (3 Dev Siyah Kömür Silosu, Havai Konveyör Köprüsü, Kömür Dağı, Gözetleme Kulesi)
        private static void BuildCity4Komurtepe(
            Transform parent, Material matStone, Material matWood, Material matRoof,
            Material matCoal, Material matBridge, Material matSteel, Material matBandit, Material matSignBg)
        {
            Vector3 c = SteppeTrackNetwork.CityPositions[4];
            GameObject root = new GameObject("City4_Komurtepe");
            root.transform.parent = parent;
            BuildCityPlatformAndSign(root.transform, c, "KÖMÜRTEPE", "[Kömür Siloları & Sanayi]", new Color(0.86f, 0.88f, 0.94f), matCoal, matWood, matBandit, matSignBg);

            // 3 Dev Siyah Silo + Üstlerinden Geçen Çelik Konveyör Köprüsü
            Vector3 basePos = c + new Vector3(0f, 0f, 14f);
            for (int s = -1; s <= 1; s++)
            {
                CreateCylinderPart(root.transform, "CoalSilo", basePos + new Vector3(s * 5.2f, 4.6f, 0f), new Vector3(4.0f, 4.6f, 4.0f), matCoal);
                CreateCylinderPart(root.transform, "SiloRing", basePos + new Vector3(s * 5.2f, 9.2f, 0f), new Vector3(4.3f, 0.35f, 4.3f), matSteel);
            }

            GameObject conveyor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            conveyor.name = "OverheadConveyor";
            conveyor.transform.parent = root.transform;
            conveyor.transform.position = basePos + new Vector3(0f, 10.2f, 0f);
            conveyor.transform.localScale = new Vector3(17.5f, 1.2f, 2.2f);
            conveyor.GetComponent<MeshRenderer>().sharedMaterial = matBridge;

            // Kırmızı Tepeli Sanayi Gözetleme Kulesi + Kömür Yığını
            CreateCityBuilding(root.transform, "CoalWatchTower", basePos + new Vector3(-11.5f, 0f, -2f), new Vector3(3.6f, 9.5f, 3.6f), matCoal, matBandit);
            CreateSteppedPyramid(root.transform, "BlackCoalHeap", basePos + new Vector3(11.5f, 0f, -2f), 7.5f, 4.8f, matCoal);
        }

        private static void BuildSteppeEnvironment(Transform parent, Material matHill, Material matWood, Material matPine, Material matCoal)
        {
            GameObject env = new GameObject("SteppeEnvironment");
            env.transform.parent = parent;

            // Haritanın çevresini saran Low-Poly Bozkır Tepeleri (950x880m geniş bozkır manzarası!)
            Vector3[] hillSpots =
            {
                new Vector3(-395f, 0f, -340f), new Vector3(-415f, 0f,  40f),  new Vector3(-380f, 0f, 380f),
                new Vector3( -50f, 0f,  415f), new Vector3( 345f, 0f, 415f),  new Vector3( 455f, 0f, 110f),
                new Vector3( 430f, 0f, -270f), new Vector3( 160f, 0f, -400f), new Vector3(-160f, 0f, -400f),
                new Vector3(  10f, 0f,   35f), new Vector3(-110f, 0f,  -60f), new Vector3( 140f, 0f,  80f),
                new Vector3( -55f, 0f,  175f), new Vector3( 210f, 0f, -155f)
            };
            float[] hillSizes = { 62f, 54f, 65f, 58f, 60f, 62f, 58f, 54f, 58f, 30f, 26f, 28f, 26f, 28f };

            for (int i = 0; i < hillSpots.Length; i++)
            {
                CreateSteppedPyramid(env.transform, $"SteppeHill_{i}", hillSpots[i], hillSizes[i], hillSizes[i] * 0.42f, matHill);
            }

            // Bozkır Çam Ağaçları (Uzun yollarda hız ve yolculuk hissi verir!)
            Vector3[] treeSpots =
            {
                new Vector3(-315f, 0f, -90f),  new Vector3(-335f, 0f,  90f),  new Vector3(-110f, 0f, -310f),
                new Vector3( 165f, 0f, -300f), new Vector3( 360f, 0f, -145f), new Vector3( 350f, 0f,  145f),
                new Vector3(  35f, 0f,  335f), new Vector3(-290f, 0f,  300f), new Vector3( -30f, 0f,  -45f),
                new Vector3(  90f, 0f,   80f), new Vector3( -65f, 0f,   80f), new Vector3( 135f, 0f,  -65f),
                new Vector3(-155f, 0f, -110f), new Vector3( 195f, 0f, -135f), new Vector3(  55f, 0f,  215f),
                new Vector3(-190f, 0f,   45f), new Vector3( 250f, 0f,  105f), new Vector3( -95f, 0f, -210f)
            };

            for (int i = 0; i < treeSpots.Length; i++)
            {
                Vector3 p = treeSpots[i];
                CreateCylinderPart(env.transform, $"TreeTrunk_{i}", p + new Vector3(0f, 1.1f, 0f), new Vector3(0.45f, 1.1f, 0.45f), matWood);
                CreateSteppedPyramid(env.transform, $"TreeCrown_{i}", p + new Vector3(0f, 2.0f, 0f), 3.0f, 4.2f, matPine);
            }
        }

        private static GameObject CreateCylinderPart(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            c.name = name;
            c.transform.parent = parent;
            c.transform.position = pos;
            c.transform.localScale = scale;
            c.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return c;
        }

        private static void CreateSteppedPyramid(Transform parent, string name, Vector3 basePos, float width, float height, Material mat)
        {
            const int tiers = 3;
            float tierH = height / tiers;
            for (int t = 0; t < tiers; t++)
            {
                float frac = 1f - (t * 0.28f);
                GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = $"{name}_T{t}";
                box.transform.parent = parent;
                box.transform.position = basePos + new Vector3(0f, (t + 0.5f) * tierH, 0f);
                box.transform.localScale = new Vector3(width * frac, tierH + 0.05f, width * frac);
                box.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }

        private static void CreateOreMound(Transform parent, string name, Vector3 basePos, float radius, Material mat)
        {
            GameObject m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            m.name = name;
            m.transform.parent = parent;
            m.transform.position = basePos + new Vector3(0f, radius * 0.25f, 0f);
            m.transform.localScale = new Vector3(radius * 1.4f, radius * 0.75f, radius * 1.2f);
            m.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreatePlatformDeck(Transform parent, Vector3 localPos, Material mat)
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            deck.name = "CityPlatform";
            deck.transform.parent = parent;
            deck.transform.localPosition = localPos;
            deck.transform.localScale = new Vector3(3.6f, 0.5f, 14f);
            deck.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        // 3D HAYDUT AT ARABASI (Önde koşan bozkır atı, ahşap oklar, büyük tekerlekli kırmızı tenteli araba + bayrak!)
        private static GameObject CreateBanditBuggyModel(string name, Material redMat, Material woodMat, Material horseMat, Material darkMat)
        {
            GameObject root = new GameObject(name);

            // Fareyle kolayca tıklanabilmesi için tüm at + arabayı kapsayan geniş BoxCollider (RaycastNonAlloc!)
            BoxCollider col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.1f, 0.4f);
            col.size = new Vector3(2.6f, 2.6f, 5.2f);

            // === 1. AHŞAP AT ARABASI (ARKA BÖLÜM: Z = -1.6 .. +0.4) ===
            GameObject cartBed = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cartBed.name = "CartFloor";
            cartBed.transform.parent = root.transform;
            cartBed.transform.localPosition = new Vector3(0f, 0.52f, -0.7f);
            cartBed.transform.localScale = new Vector3(1.55f, 0.22f, 2.3f);
            cartBed.GetComponent<MeshRenderer>().sharedMaterial = woodMat;

            // Ahşap Yan Korkuluklar & Sürücü Oturağı
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject sideWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sideWall.name = "CartSide";
                sideWall.transform.parent = root.transform;
                sideWall.transform.localPosition = new Vector3(side * 0.72f, 0.90f, -0.7f);
                sideWall.transform.localScale = new Vector3(0.12f, 0.58f, 2.25f);
                sideWall.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
            }

            // Kırmızı Kavisli Haydut Tentesi (Klasik Vahşi Batı / Bozkır At Arabası görünümü!)
            GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            canopy.name = "RaiderCanopy";
            canopy.transform.parent = root.transform;
            canopy.transform.localPosition = new Vector3(0f, 1.48f, -0.95f);
            canopy.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            canopy.transform.localScale = new Vector3(1.50f, 0.85f, 0.95f);
            canopy.GetComponent<MeshRenderer>().sharedMaterial = redMat;

            // Arka Tarafta Kırmızı Haydut Bayrağı
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "FlagPole";
            pole.transform.parent = root.transform;
            pole.transform.localPosition = new Vector3(0f, 2.15f, -1.75f);
            pole.transform.localScale = new Vector3(0.08f, 1.0f, 0.08f);
            pole.GetComponent<MeshRenderer>().sharedMaterial = darkMat;

            GameObject flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
            flag.name = "RedFlag";
            flag.transform.parent = root.transform;
            flag.transform.localPosition = new Vector3(0f, 2.85f, -2.15f);
            flag.transform.localScale = new Vector3(0.08f, 0.55f, 0.95f);
            flag.GetComponent<MeshRenderer>().sharedMaterial = redMat;

            // 4 Büyük Ahşap At Arabası Tekerleği (Arka tekerlekler daha büyük!)
            float[] wheelZs = { -1.45f, 0.05f };
            float[] wheelSizes = { 0.95f, 0.75f };
            for (int wi = 0; wi < 2; wi++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.name = "WagonWheel";
                    wheel.transform.parent = root.transform;
                    wheel.transform.localPosition = new Vector3(side * 0.86f, wheelSizes[wi] * 0.42f, wheelZs[wi]);
                    wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    wheel.transform.localScale = new Vector3(wheelSizes[wi], 0.12f, wheelSizes[wi]);
                    wheel.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
                }
            }

            // 2 Ahşap Çeki Oku (Arabayı önündeki ata bağlar!)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shaft.name = "HitchShaft";
                shaft.transform.parent = root.transform;
                shaft.transform.localPosition = new Vector3(side * 0.42f, 0.65f, 1.05f);
                shaft.transform.localScale = new Vector3(0.08f, 0.08f, 1.55f);
                shaft.GetComponent<MeshRenderer>().sharedMaterial = woodMat;
            }

            // === 2. KOŞAN BOZKIR ATI (ÖN BÖLÜM: Z = +1.3 .. +2.9) ===
            // At Gövdesi
            GameObject horseBody = GameObject.CreatePrimitive(PrimitiveType.Cube);
            horseBody.name = "HorseBody";
            horseBody.transform.parent = root.transform;
            horseBody.transform.localPosition = new Vector3(0f, 0.92f, 1.95f);
            horseBody.transform.localScale = new Vector3(0.62f, 0.60f, 1.45f);
            horseBody.GetComponent<MeshRenderer>().sharedMaterial = horseMat;

            // At Boynu & Başı
            GameObject horseNeck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            horseNeck.name = "HorseNeck";
            horseNeck.transform.parent = root.transform;
            horseNeck.transform.localPosition = new Vector3(0f, 1.38f, 2.58f);
            horseNeck.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            horseNeck.transform.localScale = new Vector3(0.36f, 0.68f, 0.38f);
            horseNeck.GetComponent<MeshRenderer>().sharedMaterial = horseMat;

            GameObject horseHead = GameObject.CreatePrimitive(PrimitiveType.Cube);
            horseHead.name = "HorseHead";
            horseHead.transform.parent = root.transform;
            horseHead.transform.localPosition = new Vector3(0f, 1.62f, 2.92f);
            horseHead.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
            horseHead.transform.localScale = new Vector3(0.32f, 0.30f, 0.62f);
            horseHead.GetComponent<MeshRenderer>().sharedMaterial = horseMat;

            // Koyu Yele & Kuyruk
            GameObject mane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mane.name = "HorseMane";
            mane.transform.parent = root.transform;
            mane.transform.localPosition = new Vector3(0f, 1.48f, 2.40f);
            mane.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            mane.transform.localScale = new Vector3(0.14f, 0.58f, 0.16f);
            mane.GetComponent<MeshRenderer>().sharedMaterial = darkMat;

            GameObject tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tail.name = "HorseTail";
            tail.transform.parent = root.transform;
            tail.transform.localPosition = new Vector3(0f, 0.85f, 1.18f);
            tail.transform.localRotation = Quaternion.Euler(-25f, 0f, 0f);
            tail.transform.localScale = new Vector3(0.14f, 0.62f, 0.14f);
            tail.GetComponent<MeshRenderer>().sharedMaterial = darkMat;

            // 4 At Bacağı
            float[] legZs = { 1.42f, 2.45f };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int li = 0; li < 2; li++)
                {
                    GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    leg.name = "HorseLeg";
                    leg.transform.parent = root.transform;
                    leg.transform.localPosition = new Vector3(side * 0.22f, 0.36f, legZs[li]);
                    leg.transform.localScale = new Vector3(0.15f, 0.72f, 0.16f);
                    leg.GetComponent<MeshRenderer>().sharedMaterial = darkMat;
                }
            }

            return root;
        }

        private static void CleanupPastZ(Transform parent, float maxZ)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.position.z > maxZ)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static void CreateRailSegment(Transform parent, string name, float x, float centerZ, float length, Material mat)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = name;
            rail.transform.parent = parent;
            rail.transform.position = new Vector3(x, 0.05f, centerZ);
            rail.transform.localScale = new Vector3(0.08f, 0.1f, length);
            rail.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static void CreateCityBuilding(Transform parent, string name, Vector3 localPos, Vector3 size, Material wallMat, Material roofMat)
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = name;
            b.transform.parent = parent;
            b.transform.localPosition = new Vector3(localPos.x, localPos.y + size.y * 0.5f, localPos.z);
            b.transform.localScale = size;
            b.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            GameObject r = GameObject.CreatePrimitive(PrimitiveType.Cube);
            r.name = name + "_Roof";
            r.transform.parent = parent;
            r.transform.localPosition = new Vector3(localPos.x, localPos.y + size.y + 0.25f, localPos.z);
            r.transform.localScale = new Vector3(size.x + 0.4f, 0.5f, size.z + 0.4f);
            r.GetComponent<MeshRenderer>().sharedMaterial = roofMat;
        }

        private static GameObject CreatePassengerWagonModel(string name, Material bodyMat, Material frameMat, Material wheelMat, Material windowMat)
        {
            GameObject wagon = CreateWagonModel(name, bodyMat, frameMat, wheelMat, isArmored: false);

            // Yan pencereler (Yolcu vagonu olduğu ilk bakışta belli olsun)
            GameObject windows = GameObject.CreatePrimitive(PrimitiveType.Cube);
            windows.name = "Windows";
            windows.transform.parent = wagon.transform;
            windows.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            windows.transform.localScale = new Vector3(1.26f, 0.35f, 2.5f);
            windows.GetComponent<MeshRenderer>().sharedMaterial = windowMat;

            return wagon;
        }

        private static GameObject CreatePassengerModel(string name, Material coatMat, Material headMat)
        {
            GameObject passenger = new GameObject(name);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.transform.parent = passenger.transform;
            body.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            body.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            body.GetComponent<MeshRenderer>().sharedMaterial = coatMat;

            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.parent = passenger.transform;
            head.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            head.transform.localScale = new Vector3(0.38f, 0.38f, 0.38f);
            head.GetComponent<MeshRenderer>().sharedMaterial = headMat;

            return passenger;
        }

        private static GameObject CreateWagonModel(string name, Material bodyMat, Material frameMat, Material wheelMat, bool isArmored)
        {
            GameObject wagon = new GameObject(name);
            wagon.AddComponent<WagonView>();

            // Alt Şasi
            GameObject chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassis.name = "Chassis";
            chassis.transform.parent = wagon.transform;
            chassis.transform.localPosition = new Vector3(0, 0.15f, 0);
            chassis.transform.localScale = new Vector3(1.25f, 0.25f, 3.2f);
            chassis.GetComponent<MeshRenderer>().sharedMaterial = frameMat;

            // Vagon Ana Gövdesi (Kasa)
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.parent = wagon.transform;
            body.transform.localPosition = new Vector3(0, 0.75f, 0);
            body.transform.localScale = isArmored ? new Vector3(1.35f, 1.1f, 3.1f) : new Vector3(1.2f, 0.95f, 3.0f);
            body.GetComponent<MeshRenderer>().sharedMaterial = bodyMat;

            // Zırh Plakaları + Üstünde Döner Top Namlusu (Slayt 12: Bandit aiming!)
            if (isArmored)
            {
                GameObject shield = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shield.name = "ArmorPlate";
                shield.transform.parent = wagon.transform;
                shield.transform.localPosition = new Vector3(0, 1.35f, 0);
                shield.transform.localScale = new Vector3(1.1f, 0.2f, 2.8f);
                shield.GetComponent<MeshRenderer>().sharedMaterial = frameMat;

                GameObject turretBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                turretBase.name = "CannonTurret";
                turretBase.transform.parent = wagon.transform;
                turretBase.transform.localPosition = new Vector3(0, 1.6f, 0);
                turretBase.transform.localScale = new Vector3(0.65f, 0.25f, 0.65f);
                turretBase.GetComponent<MeshRenderer>().sharedMaterial = frameMat;

                GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                barrel.name = "CannonBarrel";
                barrel.transform.parent = turretBase.transform;
                barrel.transform.localPosition = new Vector3(0.85f, 0.1f, 0);
                barrel.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                barrel.transform.localScale = new Vector3(0.22f, 0.9f, 0.22f);
                barrel.GetComponent<MeshRenderer>().sharedMaterial = wheelMat;
            }

            // Tekerlekler (4 adet)
            float[] zOffsets = { -0.9f, 0.9f };
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float z in zOffsets)
                {
                    GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.name = "Wheel";
                    wheel.transform.parent = wagon.transform;
                    wheel.transform.localPosition = new Vector3(side * 0.65f, -0.05f, z);
                    wheel.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                    wheel.transform.localScale = new Vector3(0.5f, 0.08f, 0.5f);
                    wheel.GetComponent<MeshRenderer>().sharedMaterial = wheelMat;
                }
            }

            return wagon;
        }

        private static void CreateWagonDefinitionAsset(string path, string displayName, WagonKind kind, float mass, int cap, GameObject prefab)
        {
            WagonDefinition asset = AssetDatabase.LoadAssetAtPath<WagonDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WagonDefinition>();
                SerializedObject so = new SerializedObject(asset);
                so.FindProperty("displayName").stringValue = displayName;
                so.FindProperty("kind").enumValueIndex = (int)kind;
                so.FindProperty("mass").floatValue = mass;
                so.FindProperty("capacity").intValue = cap;
                so.FindProperty("prefab").objectReferenceValue = prefab;
                so.ApplyModifiedProperties();

                AssetDatabase.CreateAsset(asset, path);
            }
        }

        private static void ExtendTrackAndAddPoles(Material matSteel, Material matWood)
        {
            GameObject trackRoot = GameObject.Find("RailTrack");
            if (trackRoot == null) return;

            // Zemin ve rayları 400 metreye kadar uzat
            Transform ground = trackRoot.transform.Find("Ground");
            if (ground != null)
            {
                ground.position = new Vector3(0, -0.1f, 150f);
                ground.localScale = new Vector3(6f, 1f, 40f);
            }

            Transform leftRail = trackRoot.transform.Find("LeftRail");
            Transform rightRail = trackRoot.transform.Find("RightRail");
            if (leftRail != null)
            {
                leftRail.position = new Vector3(-0.5f, 0.05f, 150f);
                leftRail.localScale = new Vector3(0.08f, 0.1f, 350f);
            }
            if (rightRail != null)
            {
                rightRail.position = new Vector3(0.5f, 0.05f, 150f);
                rightRail.localScale = new Vector3(0.08f, 0.1f, 350f);
            }

            // Ray traversleri
            Transform tiesGroup = trackRoot.transform.Find("Sleepers");
            if (tiesGroup != null)
            {
                for (float z = 100f; z < 320f; z += 1.2f)
                {
                    GameObject tie = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    tie.name = "Sleeper";
                    tie.transform.parent = tiesGroup;
                    tie.transform.position = new Vector3(0, 0f, z);
                    tie.transform.localScale = new Vector3(1.6f, 0.06f, 0.35f);
                    tie.GetComponent<MeshRenderer>().sharedMaterial = matWood;
                }
            }

            // Telgraf Direkleri (Slayt 4: Yol kenarında hareket hissini güçlendirir)
            Transform existingPoles = trackRoot.transform.Find("TelegraphPoles");
            if (existingPoles != null) Object.DestroyImmediate(existingPoles.gameObject);

            GameObject polesGroup = new GameObject("TelegraphPoles");
            polesGroup.transform.parent = trackRoot.transform;

            for (float z = -20f; z < 320f; z += 15f)
            {
                GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "Pole";
                pole.transform.parent = polesGroup.transform;
                pole.transform.position = new Vector3(-2.8f, 2.0f, z);
                pole.transform.localScale = new Vector3(0.18f, 2.0f, 0.18f);
                pole.GetComponent<MeshRenderer>().sharedMaterial = matWood;

                // Direğin üst çapraz çubuğu
                GameObject cross = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cross.name = "CrossArm";
                cross.transform.parent = pole.transform;
                cross.transform.localPosition = new Vector3(0, 0.85f, 0);
                cross.transform.localScale = new Vector3(4f, 0.12f, 0.3f);
                cross.GetComponent<MeshRenderer>().sharedMaterial = matWood;
            }
        }

        private static Material CreateOrGetMaterial(string path, Shader shader, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { color = color };
                AssetDatabase.CreateAsset(mat, path);
            }
            return mat;
        }
    }
}
