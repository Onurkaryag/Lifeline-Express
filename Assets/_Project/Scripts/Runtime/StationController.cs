using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using IronCaravan.Collections;
using IronCaravan.Simulation;

namespace IronCaravan.Runtime
{
    /* =========================================================================
       3. AŞAMA (SPRINT 3) - İSTASYON, PERON, OTOMATİK TELGRAF VE REHBER
       -------------------------------------------------------------------------
       SLAYT REFERANSLARI:
         - Slayt 6 & 14: PlatformQueue (kendi yazdığımız RingQueue ile FIFO yolcu sırası)
                         Sabrı biten yolcu iptal bayrağı (IsCancelled) alır, binişte atlanır.
         - Slayt 11:     Yolcu Vagonu kapasitesi (PassengerCapacity) kontrolü.
         - Slayt 12 & 15: ObjectPool (kendi yazdığımız ArrayStack ile Zero-GC nesne havuzu)
         - Slayt 9 & 12: TelegraphFeed aboneliği OnEnable'da açılır, OnDisable'da kapanır.
                         Mesajlar kuyruktan ANLIK ve OTOMATİK akar; [A/D] ile geçmiş gezilir.
       ========================================================================= */
    public sealed class StationController : MonoBehaviour
    {
        private struct WaitingVisual
        {
            public Passenger Passenger;
            public GameObject Visual;
            public bool InUse;
        }

        [Header("İstasyon Verisi (Slayt 7 & 11)")]
        [SerializeField] private StationDefinition stationDefinition;
        [SerializeField] private LocomotiveController locomotive;

        [Header("Peron Görsel Ayarları (Rayın Sol Tarafı - Kameraya Açık)")]
        [SerializeField] private float platformX = -2.2f;
        [SerializeField] private float passengerSpacing = 1.2f;

        private PlatformQueue _platformQueue;
        private TelegraphFeed _telegraphFeed;
        private ObjectPool<GameObject> _passengerPool;

        // Zero-GC sabit diziler (Slayt 12)
        private readonly WaitingVisual[] _waitingVisuals = new WaitingVisual[16];
        private readonly string[] _telegraphHistory = new string[64];
        private readonly StringBuilder _patienceBuilder = new StringBuilder(128);

        private int _historyCount = 0;
        private int _historyViewIndex = -1;
        private float _nextAutoDeliverTime = 0f;

        private int _nextPassengerNumber = 1;
        private int _boardedCount = 0;
        private int _cancelledCount = 0;
        private int _waitingCount = 0;
        private bool _wasAtStation = false;

        // Okunaklı koyu arayüz stilleri (Bir kez oluşturulur - Zero-GC)
        private Texture2D _panelBg;
        private Texture2D _guideBg;
        private GUIStyle _boxStyle;
        private GUIStyle _guideBoxStyle;
        private GUIStyle _guideTextStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _textStyle;

        private bool IsTrainAtStation
        {
            get
            {
                if (locomotive == null || stationDefinition == null) return false;
                float diff = Mathf.Abs(locomotive.CurrentDistance - stationDefinition.PlatformDistance);
                return diff <= stationDefinition.StopRadius;
            }
        }

        private void Awake()
        {
            if (locomotive == null)
            {
                locomotive = FindFirstObjectByType<LocomotiveController>();
            }

            _platformQueue = new PlatformQueue(16);
            _telegraphFeed = new TelegraphFeed(16);

            _passengerPool = new ObjectPool<GameObject>(
                createFunc: CreatePassengerVisual,
                onGet: obj => obj.SetActive(true),
                onRelease: obj => obj.SetActive(false),
                initialCapacity: 16
            );

            _panelBg = new Texture2D(1, 1);
            _panelBg.SetPixel(0, 0, new Color(0.08f, 0.10f, 0.14f, 0.88f));
            _panelBg.Apply();

            _guideBg = new Texture2D(1, 1);
            _guideBg.SetPixel(0, 0, new Color(0.14f, 0.22f, 0.12f, 0.94f));
            _guideBg.Apply();

            _telegraphFeed.Send("Bozkır İstasyonu açık. Hoş geldiniz!");
        }

        private void OnDestroy()
        {
            if (_panelBg != null) Destroy(_panelBg);
            if (_guideBg != null) Destroy(_guideBg);
        }

        // Slayt 9 KURALI: Telgraf aboneliği OnEnable içinde açılır
        private void OnEnable()
        {
            if (_telegraphFeed != null)
            {
                _telegraphFeed.OnMessageDelivered += HandleTelegraphMessage;
            }
        }

        // Slayt 9 KURALI: Telgraf aboneliği OnDisable içinde kapatılır
        private void OnDisable()
        {
            if (_telegraphFeed != null)
            {
                _telegraphFeed.OnMessageDelivered -= HandleTelegraphMessage;
            }
        }

        private void Update()
        {
            // Menü veya Kanyon Ray Editörü açıkken istasyon tuşlarını durdur
            if (TrackEditorController.IsMenuOpen) return;

            float now = Time.time;

            // 1. Slayt 14: Telgraf mesajları kuyruktan ANLIK ve OTOMATİK akar!
            if (_telegraphFeed.HasPending && now >= _nextAutoDeliverTime)
            {
                _telegraphFeed.DeliverNext(out _);
                _nextAutoDeliverTime = now + 1.0f; // Peş peşe mesaj gelirse 1 sn arayla okunaklı aksın
            }

            // 2. Tren istasyona ilk kez yanaşınca anlık telgraf düşer
            bool atStationNow = IsTrainAtStation;
            if (atStationNow && !_wasAtStation)
            {
                _telegraphFeed.Send("Tren istasyona yanaştı! [E] ile yolcu çağırıp [F] ile trene alın.");
            }
            _wasAtStation = atStationNow;

            // 3. Slayt 14: Sabrı tükenen yolcuları kontrol et (Zero-GC)
            CheckExpiredPassengers(now);

            // 4. Klavye girdilerini dinle (Tek El - Fare Yok)
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.eKey.wasPressedThisFrame)
                SpawnPassengerOnPlatform(now);

            if (keyboard.fKey.wasPressedThisFrame)
                BoardNextPassenger(now);

            // [A / D]: Geçmiş telgraflar arasında gezinme
            if (keyboard.aKey.wasPressedThisFrame && _historyViewIndex > 0)
                _historyViewIndex--;

            if (keyboard.dKey.wasPressedThisFrame && _historyViewIndex < _historyCount - 1)
                _historyViewIndex++;
        }

        private void SpawnPassengerOnPlatform(float currentTime)
        {
            int emptySlot = FindEmptyVisualSlot();
            if (emptySlot == -1)
            {
                _telegraphFeed.Send("Peron tamamen dolu!");
                return;
            }

            float patience = stationDefinition != null ? stationDefinition.PassengerPatience : 20f;
            string pName = $"Yolcu #{_nextPassengerNumber++}";

            Passenger passenger = _platformQueue.JoinPlatform(pName, currentTime, patience);

            GameObject visual = _passengerPool.Get();
            float baseZ = stationDefinition != null ? stationDefinition.PlatformDistance : 20f;
            visual.transform.position = new Vector3(platformX, 0.5f, baseZ - 4f + (emptySlot * passengerSpacing));

            _waitingVisuals[emptySlot] = new WaitingVisual
            {
                Passenger = passenger,
                Visual = visual,
                InUse = true
            };

            _waitingCount++;
        }

        private void BoardNextPassenger(float currentTime)
        {
            if (!IsTrainAtStation)
            {
                _telegraphFeed.Send("Yolcu almak için önce [W] ile 20. metredeki istasyona yanaşın!");
                return;
            }

            int capacity = locomotive != null ? locomotive.PassengerCapacity : 0;
            if (capacity == 0)
            {
                _telegraphFeed.Send("Trende Yolcu Vagonu yok! Önce [2] tuşuna basıp Yolcu Vagonu takın.");
                return;
            }

            if (_boardedCount >= capacity)
            {
                _telegraphFeed.Send($"Koltuklar doldu ({_boardedCount}/{capacity})! Yeni [2] Yolcu Vagonu takın.");
                return;
            }

            if (_platformQueue.TryBoardNext(currentTime, out Passenger boarded))
            {
                ReleaseVisualForPassenger(boarded);
                _boardedCount++;
                _telegraphFeed.Send($"✅ {boarded.Name} trene bindi! (Koltuk: {_boardedCount}/{capacity})");
            }
            else
            {
                _telegraphFeed.Send("Peronda yolcu yok. Önce [E] ile perona yolcu çağırın.");
            }
        }

        private void CheckExpiredPassengers(float currentTime)
        {
            for (int i = 0; i < _waitingVisuals.Length; i++)
            {
                if (!_waitingVisuals[i].InUse) continue;

                Passenger p = _waitingVisuals[i].Passenger;
                if (p.IsExpired(currentTime))
                {
                    p.Cancel(); // Slayt 14: İptal bayrağı alır, binişte atlanır!
                    _passengerPool.Release(_waitingVisuals[i].Visual);
                    _waitingVisuals[i].Passenger = null;
                    _waitingVisuals[i].Visual = null;
                    _waitingVisuals[i].InUse = false;
                    _waitingCount--;
                    _cancelledCount++;
                    _telegraphFeed.Send($"⚠️ {p.Name} sabrı tükendi ve ayrıldı (İptal Bayrağı).");
                }
            }
        }

        private void ReleaseVisualForPassenger(Passenger target)
        {
            for (int i = 0; i < _waitingVisuals.Length; i++)
            {
                if (_waitingVisuals[i].InUse && _waitingVisuals[i].Passenger == target)
                {
                    _passengerPool.Release(_waitingVisuals[i].Visual);
                    _waitingVisuals[i].Passenger = null;
                    _waitingVisuals[i].Visual = null;
                    _waitingVisuals[i].InUse = false;
                    _waitingCount--;
                    return;
                }
            }
        }

        private int FindEmptyVisualSlot()
        {
            for (int i = 0; i < _waitingVisuals.Length; i++)
            {
                if (!_waitingVisuals[i].InUse) return i;
            }
            return -1;
        }

        private GameObject CreatePassengerVisual()
        {
            if (stationDefinition != null && stationDefinition.PassengerPrefab != null)
            {
                return Instantiate(stationDefinition.PassengerPrefab);
            }

            GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            fallback.name = "Passenger_Pooled";
            fallback.transform.localScale = new Vector3(0.5f, 0.7f, 0.5f);
            return fallback;
        }

        // Slayt 9 & 12: C# Event dinleyicisi - yeni mesaj geldiğinde otomatik en yeniye geçer
        private void HandleTelegraphMessage(string message)
        {
            if (_historyCount < _telegraphHistory.Length)
            {
                _telegraphHistory[_historyCount] = message;
                _historyViewIndex = _historyCount;
                _historyCount++;
            }
            else
            {
                for (int i = 1; i < _telegraphHistory.Length; i++)
                    _telegraphHistory[i - 1] = _telegraphHistory[i];
                _telegraphHistory[_telegraphHistory.Length - 1] = message;
                _historyViewIndex = _telegraphHistory.Length - 1;
            }

            Debug.Log($"<color=cyan>[Telgraf]</color> {message}");
        }

        // İlk kez oynayan kişiye eş zamanlı olarak sıradaki adımı söyler
        private string GetCurrentTutorialStep()
        {
            int capacity = locomotive != null ? locomotive.PassengerCapacity : 0;

            if (locomotive != null && locomotive.IsCaravanSplit)
                return "⚠️ KANCALAR KESİLDİ! [S] ile geri geri gelip kopan vagonlara bağlanın!";

            if (capacity == 0)
                return "🎯 ADIM 1: [2] tuşuna basıp bir Yolcu Vagonu takın (+4 Koltuk)";

            if (!IsTrainAtStation && _boardedCount == 0)
                return "🎯 ADIM 2: [W] ile 20. metredeki Bozkır İstasyonuna yanaşın";

            if (_waitingCount == 0 && _boardedCount == 0)
                return "🎯 ADIM 3: [E] tuşuna basıp perona yolcu çağırın";

            if (_waitingCount > 0 && _boardedCount < capacity)
                return "🎯 ADIM 4: [F] tuşuna basıp sıradaki yolcuyu trene bindirin!";

            return "✅ Harika! Şimdi [1] Kargo, [3] Zırhlı veya [Q] Haydut Saldırısını deneyin!";
        }

        private string BuildPatienceSummary()
        {
            _patienceBuilder.Clear();
            float now = Time.time;
            int shown = 0;

            for (int i = 0; i < _waitingVisuals.Length; i++)
            {
                if (!_waitingVisuals[i].InUse) continue;

                Passenger p = _waitingVisuals[i].Passenger;
                int remaining = Mathf.Max(0, Mathf.CeilToInt(p.Patience - (now - p.ArrivalTime)));

                if (shown > 0) _patienceBuilder.Append("  |  ");
                _patienceBuilder.Append(p.Name).Append(": ").Append(remaining).Append(" sn");
                shown++;

                if (shown >= 3) break;
            }

            return shown == 0 ? "Peronda bekleyen yok." : _patienceBuilder.ToString();
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _panelBg;

            _guideBoxStyle = new GUIStyle(GUI.skin.box);
            _guideBoxStyle.normal.background = _guideBg;

            _guideTextStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            _guideTextStyle.normal.textColor = new Color(0.95f, 1f, 0.75f);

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

            // 1. ÜST ORTA CANLI REHBER ÇUBUĞU (İlk kez oynayana adım adım rehber!)
            float guideW = Mathf.Min(680f, Screen.width - 30f);
            float guideX = (Screen.width - guideW) * 0.5f;
            GUI.Box(new Rect(guideX, 12, guideW, 46), GUIContent.none, _guideBoxStyle);
            GUI.Label(new Rect(guideX + 10, 14, guideW - 20, 42), GetCurrentTutorialStep(), _guideTextStyle);

            // 2. SAĞ PANEL: İSTASYON VE OTOMATİK TELGRAF
            float w = 370f;
            float h = 285f;
            float x = Screen.width - w - 15f;
            float y = 72f;
            string stationTitle = stationDefinition != null ? stationDefinition.StationName : "İstasyon";
            int capacity = locomotive != null ? locomotive.PassengerCapacity : 0;

            GUI.Box(new Rect(x, y, w, h), GUIContent.none, _boxStyle);

            GUI.Label(new Rect(x + 14, y + 10, w - 28, 24), $"🏛️ {stationTitle.ToUpper()}", _headerStyle);

            string dockStatus = IsTrainAtStation
                ? "<color=#66ff88><b>✅ İSTASYONDASINIZ (Biniş Açık)</b></color>"
                : $"<color=#ffdd66>İstasyon {(stationDefinition != null ? stationDefinition.PlatformDistance : 20f):F0}. metrede</color>";

            GUI.Label(new Rect(x + 14, y + 38, w - 28, 22), dockStatus, _textStyle);
            GUI.Label(new Rect(x + 14, y + 60, w - 28, 22), $"<b>Peronda:</b> {_waitingCount}  |  <b>Binen:</b> {_boardedCount}/{capacity}  |  <b>Ayrılan:</b> {_cancelledCount}", _textStyle);
            GUI.Label(new Rect(x + 14, y + 82, w - 28, 22), $"<b>ObjectPool (Havuzda Hazır):</b> {_passengerPool.AvailableCount}", _textStyle);

            GUI.Label(new Rect(x + 14, y + 108, w - 28, 34), $"<b>⏳ Sabır:</b> <color=#ffee99>{BuildPatienceSummary()}</color>", _textStyle);

            // Doğru toplam telgraf sayacı (okunan + sırada bekleyen)
            int totalMessages = _historyCount + _telegraphFeed.PendingCount;
            string telegraphHeader = _historyCount > 0
                ? $"<b>📜 Telgraf ({_historyViewIndex + 1} / {totalMessages})</b>  <color=#aaaaaa>[A / D: Gez]</color>"
                : "<b>📜 Telgraf (0 / 0)</b>";
            string shownTelegraph = (_historyViewIndex >= 0 && _historyViewIndex < _historyCount)
                ? _telegraphHistory[_historyViewIndex]
                : "Henüz mesaj yok.";

            GUI.Label(new Rect(x + 14, y + 148, w - 28, 22), telegraphHeader, _textStyle);
            GUI.Label(new Rect(x + 14, y + 170, w - 28, 46), $"<color=#aaffff>{shownTelegraph}</color>", _textStyle);

            GUI.Label(new Rect(x + 14, y + 226, w - 28, 20), "<b>[E]</b>  Perona Yolcu Çağır (Queue + Pool.Get)", _textStyle);
            GUI.Label(new Rect(x + 14, y + 248, w - 28, 20), "<b>[F]</b>  Sıradaki Yolcuyu Trene Al (FIFO + Pool.Release)", _textStyle);
        }
    }
}
