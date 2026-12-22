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
        // 5 şehirde binen yolcuları biniş şehrine göre tutar (Zero-GC sabit dizi)
        private readonly int[] _boardedByOriginCity = new int[5];
        private int _cancelledCount = 0;
        private int _waitingCount = 0;
        private bool _wasAtStation = false;

        public static int BoardedPassengersCount { get; private set; }
        public static int WaitingPassengersCount { get; private set; }
        public static int DisembarkablePassengersCount { get; private set; }

        private int TotalBoardedCount
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < _boardedByOriginCity.Length; i++) sum += _boardedByOriginCity[i];
                return sum;
            }
        }

        // Tren şu an 5 şehirden hangisinin peronunda? (Değilse -1)
        private int CurrentCityIndex => locomotive != null ? SteppeTrackNetwork.GetNearestCity(locomotive.transform.position, 18f) : -1;
        private bool IsTrainAtStation => CurrentCityIndex >= 0;

        // Okunaklı koyu arayüz stilleri (Bir kez oluşturulur - Zero-GC)
        private Texture2D _panelBg;
        private Texture2D _borderGoldTex;
        private bool _stylesReady = false;
        private GUIStyle _headerStyle;
        private GUIStyle _textStyle;

        private void Awake()
        {
            BoardedPassengersCount = 0;
            WaitingPassengersCount = 0;
            DisembarkablePassengersCount = 0;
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
            _panelBg.SetPixel(0, 0, new Color(0.08f, 0.11f, 0.16f, 0.94f));
            _panelBg.Apply();

            _borderGoldTex = new Texture2D(1, 1);
            _borderGoldTex.SetPixel(0, 0, new Color(0.85f, 0.65f, 0.24f, 0.95f));
            _borderGoldTex.Apply();

            _telegraphFeed.Send("Bozkır İstasyonu açık. Hoş geldiniz!");
        }

        private void OnDestroy()
        {
            if (_panelBg != null) Destroy(_panelBg);
            if (_borderGoldTex != null) Destroy(_borderGoldTex);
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
            BoardedPassengersCount = TotalBoardedCount;
            WaitingPassengersCount = _waitingCount;

            int cityNow = CurrentCityIndex;
            int disembarkable = 0;
            if (cityNow >= 0)
            {
                for (int i = 0; i < _boardedByOriginCity.Length; i++)
                    if (i != cityNow) disembarkable += _boardedByOriginCity[i];
            }
            DisembarkablePassengersCount = disembarkable;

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
            bool atStationNow = cityNow >= 0;
            if (atStationNow && !_wasAtStation)
            {
                if (disembarkable > 0)
                    _telegraphFeed.Send($"Trende {disembarkable} yolcu var! [F] ile indir (+{disembarkable * MarketBoard.PassengerTicketReward} Altın)!");
                else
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
            int cityIdx = CurrentCityIndex >= 0 ? CurrentCityIndex : 0;
            visual.transform.position = SteppeTrackNetwork.GetCityPlatformPassengerPos(cityIdx, emptySlot);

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
            int cityIdx = CurrentCityIndex;
            if (cityIdx < 0)
            {
                _telegraphFeed.Send("Yolcu almak/indirmek için 5 şehirden birinin peronuna yanaşın!");
                return;
            }

            string cityName = SteppeTrackNetwork.CityNames[cityIdx];

            // 1. ÖNCE: BAŞKA herhangi bir şehirden binmiş yolcuları indir ve +30 Altın/yolcu kazan! (Exploit yok!)
            int arrivingCount = 0;
            for (int c = 0; c < _boardedByOriginCity.Length; c++)
            {
                if (c != cityIdx && _boardedByOriginCity[c] > 0)
                {
                    arrivingCount += _boardedByOriginCity[c];
                    _boardedByOriginCity[c] = 0;
                }
            }

            if (arrivingCount > 0)
            {
                int earned = arrivingCount * MarketBoard.PassengerTicketReward;
                TrackEditorController.SharedMarket?.AddGold(earned, $"{arrivingCount} Yolcu → {cityName}");
                _telegraphFeed.Send($"🪙 {arrivingCount} yolcu {cityName} peronunda indi! +{earned} Altın kazandınız!");
                return;
            }

            // 2. SONRA: Mevcut perondaki sıradaki yolcuyu trene bindir (FIFO + Kapasite kontrolü)
            int capacity = locomotive != null ? locomotive.PassengerCapacity : 0;
            if (capacity == 0)
            {
                _telegraphFeed.Send("Trende Yolcu Vagonu yok! Önce [2] ile Yolcu Vagonu (50 Altın) alın.");
                return;
            }

            if (TotalBoardedCount >= capacity)
            {
                _telegraphFeed.Send($"Koltuklar doldu ({TotalBoardedCount}/{capacity})! Başka bir şehre götürüp [F] ile indirin!");
                return;
            }

            if (_platformQueue.TryBoardNext(currentTime, out Passenger boarded))
            {
                ReleaseVisualForPassenger(boarded);
                _boardedByOriginCity[cityIdx]++;
                _telegraphFeed.Send($"✅ {boarded.Name} {cityName}'den bindi ({TotalBoardedCount}/{capacity}) → Başka şehirde +30 Altın!");
            }
            else
            {
                _telegraphFeed.Send("Peronda yolcu yok. [E] ile perona yolcu çağırabilirsiniz.");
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
            // Yolcu indi/bindi/sabır mesajları hızlıca (1.8 sn) geçsin, diğer uyarıları kapatmasın!
            TrackEditorController.PushBigBanner($"TELGRAF: {message}", isWarning: false, isSuccess: false, duration: 1.8f);
        }

        // İlk kez oynayan kişiye eş zamanlı olarak sıradaki adımı söyler
        private string GetCurrentTutorialStep()
        {
            int capacity = locomotive != null ? locomotive.PassengerCapacity : 0;

            if (locomotive != null && locomotive.IsCaravanSplit)
                return "⚠️ KANCALAR KESİLDİ! [S] ile geri geri gelip kopan vagonlara bağlanın!";

            if (capacity == 0 && (locomotive == null || locomotive.CargoCapacity == 0))
                return "🎯 ADIM 1: [2] Yolcu Vagonu (50 Altın) veya [1] Kargo Vagonu (80 Altın) alın!";

            if (!IsTrainAtStation && TotalBoardedCount == 0)
                return "🎯 ADIM 2: [W] ile Değirmenköy (20m) istasyonuna yanaşın!";

            if (_waitingCount == 0 && TotalBoardedCount == 0 && capacity > 0)
                return "🎯 ADIM 3: [E] ile perona yolcu çağırın, [F] ile trene alın (+30 Altın/yolcu)!";

            if (_waitingCount > 0 && TotalBoardedCount < capacity)
                return "🎯 ADIM 4: [F] ile yolcuları trene alın ve karşı şehre götürüp indirin!";

            return "✅ [Tab] → Pazar & Görevler | [W/S] Şehirler arası yolcu (+30 Altın) & kargo taşıyın!";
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
            if (_stylesReady && _headerStyle != null && _textStyle != null) return;

            _headerStyle = new GUIStyle
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                richText = true
            };
            _headerStyle.normal.textColor = new Color(1f, 0.86f, 0.36f);

            _textStyle = new GUIStyle
            {
                fontSize = 16,
                richText = true,
                wordWrap = true
            };
            _textStyle.normal.textColor = Color.white;

            _stylesReady = true;
        }

        private void OnGUI()
        {
            // Menü, Oyun Bitti veya Haydut Çatışması sırasında sağ üst kutuyu gizle (ekranı aç!)
            if (TrackEditorController.IsMenuOpen || BanditWaveController.IsWaveActive || (locomotive != null && locomotive.IsGameOver)) return;

            GUI.color = Color.white;
            GUI.contentColor = Color.white;
            EnsureStyles();

            // SAĞ ÜSTTE BÜYÜK, OKUNAKLI İSTASYON & YOLCU PERONU PANELİ
            float w = 355f;
            float h = 196f;
            float x = Screen.width - w - 12f;
            float y = 12f;
            int capacity = locomotive != null ? locomotive.PassengerCapacity : 0;

            GUI.DrawTexture(new Rect(x, y, w, h), _borderGoldTex);
            GUI.DrawTexture(new Rect(x + 2f, y + 2f, w - 4f, h - 4f), _panelBg);

            int nearCity = CurrentCityIndex;
            string activeStationTitle = nearCity >= 0
                ? $"{SteppeTrackNetwork.CityNames[nearCity].ToUpper()} PERONU"
                : "BOZKIR YOLU";
            GUI.Label(new Rect(x + 14f, y + 10f, w - 28f, 28f), activeStationTitle, _headerStyle);

            string dockStatus = nearCity < 0
                ? "<color=#ffdd66>Yolcu için bir şehir peronuna yanaşın</color>"
                : (DisembarkablePassengersCount > 0
                    ? $"<color=#ffeb55><b>▶ [F] İLE {DisembarkablePassengersCount} YOLCUYU İNDİR! (+{DisembarkablePassengersCount * MarketBoard.PassengerTicketReward} Altın)</b></color>"
                    : "<color=#66ff88><b>[E] Yolcu Çağır  ·  [F] İndir / Bindir</b></color>");

            GUI.Label(new Rect(x + 14f, y + 40f, w - 28f, 26f), dockStatus, _textStyle);
            GUI.DrawTexture(new Rect(x + 14f, y + 70f, w - 28f, 1f), _borderGoldTex);

            GUI.Label(new Rect(x + 14f, y + 78f, w - 28f, 26f),
                $"<b>Perondaki Yolcular:</b>  <color=#88ddff><b>{_waitingCount}</b></color>   <color=#8899aa><size=13>(Havuz: {_passengerPool.AvailableCount})</size></color>",
                _textStyle);

            string trainSeatColor = TotalBoardedCount > 0 ? "#66ff88" : "#ffdd66";
            GUI.Label(new Rect(x + 14f, y + 108f, w - 28f, 26f),
                $"<b>Trendeki Yolcular:</b>   <color={trainSeatColor}><b>{TotalBoardedCount} / {capacity}</b></color> <color=#aabbcc><size=14>koltuk</size></color>",
                _textStyle);

            GUI.Label(new Rect(x + 14f, y + 138f, w - 28f, 48f),
                $"<b>Yolcu Sabrı:</b> <color=#ffee99><size=15>{BuildPatienceSummary()}</size></color>",
                _textStyle);
        }
    }
}
