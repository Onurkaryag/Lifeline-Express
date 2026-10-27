using System.IO;
using UnityEditor;
using UnityEngine;
using IronCaravan.Runtime;

namespace IronCaravan.Editor
{
    public static class SceneSetupHelper
    {
        [MenuItem("Tools/Iron Caravan/Setup Sprint 1 Scene (Locomotive & Track)")]
        public static void SetupSprint1Scene()
        {
            // 1. Klasör yollarını hazırla
            string matFolder = "Assets/_Project/Art/Materials";
            string prefabFolder = "Assets/_Project/Prefabs";
            if (!Directory.Exists(matFolder)) Directory.CreateDirectory(matFolder);
            if (!Directory.Exists(prefabFolder)) Directory.CreateDirectory(prefabFolder);

            // 2. Basit URP Materyallerini oluştur
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material matBlack = CreateOrGetMaterial(matFolder + "/Mat_Locomotive_Black.mat", shader, new Color(0.12f, 0.12f, 0.14f));
            Material matOrange = CreateOrGetMaterial(matFolder + "/Mat_Cabin_Orange.mat", shader, new Color(0.92f, 0.55f, 0.22f)); // Slayt 1'deki turuncu tren
            Material matSteel = CreateOrGetMaterial(matFolder + "/Mat_Rail_Steel.mat", shader, new Color(0.7f, 0.72f, 0.75f));
            Material matWood = CreateOrGetMaterial(matFolder + "/Mat_Wood_Tie.mat", shader, new Color(0.35f, 0.22f, 0.14f));
            Material matGround = CreateOrGetMaterial(matFolder + "/Mat_Ground.mat", shader, new Color(0.48f, 0.44f, 0.38f)); // Bozkır zemini

            AssetDatabase.SaveAssets();

            // 3. Sahneyi temiz bir şekilde hazırla
            GameObject existingTrack = GameObject.Find("RailTrack");
            if (existingTrack != null) Object.DestroyImmediate(existingTrack);

            GameObject existingLoco = GameObject.Find("Black Devotion");
            if (existingLoco != null) Object.DestroyImmediate(existingLoco);

            // 4. Rayları Oluştur (100 metre uzunluğunda düz hat)
            GameObject trackRoot = new GameObject("RailTrack");
            
            // Zemin
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.parent = trackRoot.transform;
            ground.transform.position = new Vector3(0, -0.1f, 40f);
            ground.transform.localScale = new Vector3(4f, 1f, 12f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = matGround;

            // Sol ve Sağ Raylar
            float railGauge = 1.0f; // Ray aralığı
            float trackLength = 120f;
            
            GameObject leftRail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftRail.name = "LeftRail";
            leftRail.transform.parent = trackRoot.transform;
            leftRail.transform.position = new Vector3(-railGauge / 2f, 0.05f, trackLength / 2f - 20f);
            leftRail.transform.localScale = new Vector3(0.08f, 0.1f, trackLength);
            leftRail.GetComponent<MeshRenderer>().sharedMaterial = matSteel;

            GameObject rightRail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightRail.name = "RightRail";
            rightRail.transform.parent = trackRoot.transform;
            rightRail.transform.position = new Vector3(railGauge / 2f, 0.05f, trackLength / 2f - 20f);
            rightRail.transform.localScale = new Vector3(0.08f, 0.1f, trackLength);
            rightRail.GetComponent<MeshRenderer>().sharedMaterial = matSteel;

            // Ahşap Traversler (Her 1.2 metrede bir)
            GameObject tiesGroup = new GameObject("Sleepers");
            tiesGroup.transform.parent = trackRoot.transform;
            for (float z = -20f; z < trackLength - 20f; z += 1.2f)
            {
                GameObject tie = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tie.name = "Sleeper";
                tie.transform.parent = tiesGroup.transform;
                tie.transform.position = new Vector3(0, 0f, z);
                tie.transform.localScale = new Vector3(1.6f, 0.06f, 0.35f);
                tie.GetComponent<MeshRenderer>().sharedMaterial = matWood;
            }

            // 5. Lokomotifi Oluştur ("Black Devotion" - Slayt 1 ve Slayt 8)
            GameObject loco = new GameObject("Black Devotion");
            loco.transform.position = new Vector3(0, 0.5f, 0);

            // Bileşenler (Slayt 8: Rigidbody + LocomotiveController)
            Rigidbody rb = loco.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            loco.AddComponent<LocomotiveController>();

            // Ana Şasi (Gövde)
            GameObject chassis = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chassis.name = "Chassis";
            chassis.transform.parent = loco.transform;
            chassis.transform.localPosition = new Vector3(0, 0.15f, 0);
            chassis.transform.localScale = new Vector3(1.3f, 0.3f, 3.6f);
            chassis.GetComponent<MeshRenderer>().sharedMaterial = matBlack;

            // Kazan (Boiler - Ön Bölüm)
            GameObject boiler = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            boiler.name = "Boiler";
            boiler.transform.parent = loco.transform;
            boiler.transform.localPosition = new Vector3(0, 0.65f, 0.5f);
            boiler.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            boiler.transform.localScale = new Vector3(1.1f, 1.2f, 1.1f);
            boiler.GetComponent<MeshRenderer>().sharedMaterial = matBlack;

            // Sürücü Kabini (Kabin - Arka Bölüm - Slayt 1'deki turuncu ton)
            GameObject cabin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cabin.name = "Cabin";
            cabin.transform.parent = loco.transform;
            cabin.transform.localPosition = new Vector3(0, 0.85f, -1.1f);
            cabin.transform.localScale = new Vector3(1.28f, 1.3f, 1.3f);
            cabin.GetComponent<MeshRenderer>().sharedMaterial = matOrange;

            // Baca (Chimney)
            GameObject chimney = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            chimney.name = "Chimney";
            chimney.transform.parent = loco.transform;
            chimney.transform.localPosition = new Vector3(0, 1.35f, 1.2f);
            chimney.transform.localScale = new Vector3(0.3f, 0.4f, 0.3f);
            chimney.GetComponent<MeshRenderer>().sharedMaterial = matBlack;

            // Ön Far (Headlight)
            GameObject lightBox = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lightBox.name = "Headlight";
            lightBox.transform.parent = loco.transform;
            lightBox.transform.localPosition = new Vector3(0, 0.65f, 1.8f);
            lightBox.transform.localScale = new Vector3(0.3f, 0.3f, 0.2f);
            lightBox.GetComponent<MeshRenderer>().sharedMaterial = matOrange;

            // Tekerlekler (Her iki tarafa 3'er adet)
            for (int side = -1; side <= 1; side += 2)
            {
                for (int w = -1; w <= 1; w++)
                {
                    GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    wheel.name = "Wheel";
                    wheel.transform.parent = loco.transform;
                    wheel.transform.localPosition = new Vector3(side * 0.68f, -0.05f, w * 1.0f);
                    wheel.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                    wheel.transform.localScale = new Vector3(0.5f, 0.08f, 0.5f);
                    wheel.GetComponent<MeshRenderer>().sharedMaterial = matSteel;
                }
            }

            // 6. Prefab olarak kaydet (Slayt 8 kuralı)
            PrefabUtility.SaveAsPrefabAsset(loco, prefabFolder + "/Locomotive_BlackDevotion.prefab");
            PrefabUtility.SaveAsPrefabAsset(trackRoot, prefabFolder + "/RailTrack.prefab");

            // 7. Kamerayı 3D İzometrik Açıya Getir (Slayt 3)
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(7f, 7f, -7f);
                cam.transform.rotation = Quaternion.Euler(30f, -40f, 0f);
            }

            // Sahneyi kaydet
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene()
            );

            Debug.Log("<color=green><b>[Iron Caravan]</b> 1. Aşama Lokomotif ve Ray Sistemi Başarıyla Kuruldu!</color>");
        }

        private static Material CreateOrGetMaterial(string path, Shader shader, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { color = color };
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.color = color;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }
    }
}
