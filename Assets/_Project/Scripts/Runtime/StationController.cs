using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using IronCaravan.Collections;
using IronCaravan.Simulation;

namespace IronCaravan.Runtime
{
    // Şehir peronunda yolcu binişini (PlatformQueue + ObjectPool) ve telgraf olaylarını yönetir.
    public sealed class StationController : MonoBehaviour
    {
        private struct WaitingVisual
        {
            public Passenger Passenger;
            public GameObject Visual;
            public bool InUse;
        }

        [Header("Station Data")]
        [SerializeField] private StationDefinition stationDefinition;
        [SerializeField] private LocomotiveController locomotive;

        [Header("Platform Visual Settings")]
        [SerializeField] private float platformX = -2.2f;
        [SerializeField] private float passengerSpacing = 1.2f;

        private PlatformQueue _platformQueue;
        private TelegraphFeed _telegraphFeed;
        private ObjectPool<GameObject> _passengerPool;

        // Her karede bellek ayırmamak için sabit boyutlu diziler (Zero-GC)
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

            _telegraphFeed.Send("Steppe Station is open. Welcome aboard!");
        }

        private void OnDestroy()
        {
            if (_panelBg != null) Destroy(_panelBg);
            if (_borderGoldTex != null) Destroy(_borderGoldTex);
        }

        // Telgraf olayına OnEnable içinde abone ol
        private void OnEnable()
        {
            if (_telegraphFeed != null)
            {
                _telegraphFeed.OnMessageDelivered += HandleTelegraphMessage;
            }
        }

        // Bellek sızıntısını önlemek için OnDisable içinde aboneliği kapat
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

            // Bekleyen telgraf mesajlarını FIFO sırasıyla teslim et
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
                    _telegraphFeed.Send($"{disembarkable} passengers onboard! Press [F] to disembark (+{disembarkable * MarketBoard.PassengerTicketReward} Gold)!");
                else
                    _telegraphFeed.Send("Train docked! Press [E] to call passengers (RingQueue) and [F] to board.");
            }
            _wasAtStation = atStationNow;

            // Sabrı tükenen yolcuları iptal bayrağıyla işaretle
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
                _telegraphFeed.Send("Platform is full!");
                return;
            }

            float patience = stationDefinition != null ? stationDefinition.PassengerPatience : 20f;
            string pName = $"Guest #{_nextPassengerNumber++}";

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
                _telegraphFeed.Send("Dock at one of the 5 city platforms to board or disembark passengers!");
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
                TrackEditorController.SharedMarket?.AddGold(earned, $"{arrivingCount} Guests -> {cityName}");
                _telegraphFeed.Send($"{arrivingCount} passengers disembarked at {cityName}! Earned +{earned} Gold!");
                return;
            }

            // 2. SONRA: Mevcut perondaki sıradaki yolcuyu trene bindir (FIFO + Kapasite kontrolü)
            int capacity = locomotive != null ? locomotive.PassengerCapacity : 0;
            if (capacity == 0)
            {
                _telegraphFeed.Send("No Passenger Wagon! Press [2] to attach one (50 Gold · 4 seats).");
                return;
            }

            if (TotalBoardedCount >= capacity)
            {
                _telegraphFeed.Send($"All seats full ({TotalBoardedCount}/{capacity})! Drive to another city and press [F] to disembark!");
                return;
            }

            if (_platformQueue.TryBoardNext(currentTime, out Passenger boarded))
            {
                ReleaseVisualForPassenger(boarded);
                _boardedByOriginCity[cityIdx]++;
                _telegraphFeed.Send($"{boarded.Name} boarded from {cityName} ({TotalBoardedCount}/{capacity} · RingQueue FIFO) -> +30 Gold at next city!");
            }
            else
            {
                _telegraphFeed.Send("No passengers waiting. Press [E] to call passengers onto the platform.");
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
                    p.Cancel(); // İptal bayrağı; binişte otomatik atlanır
                    _passengerPool.Release(_waitingVisuals[i].Visual);
                    _waitingVisuals[i].Passenger = null;
                    _waitingVisuals[i].Visual = null;
                    _waitingVisuals[i].InUse = false;
                    _waitingCount--;
                    _cancelledCount++;
                    _telegraphFeed.Send($"{p.Name} lost patience and left (Lazy Cancellation Flag).");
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

        // Teslim edilen telgraf mesajlarını alan doğrudan C# event dinleyicisi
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

            Debug.Log($"<color=cyan>[Telegraph]</color> {message}");
            TrackEditorController.PushBigBanner($"TELEGRAPH (RingQueue): {message}", isWarning: false, isSuccess: false, duration: 1.8f);
        }

        // İlk kez oynayan kişiye eş zamanlı olarak sıradaki adımı söyler
        private string GetCurrentTutorialStep()
        {
            int capacity = locomotive != null ? locomotive.PassengerCapacity : 0;

            if (locomotive != null && locomotive.IsCaravanSplit)
                return "⚠️ COUPLING SEVERED! Reverse with [S] to recouple detached wagons (DoublyLinkedList.Concat)!";

            if (capacity == 0 && (locomotive == null || locomotive.CargoCapacity == 0))
                return "🎯 STEP 1: Press [2] Passenger Wagon (50 Gold) or [1] Cargo Wagon (80 Gold)!";

            if (!IsTrainAtStation && TotalBoardedCount == 0)
                return "🎯 STEP 2: Hold [W] to pull into Millhaven platform!";

            if (_waitingCount == 0 && TotalBoardedCount == 0 && capacity > 0)
                return "🎯 STEP 3: Press [E] to summon passengers (RingQueue FIFO), [F] to board (+30 Gold/guest)!";

            if (_waitingCount > 0 && TotalBoardedCount < capacity)
                return "🎯 STEP 4: Press [F] to board passengers and deliver them to the next city!";

            return "✅ [P] Market & Orders | [W/S] Transport passengers (+30 Gold) & cargo between cities!";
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
                _patienceBuilder.Append(p.Name).Append(": ").Append(remaining).Append("s");
                shown++;

                if (shown >= 3) break;
            }

            return shown == 0 ? "No guests waiting." : _patienceBuilder.ToString();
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
                ? $"{SteppeTrackNetwork.CityNames[nearCity].ToUpper()} PLATFORM"
                : "STEPPE RAILWAY";
            GUI.Label(new Rect(x + 14f, y + 10f, w - 28f, 28f), activeStationTitle, _headerStyle);

            string dockStatus = nearCity < 0
                ? "<color=#ffdd66>Dock at a city platform for passengers</color>"
                : (DisembarkablePassengersCount > 0
                    ? $"<color=#ffeb55><b>▶ PRESS [F] TO DISEMBARK {DisembarkablePassengersCount} GUESTS! (+{DisembarkablePassengersCount * MarketBoard.PassengerTicketReward} Gold)</b></color>"
                    : "<color=#66ff88><b>[E] Call Guest (Queue)  ·  [F] Board / Drop</b></color>");

            GUI.Label(new Rect(x + 14f, y + 40f, w - 28f, 26f), dockStatus, _textStyle);
            GUI.DrawTexture(new Rect(x + 14f, y + 70f, w - 28f, 1f), _borderGoldTex);

            GUI.Label(new Rect(x + 14f, y + 78f, w - 28f, 26f),
                $"<b>Platform Queue:</b>  <color=#88ddff><b>{_waitingCount}</b></color>   <color=#8899aa><size=13>(Pool: {_passengerPool.AvailableCount})</size></color>",
                _textStyle);

            string trainSeatColor = TotalBoardedCount > 0 ? "#66ff88" : "#ffdd66";
            GUI.Label(new Rect(x + 14f, y + 108f, w - 28f, 26f),
                $"<b>Guests Onboard:</b>  <color={trainSeatColor}><b>{TotalBoardedCount} / {capacity}</b></color> <color=#aabbcc><size=14>seats</size></color>",
                _textStyle);

            GUI.Label(new Rect(x + 14f, y + 138f, w - 28f, 48f),
                $"<b>Patience:</b> <color=#ffee99><size=15>{BuildPatienceSummary()}</size></color>",
                _textStyle);
        }
    }
}
