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

            // Hedef Şehir: KANYON ŞEHRİ (Z = 110m, rayın sol tarafında kameraya açık!)
            GameObject cityGroup = new GameObject("City_KanyonSehri");
            cityGroup.transform.parent = canyonRoot.transform;
            cityGroup.transform.position = new Vector3(-4.5f, 0f, 112f);

            // Şehir Binaları (3 basit low-poly bina)
            CreateCityBuilding(cityGroup.transform, "TownHall", new Vector3(-1f, 0f, 0f), new Vector3(4f, 4.5f, 6f), matCityWall, matCityRoof);
            CreateCityBuilding(cityGroup.transform, "MarketHouse", new Vector3(-2f, 0f, -7f), new Vector3(3.5f, 3.2f, 4.5f), matCityWall, matCityRoof);
            CreateCityBuilding(cityGroup.transform, "Tower", new Vector3(-2.5f, 0f, 6.5f), new Vector3(2.8f, 6f, 2.8f), matCityWall, matCityRoof);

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
            b.transform.localPosition = new Vector3(localPos.x, size.y * 0.5f, localPos.z);
            b.transform.localScale = size;
            b.GetComponent<MeshRenderer>().sharedMaterial = wallMat;

            GameObject r = GameObject.CreatePrimitive(PrimitiveType.Cube);
            r.name = name + "_Roof";
            r.transform.parent = parent;
            r.transform.localPosition = new Vector3(localPos.x, size.y + 0.25f, localPos.z);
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

            // Zırh Plakaları
            if (isArmored)
            {
                GameObject shield = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shield.name = "ArmorPlate";
                shield.transform.parent = wagon.transform;
                shield.transform.localPosition = new Vector3(0, 1.35f, 0);
                shield.transform.localScale = new Vector3(1.1f, 0.2f, 2.8f);
                shield.GetComponent<MeshRenderer>().sharedMaterial = frameMat;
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
