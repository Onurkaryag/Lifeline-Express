using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using IronCaravan.Simulation;
using IronCaravan.Collections;

namespace IronCaravan.Runtime
{
    /* =========================================================================
       LOKOMOTİF KONTROLCÜSÜ (LOCOMOTIVE CONTROLLER)
       -------------------------------------------------------------------------
       MANTIK: Thin MonoBehaviour (İnce köprü). Sadece girdi dinler ve çizim yapar.
       HESAPLAMA: Tüm kervan ve vagon mantığı saf C# olan TrainChain'de döner.
       SLAYT REFERANSLARI:
         - Slayt 8: [SerializeField] private kullanımı ve Awake içinde referans alma.
         - Slayt 9: Update (Girdi) ve LateUpdate (Vagon/Kamera Çizimi).
         - Slayt 11: Ağırlık arttıkça trenin yavaşlaması (Mass).
         - Slayt 13: AddLast (E), InsertAfter (I), Remove (X/Z), Split (K), Concat (S).
       ========================================================================= */
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LocomotiveController : MonoBehaviour
    {
        [Header("Hareket ve Ağırlık Ayarları (Slayt 11)")]
        // [HOCA DEĞİŞTİR DERSE]: Lokomotifin taban hızını buradan değiştir (varsayılan 15 m/s)
        [SerializeField] private float baseSpeed = 15f;
        [SerializeField] private float currentDistance = 0f;
        [SerializeField] private float wagonSpacing = 4.0f; // Vagonlar arası 4 metre

        [Header("Vagon Prefab'ları (Slayt 8)")]
        [SerializeField] private GameObject cargoWagonPrefab;
        [SerializeField] private GameObject armoredWagonPrefab;

        [Header("Kamera Ayarları")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Vector3 cameraOffset = new Vector3(14f, 15f, -14f);

        [Header("Önbelleğe Alınan Referanslar")]
        [SerializeField] private Rigidbody rb;

        // Saf C# tren zinciri nesnemiz
        private TrainChain _trainChain;

        // 3D sahnede kervanla birlikte giden aktif vagonlar
        private readonly List<(DLNode<WagonState> Node, WagonView View)> _activeWagons = new();

        // Haydut saldırısıyla kancası kopup rayda bekleyen vagonlar (Slayt 13: Breakaway)
        private DoublyLinkedList<WagonState> _detachedChain = null;
        private readonly List<(DLNode<WagonState> Node, WagonView View)> _detachedWagons = new();

        private string _statusMessage = "Kervan hazır. W/S ile rayda sürün.";
        private float _verticalInput;

        public float CurrentDistance => currentDistance;
        public int WagonCount => _trainChain != null ? _trainChain.WagonCount : 1;
        public bool IsCaravanSplit => _detachedChain != null && _detachedChain.Count > 0;

        /* ---------------------------------------------------------------------
           DİNAMİK HIZ HESAPLAMASI (Slayt 11 Mantığı):
           - Kargo vagonu: Her biri hızı 1 düşürür (-1)
           - Zırhlı vagon: Çelik zırhı ağır olduğu için hızı 2 düşürür (-2)
           --------------------------------------------------------------------- */
        public float EffectiveSpeed
        {
            get
            {
                float totalWeightDrag = 0f;
                for (int i = 0; i < _activeWagons.Count; i++)
                {
                    if (_activeWagons[i].Node.Value.Name.Contains("Zırhlı"))
                        totalWeightDrag += 2f; // Zırhlı vagon 2 yavaşlatır
                    else
                        totalWeightDrag += 1f; // Kargo vagonu 1 yavaşlatır
                }
                return Mathf.Max(5f, baseSpeed - totalWeightDrag); // Minimum 5'e kadar düşebilir
            }
        }

        private void Awake()
        {
            // Slayt 8 kuralı: Referansı Update içinde arama, Awake'te bir kez sakla
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            if (mainCamera == null) mainCamera = Camera.main;

            _trainChain = new TrainChain(wagonSpacing);
        }

        private void Update()
        {
            // Slayt 9 kuralı: Klavye girdisi Update içinde okunur
            _verticalInput = 0f;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                // W / S: İleri / Geri sürüş
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                    _verticalInput = 1f;
                else if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                    _verticalInput = -1f;

                // E: Sona Kargo Vagonu Ekle (Slayt 13: AddLast)
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    AttachWagonVisual(cargoWagonPrefab, "Kargo Vagonu");
                }

                // I: Ortaya Zırhlı Vagon Sok (Slayt 13: InsertAfter)
                if (keyboard.iKey.wasPressedThisFrame)
                {
                    InsertArmoredWagonInMiddleVisual();
                }

                // X: Kuyruktaki Son Vagonu Sil (Slayt 13: Remove Tail)
                if (keyboard.xKey.wasPressedThisFrame)
                {
                    RemoveLastWagonVisual();
                }

                // Z: Aradaki Zırhlı Vagonu Söküp Çıkar (Slayt 13: Remove Mid-Chain)
                if (keyboard.zKey.wasPressedThisFrame)
                {
                    RemoveArmoredWagonFromMiddleVisual();
                }

                // K: Haydut Saldırısı - Treni İkiye Böl (Slayt 13: SplitAfter)
                if (keyboard.kKey.wasPressedThisFrame)
                {
                    SplitCaravanVisual();
                }
            }

            // Trenin ray üzerindeki mesafesini hesapla
            if (_verticalInput != 0f)
            {
                currentDistance += _verticalInput * EffectiveSpeed * Time.deltaTime;
            }
        }

        private void LateUpdate()
        {
            // Slayt 9 kuralı: Vagon ve kamera çizimleri LateUpdate içinde yapılır

            // 1. Lokomotifi ray hattında (Z ekseni) ilerlet
            transform.position = new Vector3(0f, 0.5f, currentDistance);

            // 2. Vagonların mesafelerini önlerindeki vagona göre güncelle
            if (_trainChain != null)
            {
                _trainChain.UpdateDistances(currentDistance);

                for (int i = 0; i < _activeWagons.Count; i++)
                {
                    var item = _activeWagons[i];
                    if (item.View != null && item.Node != null)
                    {
                        item.View.SetDistance(item.Node.Value.Distance);
                    }
                }
            }

            // 3. Geri geri yanaşınca kopan vagonlara kenetlen (Concat)
            CheckRecoupleCondition();

            // 4. Geniş açılı kamerayı tüm kervanı ortalayacak şekilde kaydır
            if (mainCamera != null)
            {
                float caravanCenterZ = currentDistance - (_activeWagons.Count * wagonSpacing * 0.35f);
                mainCamera.transform.position = new Vector3(cameraOffset.x, cameraOffset.y, caravanCenterZ + cameraOffset.z);
                mainCamera.transform.rotation = Quaternion.Euler(35f, -40f, 0f);
            }
        }

        // Slayt 13: Sona kargo vagonu takar (AddLast)
        private void AttachWagonVisual(GameObject prefabToSpawn, string name)
        {
            var node = _trainChain.AttachWagon(name);
            var view = SpawnWagonObject(prefabToSpawn, name, node.Value.Distance);

            _activeWagons.Add((node, view));
            SyncHierarchyOrder();
            _statusMessage = $"Kargo vagonu takıldı (-1 Hız). Yeni Hız: {EffectiveSpeed:F0} m/s";
        }

        // Slayt 13: Kargo vagonlarının TAM ORTASINA zırhlı vagon sokar (InsertAfter)
        private void InsertArmoredWagonInMiddleVisual()
        {
            var (node, insertIdx) = _trainChain.InsertArmoredInMiddle("Zırhlı Vagon");
            if (node == null) return;

            var view = SpawnWagonObject(armoredWagonPrefab != null ? armoredWagonPrefab : cargoWagonPrefab, "Zırhlı Vagon", node.Value.Distance);

            if (insertIdx >= 0 && insertIdx <= _activeWagons.Count)
                _activeWagons.Insert(insertIdx, (node, view));
            else
                _activeWagons.Add((node, view));

            SyncHierarchyOrder();
            _statusMessage = $"Araya Zırhlı Vagon sokuldu (-2 Hız). Yeni Hız: {EffectiveSpeed:F0} m/s";
        }

        // Slayt 13: Kuyruktaki son vagonu siler (Remove Tail)
        private void RemoveLastWagonVisual()
        {
            if (_activeWagons.Count == 0)
            {
                _statusMessage = "Silinecek vagon yok, sadece lokomotif var.";
                return;
            }

            int lastIdx = _activeWagons.Count - 1;
            var lastItem = _activeWagons[lastIdx];

            bool removed = _trainChain.RemoveWagon(lastItem.Node);
            if (removed)
            {
                if (lastItem.View != null) Destroy(lastItem.View.gameObject);
                _activeWagons.RemoveAt(lastIdx);
                SyncHierarchyOrder();
                _statusMessage = $"Son vagon silindi (+1 Hız). Yeni Hız: {EffectiveSpeed:F0} m/s";
            }
        }

        // Slayt 13: Zincirin ortasındaki Zırhlı Vagonu aradan söküp çıkarır (Remove Mid-Chain)
        private void RemoveArmoredWagonFromMiddleVisual()
        {
            int armoredIndex = -1;
            for (int i = 0; i < _activeWagons.Count; i++)
            {
                if (_activeWagons[i].Node.Value.Name.Contains("Zırhlı"))
                {
                    armoredIndex = i;
                    break;
                }
            }

            if (armoredIndex == -1)
            {
                _statusMessage = "Arada sökülecek Zırhlı Vagon bulunamadı.";
                return;
            }

            var item = _activeWagons[armoredIndex];
            bool removed = _trainChain.RemoveWagon(item.Node);
            if (removed)
            {
                if (item.View != null) Destroy(item.View.gameObject);
                _activeWagons.RemoveAt(armoredIndex);
                SyncHierarchyOrder();
                _statusMessage = $"Aradaki Zırhlı Vagon söküldü (+2 Hız)! Yeni Hız: {EffectiveSpeed:F0} m/s";
            }
        }

        // Slayt 13: Haydut saldırısında treni ikiye böler (SplitAfter)
        private void SplitCaravanVisual()
        {
            if (IsCaravanSplit)
            {
                _statusMessage = "Zaten rayda bekleyen kopmuş vagonlar var! S ile geri gelip bağlanın.";
                return;
            }

            if (_activeWagons.Count == 0)
            {
                _statusMessage = "Kopacak vagon yok, sadece lokomotif var.";
                return;
            }

            _detachedChain = _trainChain.SplitCaravan();
            if (_detachedChain == null || _detachedChain.IsEmpty) return;

            // Kopan vagonları aktif kervandan çıkarıp rayda sabit bırak
            int remainingActiveCount = _trainChain.WagonCount - 1;
            while (_activeWagons.Count > remainingActiveCount)
            {
                int lastIdx = _activeWagons.Count - 1;
                var detachedItem = _activeWagons[lastIdx];
                _activeWagons.RemoveAt(lastIdx);
                _detachedWagons.Insert(0, detachedItem);
            }

            _statusMessage = $"⚠️ HAYDUTLAR KANCAYI KESTİ! Tren hafifledi, hız {EffectiveSpeed:F0} m/s'ye fırladı!";
        }

        // Slayt 13: Geri geri yanaşınca kopan vagonlara tekrar bağlanır (Concat)
        private void CheckRecoupleCondition()
        {
            if (!IsCaravanSplit) return;

            float activeRearDistance = _trainChain.Chain.Tail.Value.Distance;
            float detachedFrontDistance = _detachedChain.Head.Value.Distance;

            // Geri gelip temas edince kenetle
            if (activeRearDistance <= detachedFrontDistance + 0.3f && activeRearDistance >= detachedFrontDistance - (wagonSpacing * 1.5f))
            {
                _trainChain.Recouple(_detachedChain);
                _detachedChain = null;

                _activeWagons.AddRange(_detachedWagons);
                _detachedWagons.Clear();

                SyncHierarchyOrder();
                _statusMessage = $"🎉 Vagonlar tekrar kenetlendi (Concat)! Yeni Hız: {EffectiveSpeed:F0} m/s";
            }
        }

        private WagonView SpawnWagonObject(GameObject prefab, string name, float distance)
        {
            GameObject obj = prefab != null ? Instantiate(prefab) : GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = $"{name}_{_trainChain.WagonCount}";
            var view = obj.GetComponent<WagonView>() ?? obj.AddComponent<WagonView>();
            view.SetDistance(distance);
            return view;
        }

        private void SyncHierarchyOrder()
        {
            for (int i = 0; i < _activeWagons.Count; i++)
            {
                if (_activeWagons[i].View != null)
                {
                    _activeWagons[i].View.transform.SetSiblingIndex(i + 1);
                }
            }
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(15, 15, 375, 270), "🚂 IRON CARAVAN (SLAYT 13: VAGON ZİNCİRİ)");

            GUI.Label(new Rect(25, 40, 355, 22), $"<b>Konum:</b> {currentDistance:F1} m  |  <b>Tren Hızı:</b> {EffectiveSpeed:F0} m/s");
            GUI.Label(new Rect(25, 62, 355, 22), $"<b>Bağlı Vagon:</b> {WagonCount} adet  " + (IsCaravanSplit ? "<color=red><b>(RAYDA KOPAN VAR!)</b></color>" : ""));

            GUI.Label(new Rect(25, 88, 355, 35), $"<b>Durum:</b> {_statusMessage}");

            GUI.Label(new Rect(25, 130, 355, 20), "<b>[W / S]:</b> İleri / Geri Sür");
            GUI.Label(new Rect(25, 150, 355, 20), "<b>[E]:</b> Sona Kargo Ekle (-1 Hız)");
            GUI.Label(new Rect(25, 170, 355, 20), "<b>[I]:</b> Kargoların TAM ORTASINA Zırhlı Sok (-2 Hız)");
            GUI.Label(new Rect(25, 190, 355, 20), "<b>[X]:</b> Kuyruktaki Son Vagonu Sil (+1 Hız)");
            GUI.Label(new Rect(25, 210, 355, 20), "<b>[Z]:</b> Aradaki Zırhlı Vagonu Sök (+2 Hız)");
            GUI.Label(new Rect(25, 230, 355, 20), "<b>[K]:</b> Haydut Saldırısı: Treni Böl (SplitAfter)");
            GUI.Label(new Rect(25, 250, 355, 20), "<b>[S]:</b> Geri Yanaşıp Tekrar Kenetlen (Concat)");
        }
    }
}
