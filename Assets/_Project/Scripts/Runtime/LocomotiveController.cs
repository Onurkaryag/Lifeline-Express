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
         - Slayt 11: Ağırlık arttıkça trenin yavaşlaması (Mass) ve Yolcu Kapasitesi (Capacity).
         - Slayt 13: AddLast (1/2), InsertAfter (3), Remove (4/5), Split (Q), Concat (S).
       ========================================================================= */
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LocomotiveController : MonoBehaviour
    {
        [Header("Hareket ve Ağırlık Ayarları (Slayt 11)")]
        // [HOCA DEĞİŞTİR DERSE]: Lokomotifin taban hızını buradan değiştir (varsayılan 15 m/s)
        [SerializeField] private float baseSpeed = 15f;
        [SerializeField] private float currentDistance = 0f;
        [SerializeField] private float wagonSpacing = 4.0f; // Vagonlar arası tam 4 metre
        // [HOCA DEĞİŞTİR DERSE]: Her yolcu vagonunun koltuk kapasitesi (varsayılan 4)
        [SerializeField] private int seatsPerPassengerWagon = 4;

        [Header("Ray ve Kanyon Sınırları (Tam Sayı)")]
        [SerializeField] private float minDistance = -10f;
        [SerializeField] private float canyonStopDistance = 56f; // Köprü yoksa tren burada durur
        [SerializeField] private float maxDistance = 120f;       // Hedef şehir son tamponu

        [Header("Vagon Prefab'ları (Slayt 8)")]
        [SerializeField] private GameObject cargoWagonPrefab;
        [SerializeField] private GameObject armoredWagonPrefab;
        [SerializeField] private GameObject passengerWagonPrefab;

        [Header("Kamera Ayarları")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Vector3 cameraOffset = new Vector3(14f, 15f, -14f);

        [Header("Önbelleğe Alınan Referanslar")]
        [SerializeField] private Rigidbody rb;

        private TrainChain _trainChain;

        // 3D sahnede kervanla birlikte giden aktif vagonlar
        private readonly List<(DLNode<WagonState> Node, WagonView View)> _activeWagons = new();

        // Haydut saldırısıyla kancası kopup rayda bekleyen vagonlar (Slayt 13: Breakaway)
        private DoublyLinkedList<WagonState> _detachedChain = null;
        private readonly List<(DLNode<WagonState> Node, WagonView View)> _detachedWagons = new();

        private string _statusMessage = "Kervan hazır.";
        private float _verticalInput;

        // Okunaklı koyu arayüz stilleri (Bir kez oluşturulur - Zero-GC)
        private Texture2D _panelBg;
        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _textStyle;

        public float CurrentDistance => currentDistance;
        public int WagonCount => _trainChain != null ? _trainChain.WagonCount : 1;
        public bool IsCaravanSplit => _detachedChain != null && _detachedChain.Count > 0;

        /* ---------------------------------------------------------------------
           YOLCU KAPASİTESİ (Slayt 11):
           Bağlı her Yolcu Vagonu (+4 koltuk) kapasite sağlar.
           --------------------------------------------------------------------- */
        public int PassengerCapacity
        {
            get
            {
                int totalSeats = 0;
                for (int i = 0; i < _activeWagons.Count; i++)
                {
                    if (_activeWagons[i].Node.Value.Name.Contains("Yolcu"))
                    {
                        totalSeats += seatsPerPassengerWagon;
                    }
                }
                return totalSeats;
            }
        }

        /* ---------------------------------------------------------------------
           DİNAMİK HIZ HESAPLAMASI (Slayt 11 Mantığı):
           - Kargo / Yolcu vagonu: Her biri hızı 1 düşürür (-1)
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
                        totalWeightDrag += 2f;
                    else
                        totalWeightDrag += 1f;
                }
                return Mathf.Max(5f, baseSpeed - totalWeightDrag);
            }
        }

        private void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            if (mainCamera == null) mainCamera = Camera.main;

            _trainChain = new TrainChain(wagonSpacing);

            _panelBg = new Texture2D(1, 1);
            _panelBg.SetPixel(0, 0, new Color(0.08f, 0.10f, 0.14f, 0.88f));
            _panelBg.Apply();
        }

        private void OnDestroy()
        {
            if (_panelBg != null) Destroy(_panelBg);
        }

        private void Update()
        {
            // Menü veya Kanyon Ray Editörü açıkken tren tuşlarını durdur
            if (TrackEditorController.IsMenuOpen) return;

            // Slayt 9 kuralı: Klavye girdisi Update içinde okunur
            _verticalInput = 0f;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                    _verticalInput = 1f;
                else if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                    _verticalInput = -1f;

                if (keyboard.digit1Key.wasPressedThisFrame)
                    AttachWagonVisual(cargoWagonPrefab, "Kargo Vagonu");

                if (keyboard.digit2Key.wasPressedThisFrame)
                    AttachWagonVisual(passengerWagonPrefab, "Yolcu Vagonu");

                if (keyboard.digit3Key.wasPressedThisFrame)
                    InsertArmoredWagonInMiddleVisual();

                if (keyboard.digit4Key.wasPressedThisFrame)
                    RemoveLastWagonVisual();

                if (keyboard.digit5Key.wasPressedThisFrame)
                    RemoveArmoredWagonFromMiddleVisual();

                if (keyboard.qKey.wasPressedThisFrame)
                    SplitCaravanVisual();
            }

            if (_verticalInput != 0f)
            {
                currentDistance += _verticalInput * EffectiveSpeed * Time.deltaTime;

                // Kanyon köprüsü kurulmadıysa 56. metrede (uçurum kenarında) dur
                float currentMax = TrackEditorController.IsCanyonBridgeBuilt ? maxDistance : canyonStopDistance;

                if (currentDistance > currentMax)
                {
                    currentDistance = currentMax;
                    if (!TrackEditorController.IsCanyonBridgeBuilt)
                    {
                        _statusMessage = "⚠️ Kanyon geçidi yıkık! [Tab] → [1] ile ray döşeyip köprüyü kurun!";
                    }
                    else
                    {
                        _statusMessage = "🏛️ Kanyon Şehrine ulaştınız! Hat sonu.";
                    }
                }
                else if (currentDistance < minDistance)
                {
                    currentDistance = minDistance;
                }
            }
        }

        private void LateUpdate()
        {
            transform.position = new Vector3(0f, 0.5f, currentDistance);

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

            CheckRecoupleCondition();

            if (mainCamera != null)
            {
                float caravanCenterZ = currentDistance - (_activeWagons.Count * wagonSpacing * 0.35f);
                mainCamera.transform.position = new Vector3(cameraOffset.x, cameraOffset.y, caravanCenterZ + cameraOffset.z);
                mainCamera.transform.rotation = Quaternion.Euler(35f, -40f, 0f);
            }
        }

        private void AttachWagonVisual(GameObject prefabToSpawn, string name)
        {
            var node = _trainChain.AttachWagon(name);
            var view = SpawnWagonObject(prefabToSpawn, name, node.Value.Distance);

            _activeWagons.Add((node, view));
            SyncHierarchyOrder();
            _statusMessage = $"{name} takıldı (-1 Hız).";
        }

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
            _statusMessage = "Ortaya Zırhlı Vagon sokuldu (-2 Hız).";
        }

        private void RemoveLastWagonVisual()
        {
            if (_activeWagons.Count == 0)
            {
                _statusMessage = "Silinecek vagon yok.";
                return;
            }

            int lastIdx = _activeWagons.Count - 1;
            var lastItem = _activeWagons[lastIdx];
            string removedName = lastItem.Node.Value.Name;

            if (_trainChain.RemoveWagon(lastItem.Node))
            {
                if (lastItem.View != null) Destroy(lastItem.View.gameObject);
                _activeWagons.RemoveAt(lastIdx);
                SyncHierarchyOrder();
                _statusMessage = $"{removedName} silindi.";
            }
        }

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
                _statusMessage = "Arada Zırhlı Vagon yok.";
                return;
            }

            var item = _activeWagons[armoredIndex];
            if (_trainChain.RemoveWagon(item.Node))
            {
                if (item.View != null) Destroy(item.View.gameObject);
                _activeWagons.RemoveAt(armoredIndex);
                SyncHierarchyOrder();
                _statusMessage = "Aradaki Zırhlı Vagon söküldü (+2 Hız).";
            }
        }

        private void SplitCaravanVisual()
        {
            if (IsCaravanSplit)
            {
                _statusMessage = "Rayda kopan vagonlar var! [S] ile geri yanaşın.";
                return;
            }

            if (_activeWagons.Count == 0)
            {
                _statusMessage = "Kopacak vagon yok.";
                return;
            }

            _detachedChain = _trainChain.SplitCaravan();
            if (_detachedChain == null || _detachedChain.IsEmpty) return;

            int remainingActiveCount = _trainChain.WagonCount - 1;
            while (_activeWagons.Count > remainingActiveCount)
            {
                int lastIdx = _activeWagons.Count - 1;
                var detachedItem = _activeWagons[lastIdx];
                _activeWagons.RemoveAt(lastIdx);
                _detachedWagons.Insert(0, detachedItem);
            }

            _statusMessage = $"⚠️ Kanca kesildi! Hız {EffectiveSpeed:F0} m/s oldu. [S] ile geri dönün!";
        }

        private void CheckRecoupleCondition()
        {
            if (!IsCaravanSplit) return;

            float activeRearDistance = _trainChain.Chain.Tail.Value.Distance;
            float detachedFrontDistance = _detachedChain.Head.Value.Distance;

            if (activeRearDistance <= detachedFrontDistance + 0.3f && activeRearDistance >= detachedFrontDistance - (wagonSpacing * 1.5f))
            {
                _trainChain.Recouple(_detachedChain);
                _detachedChain = null;

                _activeWagons.AddRange(_detachedWagons);
                _detachedWagons.Clear();

                SyncHierarchyOrder();
                _statusMessage = "🎉 Vagonlar tekrar kenetlendi!";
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

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _panelBg;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                richText = true
            };
            _headerStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);

            _textStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                richText = true,
                wordWrap = true
            };
            _textStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            EnsureStyles();

            float x = 15f;
            float y = 72f;
            float w = 345f;
            float h = 305f;

            GUI.Box(new Rect(x, y, w, h), GUIContent.none, _boxStyle);

            GUI.Label(new Rect(x + 14, y + 10, w - 28, 24), "🚂 TREN VE VAGONLAR", _headerStyle);
            GUI.Label(new Rect(x + 14, y + 38, w - 28, 22), $"<b>Konum:</b> {currentDistance:F0} m   |   <b>Hız:</b> {EffectiveSpeed:F0} m/s", _textStyle);
            GUI.Label(new Rect(x + 14, y + 60, w - 28, 22), $"<b>Vagon:</b> {WagonCount}   |   <b>Koltuk:</b> {PassengerCapacity}" + (IsCaravanSplit ? "  <color=#ff6666><b>(KOPAN VAR!)</b></color>" : ""), _textStyle);
            GUI.Label(new Rect(x + 14, y + 84, w - 28, 34), $"<color=#aaddff>{_statusMessage}</color>", _textStyle);

            GUI.Label(new Rect(x + 14, y + 124, w - 28, 20), "<b>[W / S]</b>  İleri / Geri Sür (Geri Kenetlen)", _textStyle);
            GUI.Label(new Rect(x + 14, y + 146, w - 28, 20), "<b>[1]</b>  Kargo Vagonu Ekle (-1 Hız)", _textStyle);
            GUI.Label(new Rect(x + 14, y + 168, w - 28, 20), "<b>[2]</b>  Yolcu Vagonu Ekle (+4 Koltuk, -1 Hız)", _textStyle);
            GUI.Label(new Rect(x + 14, y + 190, w - 28, 20), "<b>[3]</b>  Ortaya Zırhlı Vagon Sok (-2 Hız)", _textStyle);
            GUI.Label(new Rect(x + 14, y + 212, w - 28, 20), "<b>[4]</b>  Sondaki Vagonu Sil (Kargo / Yolcu)", _textStyle);
            GUI.Label(new Rect(x + 14, y + 234, w - 28, 20), "<b>[5]</b>  Aradaki Zırhlı Vagonu Sök (+2 Hız)", _textStyle);
            GUI.Label(new Rect(x + 14, y + 256, w - 28, 20), "<b>[Q]</b>  Haydut Saldırısı: Treni İkiye Böl", _textStyle);
            GUI.Label(new Rect(x + 14, y + 278, w - 28, 20), "<b>[Tab]</b>  <color=#ffdd66>Menü & Kanyon Ray Editörü</color>", _textStyle);
        }
    }
}
