using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using IronCaravan.Simulation;
using IronCaravan.Collections;

namespace IronCaravan.Runtime
{
    // Oyuncu girdisi, 3D görseller ve saf C# TrainChain simülasyonu arasında köprü kuran ince MonoBehaviour.
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LocomotiveController : MonoBehaviour
    {
        [Header("Movement & Mass Settings")]
        [SerializeField] private float baseSpeed = 28f;          // Lokomotifin boş taban hızı (m/s)
        [SerializeField] private float acceleration = 16f;       // [W/S] hızlanma ivmesi
        [SerializeField] private float braking = 38f;            // Tuşu bırakınca yavaşlama freni
        [SerializeField] private float reverseBraking = 60f;     // Ters yöne basınca ani frenleme
        [SerializeField] private float currentDistance = 0f;     // Trenin aktif ray üzerindeki mevcut metresi
        [SerializeField] private float wagonSpacing = 4.0f;      // Her iki vagon arasındaki mesafe (metre)
        [SerializeField] private int seatsPerPassengerWagon = 4; // Her Yolcu Vagonunun yolcu koltuk kapasitesi
        [SerializeField] private int cargoCapacityPerWagon = 10; // Her Kargo Vagonunun yük kapasitesi (ton)

        [Header("Track & Canyon Bounds")]
        [SerializeField] private float minDistance = -10f;       // Başlangıç istasyonu geri tampon sınırı
        [SerializeField] private float canyonStopDistance = 56f; // Köprü kurulmadan trenin durduğu uçurum kenarı
        [SerializeField] private float maxDistance = 490f;       // Ray sonu üst mesafe sınırı

        [Header("Wagon Prefabs")]
        [SerializeField] private GameObject cargoWagonPrefab;
        [SerializeField] private GameObject armoredWagonPrefab;
        [SerializeField] private GameObject passengerWagonPrefab;

        [Header("Camera Settings")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Vector3 cameraOffset = new Vector3(15f, 22f, -15f); // İzometrik kamera açısı ve yüksekliği

        [Header("Cached References")]
        [SerializeField] private Rigidbody rb;

        private TrainChain _trainChain;

        private readonly List<(DLNode<WagonState> Node, WagonView View)> _activeWagons = new();
        private DoublyLinkedList<WagonState> _detachedChain = null;
        private readonly List<(DLNode<WagonState> Node, WagonView View)> _detachedWagons = new();

        private string _statusMessage = "Caravan ready.";
        private float _verticalInput;
        private float _currentSpeed = 0f;

        // 10 saniyelik geri sarma için Zero-GC kayıt yapısı (50 Hz x 10 sn = 500 kare)
        private struct TimeSnapshot
        {
            public float Distance;
            public float Speed;
            public int Health;
            public bool WasSplit;
        }

        private readonly RingBuffer<TimeSnapshot> _timeCompass = new RingBuffer<TimeSnapshot>(500);
        private bool _isRewinding = false;

        // Tuz fırtınasında ilerlemek için gereken minimum hız (m/s); altındaysa [X] ile vagon bırakılır
        public const float StormMinSpeedRequired = 27f;
        private bool _saltStormActive = false;
        private bool _saltStormTriggeredOnRoute = false;
        private float _stormShelterDistance = 0f;
        private GameObject _stormShelterVisual;
        private bool _hasBoughtFirstPassengerWagon = false;

        // Trenin can barı ayarları: taban 100 HP + her [3] Zırhlı Vagon için +50 Max HP
        public const int BaseMaxHealth = 100;
        public const int BonusHealthPerArmoredWagon = 50;
        public int MaxHealth => BaseMaxHealth + (ArmoredWagonCount * BonusHealthPerArmoredWagon);
        public int CurrentHealth { get; private set; } = BaseMaxHealth;
        public bool IsGameOver { get; private set; } = false;
        public int RouteChangeCounter { get; private set; } = 0;
        private int _lastRepairedCity = 0;

        // Okunaklı koyu arayüz stilleri (Bir kez oluşturulur - Zero-GC)
        private Texture2D _panelBg;
        private Texture2D _borderGoldTex;
        private Texture2D _barBgTex;
        private Texture2D _barFillTex;
        private Texture2D _stormHazeTex;
        private Texture2D _gameOverDimTex;
        private Texture2D _restartBtnTex;
        private Texture2D _rescueBtnTex;
        private Texture2D _disabledBtnTex;
        private bool _stylesReady = false;
        private GUIStyle _headerStyle;
        private GUIStyle _textStyle;
        private GUIStyle _speedTextStyle;
        private GUIStyle _gameOverTitleStyle;

        public float CurrentDistance => currentDistance;
        public float CurrentSpeed => _currentSpeed;
        public int WagonCount => _trainChain != null ? _trainChain.WagonCount : 1;
        public bool IsCaravanSplit => _detachedChain != null && _detachedChain.Count > 0;
        public bool IsRewinding => _isRewinding;
        public int TimeCompassRecords => _timeCompass.Count;
        public bool IsBlockedByCanyon { get; private set; }
        public bool IsAtRouteGoal => currentDistance >= SteppeTrackNetwork.TotalRouteLength - 6f;
        public bool IsSaltStormActive => _saltStormActive;
        public bool IsStalledByStorm => _saltStormActive && !CanMoveInStorm;
        public bool CanMoveInStorm => !_saltStormActive || EffectiveSpeed >= StormMinSpeedRequired || IsCaravanSplit;
        public float DistanceToStormShelter => _saltStormActive ? Mathf.Max(0f, _stormShelterDistance - currentDistance) : 0f;
        public int AttachedWagonCount => _activeWagons.Count;
        public bool MustBuyFirstPassengerWagon => !_hasBoughtFirstPassengerWagon && PassengerCapacity == 0;

        // Bağlı Zırhlı Vagon sayısı (Her biri +50 Max HP ve top savunması sağlar!)
        public int ArmoredWagonCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _activeWagons.Count; i++)
                {
                    if (_activeWagons[i].Node.Value.Name.Contains("Zırhlı")) count++;
                }
                return count;
            }
        }

        public bool HasArmoredWagon => ArmoredWagonCount > 0;

        public Vector3 GetArmoredTurretPosition()
        {
            Transform turret = GetArmoredTurretTransform();
            if (turret != null) return turret.position;
            return transform.position + new Vector3(0f, 1.5f, 0f);
        }

        public Transform GetArmoredTurretTransform()
        {
            for (int i = 0; i < _activeWagons.Count; i++)
            {
                if (_activeWagons[i].Node.Value.Name.Contains("Zırhlı") && _activeWagons[i].View != null)
                {
                    Transform found = _activeWagons[i].View.transform.Find("CannonTurret");
                    return found != null ? found : _activeWagons[i].View.transform;
                }
            }
            return null;
        }

        public void TriggerBanditCutCoupling()
        {
            SplitCaravanVisual();
        }

        public void BuyCargoWagonFromUI()
        {
            AttachWagonVisual(cargoWagonPrefab, "Kargo Vagonu");
        }

        // Haydut ateşi isabet ettiğinde trenin canını azaltır; 0 olunca Oyun Biter!
        public void TakeBanditDamage(int amount)
        {
            if (IsGameOver || amount <= 0) return;
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            if (CurrentHealth == 0)
            {
                IsGameOver = true;
                _currentSpeed = 0f;
                _statusMessage = "CARAVAN STOPPED! Game over.";
            }
        }

        // [M] Haritasından yeni rota seçildiğinde treni mevcut şehirden yeni hatta başlatır ve hemen o yöne çevirir!
        public void StartNewRouteFromCurrentCity()
        {
            currentDistance = 0f;
            _currentSpeed = 0f;
            IsBlockedByCanyon = false;
            _saltStormActive = false;
            _saltStormTriggeredOnRoute = false;
            RouteChangeCounter++;
            if (_stormShelterVisual != null) _stormShelterVisual.SetActive(false);

            SteppeTrackNetwork.SampleActiveRoute(0f, out Vector3 locoPos, out Quaternion locoRot);
            transform.SetPositionAndRotation(locoPos, locoRot);
            if (_trainChain != null)
            {
                _trainChain.UpdateDistances(0f);
                for (int i = 0; i < _activeWagons.Count; i++)
                {
                    if (_activeWagons[i].View != null)
                        _activeWagons[i].View.SetDistance(_activeWagons[i].Node.Value.Distance);
                }
            }

            _statusMessage = $"Route set -> {TrackEditorController.SelectedCityName}!";
            TrackEditorController.PushBigBanner(
                $"ROUTE SET (Dijkstra): Track switched to {TrackEditorController.SelectedCityName.ToUpper()}! Check [P] Market & guests before driving.",
                isWarning: false, isSuccess: false, duration: 2.2f);
        }

        /* ---------------------------------------------------------------------
           Aktif kargo vagonlarından hesaplanan toplam yük kapasitesi.
           Bağlı her Kargo Vagonu (+10 ton) yük kapasitesi sağlar.
           --------------------------------------------------------------------- */
        public int CargoCapacity
        {
            get
            {
                int totalCargo = 0;
                for (int i = 0; i < _activeWagons.Count; i++)
                {
                    if (_activeWagons[i].Node.Value.Name.Contains("Kargo"))
                    {
                        totalCargo += cargoCapacityPerWagon;
                    }
                }
                return totalCargo;
            }
        }

        /* ---------------------------------------------------------------------
           Aktif yolcu vagonlarından hesaplanan toplam koltuk kapasitesi.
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
           Eklenen vagon ağırlığına göre azalan dinamik azami hız.
           - Kargo / Yolcu vagonu: Her biri hızı 1 düşürür (-1)
           - Zırhlı vagon: Çelik zırhı ağır olduğu için hızı 2 düşürür (-2)
           - TUZ FIRTINASI: Fırtınada ilerlemek için en az 27 m/s hız gerekir!
             Altındaysan tren durur; [X] ile vagon koparıp hafifleyince 20m
             ilerideki 3D SIĞINAĞA ulaşıp fırtınayı bitirirsin!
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
                return Mathf.Max(8f, baseSpeed - totalWeightDrag);
            }
        }

        private void Awake()
        {
            if (rb == null) rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            if (mainCamera == null) mainCamera = Camera.main;

            // Oyun her başladığında kesin olarak Değirmenköy (0 -> 1) başlangıcına sıfırla!
            SteppeTrackNetwork.ResetToDefaultRoute();
            currentDistance = 0f;
            _currentSpeed = 0f;
            IsBlockedByCanyon = false;
            _saltStormActive = false;
            _saltStormTriggeredOnRoute = false;
            _hasBoughtFirstPassengerWagon = false;
            CurrentHealth = MaxHealth;
            IsGameOver = false;
            RouteChangeCounter = 0;
            _lastRepairedCity = 0;
            CreateStormShelterVisual();
            SteppeTrackNetwork.SampleActiveRoute(0f, out Vector3 startPos, out Quaternion startRot);
            transform.SetPositionAndRotation(startPos, startRot);

            _trainChain = new TrainChain(wagonSpacing);

            _panelBg = new Texture2D(1, 1);
            _panelBg.SetPixel(0, 0, new Color(0.08f, 0.11f, 0.16f, 0.94f));
            _panelBg.Apply();

            _borderGoldTex = new Texture2D(1, 1);
            _borderGoldTex.SetPixel(0, 0, new Color(0.85f, 0.65f, 0.24f, 0.95f));
            _borderGoldTex.Apply();

            _barBgTex = new Texture2D(1, 1);
            _barBgTex.SetPixel(0, 0, new Color(0.18f, 0.20f, 0.25f, 1f));
            _barBgTex.Apply();

            _barFillTex = new Texture2D(1, 1);
            _barFillTex.SetPixel(0, 0, new Color(0.95f, 0.62f, 0.18f, 1f));
            _barFillTex.Apply();

            _stormHazeTex = new Texture2D(1, 1);
            _stormHazeTex.SetPixel(0, 0, new Color(0.88f, 0.80f, 0.64f, 0.28f));
            _stormHazeTex.Apply();

            _gameOverDimTex = new Texture2D(1, 1);
            _gameOverDimTex.SetPixel(0, 0, new Color(0.06f, 0.02f, 0.02f, 0.86f));
            _gameOverDimTex.Apply();

            _restartBtnTex = new Texture2D(1, 1);
            _restartBtnTex.SetPixel(0, 0, new Color(0.62f, 0.20f, 0.18f, 1f));
            _restartBtnTex.Apply();

            _rescueBtnTex = new Texture2D(1, 1);
            _rescueBtnTex.SetPixel(0, 0, new Color(0.76f, 0.50f, 0.12f, 1f));
            _rescueBtnTex.Apply();

            _disabledBtnTex = new Texture2D(1, 1);
            _disabledBtnTex.SetPixel(0, 0, new Color(0.24f, 0.24f, 0.28f, 0.9f));
            _disabledBtnTex.Apply();
        }

        private void OnDestroy()
        {
            if (_panelBg != null) Destroy(_panelBg);
            if (_borderGoldTex != null) Destroy(_borderGoldTex);
            if (_barBgTex != null) Destroy(_barBgTex);
            if (_barFillTex != null) Destroy(_barFillTex);
            if (_stormHazeTex != null) Destroy(_stormHazeTex);
            if (_gameOverDimTex != null) Destroy(_gameOverDimTex);
            if (_restartBtnTex != null) Destroy(_restartBtnTex);
            if (_rescueBtnTex != null) Destroy(_rescueBtnTex);
            if (_disabledBtnTex != null) Destroy(_disabledBtnTex);
        }

        // Zaman Pusulası kayıtlarını sabit 50 Hz FixedUpdate'te kaydeder ve geri sarar
        private void FixedUpdate()
        {
            if (TrackEditorController.IsMenuOpen) return;

            if (_isRewinding)
            {
                if (_timeCompass.TryPopBack(out TimeSnapshot snap))
                {
                    currentDistance = snap.Distance;
                    _currentSpeed = snap.Speed;
                    // Zamanı geri sararken kaybettiğin CAN (HP) da geri gelir!
                    CurrentHealth = Mathf.Clamp(snap.Health, 1, MaxHealth);

                    // Geri sarma sırasında kopmuş vagonları tekrar yerine bağlar
                    if (!snap.WasSplit && IsCaravanSplit)
                    {
                        ForceRecoupleFromTimeCompass();
                    }
                }
            }
            else
            {
                _timeCompass.PushBack(new TimeSnapshot
                {
                    Distance = currentDistance,
                    Speed = _currentSpeed,
                    Health = CurrentHealth,
                    WasSplit = IsCaravanSplit
                });
            }
        }

        private void ForceRecoupleFromTimeCompass()
        {
            if (!IsCaravanSplit) return;

            _trainChain.Recouple(_detachedChain);
            _detachedChain = null;
            _activeWagons.AddRange(_detachedWagons);
            _detachedWagons.Clear();
            SyncHierarchyOrder();
            _statusMessage = "⏳ Time Compass (RingBuffer): Detached wagons restored!";
        }

        private void Update()
        {
            // Oyun bittiyse (Can 0) veya Menü açıkken tren tuşlarını durdur
            if (IsGameOver || TrackEditorController.IsMenuOpen)
            {
                _isRewinding = false;
                return;
            }

            // Herhangi bir şehre sağ salim ulaşınca tren otomatik tamir edilir!
            int nearCityNow = SteppeTrackNetwork.GetNearestCity(transform.position, 15f);
            if (nearCityNow >= 0 && nearCityNow != _lastRepairedCity)
            {
                _lastRepairedCity = nearCityNow;
                if (CurrentHealth < MaxHealth)
                {
                    CurrentHealth = MaxHealth;
                    TrackEditorController.PushBigBanner($"✓ CITY REPAIR: Train armor fully restored ({MaxHealth}/{MaxHealth} HP)!", isSuccess: true, duration: 3.5f);
                }
            }

            // Klavye girdilerini Update içinde okur
            _verticalInput = 0f;
            _isRewinding = false;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                // Sol Shift basılı tutulunca RingBuffer ile 10 sn'ye kadar geri sarar
                if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)
                {
                    _isRewinding = true;
                    _statusMessage = $"REWINDING ({_timeCompass.Count / 50f:F1}s)";
                    return;
                }

                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                    _verticalInput = 1f;
                else if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                    _verticalInput = -1f;

                if (keyboard.digit1Key.wasPressedThisFrame)
                    AttachWagonVisual(cargoWagonPrefab, "Kargo Vagonu");

                if (keyboard.digit2Key.wasPressedThisFrame)
                {
                    AttachWagonVisual(passengerWagonPrefab, "Yolcu Vagonu");
                    if (PassengerCapacity > 0) _hasBoughtFirstPassengerWagon = true;
                }

                if (keyboard.digit3Key.wasPressedThisFrame)
                    InsertArmoredWagonInMiddleVisual();

                if (keyboard.digit4Key.wasPressedThisFrame)
                    RemoveLastWagonVisual();

                if (keyboard.digit5Key.wasPressedThisFrame)
                    RemoveArmoredWagonFromMiddleVisual();

                // [C]: Vagonları bağlı liste MergeSort ile yerinde sıralar
                if (keyboard.cKey.wasPressedThisFrame)
                    AutoArrangeWagonsVisual();

                // [X]: Fırtınada hafiflemek için arka vagonları SplitAfter ile ayırır
                if (keyboard.xKey.wasPressedThisFrame)
                    SplitCaravanVisual();

                // [T]: Tuz Fırtınasını anında başlat / test et (20m ileride 3D Sığınak çıkar!)
                if (keyboard.tKey.wasPressedThisFrame && !_saltStormActive)
                    StartSaltStorm();
            }

            // Canlı Tuz Fırtınası: 20m ilerideki 3D Sığınağa ulaşınca fırtına biter!
            if (_saltStormActive)
            {
                if (currentDistance >= _stormShelterDistance - 1.5f)
                {
                    _saltStormActive = false;
                    if (_stormShelterVisual != null) _stormShelterVisual.SetActive(false);

                    string doneMsg = IsCaravanSplit
                        ? "✓ SHELTER REACHED — STORM CLEARED! Reverse with [S] to recouple detached wagons (DoublyLinkedList.Concat)!"
                        : "✓ SHELTER REACHED — STORM CLEARED! Safe to continue driving!";
                    TrackEditorController.PushBigBanner(doneMsg, isSuccess: true, duration: 5.5f);
                    _statusMessage = "Storm cleared at shelter!";
                }
            }
            else if (!_saltStormTriggeredOnRoute &&
                     SteppeTrackNetwork.ActiveRouteHasSaltStormZone &&
                     currentDistance > SteppeTrackNetwork.TotalRouteLength * 0.30f &&
                     currentDistance < SteppeTrackNetwork.TotalRouteLength * 0.62f)
            {
                _saltStormTriggeredOnRoute = true;
                StartSaltStorm();
            }

            if (PassengerCapacity > 0) _hasBoughtFirstPassengerWagon = true;

            // Başlangıçta ilk 1 Yolcu Vagonunu almadan yola çıkmaya izin verme (öğretici ilk adım!)
            if (MustBuyFirstPassengerWagon && _verticalInput != 0f)
            {
                _verticalInput = 0f;
                _currentSpeed = 0f;
                TrackEditorController.PushBigBanner(
                    "REQUIRED STEP 1: Press [2] to attach a Passenger Wagon (50 Gold · DoublyLinkedList.AddLast) first!",
                    isWarning: true);
            }

            // Tuz Fırtınası: Hız eşiğinin (27 m/s) altındaysan tren fırtınada DURUR ve ileri gidemez!
            if (_saltStormActive && !CanMoveInStorm)
            {
                _verticalInput = 0f;
                _currentSpeed = Mathf.MoveTowards(_currentSpeed, 0f, reverseBraking * Time.deltaTime);
            }

            // Seri hızlanma ve keskin frenleme (ters yöne basınca anında frenler)
            float targetSpeed = _verticalInput * EffectiveSpeed;
            bool isReversingAgainstMotion = _verticalInput != 0f && _currentSpeed != 0f && Mathf.Sign(_verticalInput) != Mathf.Sign(_currentSpeed);
            float rate = isReversingAgainstMotion ? reverseBraking : (_verticalInput != 0f ? acceleration : braking);
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, targetSpeed, rate * Time.deltaTime);

            if (_currentSpeed != 0f)
            {
                currentDistance += _currentSpeed * Time.deltaTime;

                // Aktif rota Kanyon Köprüsünden geçiyorsa ve o kanyonun köprüsü henüz kurulmadıysa kenarda dur!
                float routeMax = SteppeTrackNetwork.TotalRouteLength;
                int canyonIdx = SteppeTrackNetwork.ActiveRouteCanyonIndex;
                bool blockedByCanyon = SteppeTrackNetwork.ActiveRouteUsesCanyonBridge && !TrackEditorController.IsBridgeBuilt(canyonIdx);
                float currentMax = blockedByCanyon ? Mathf.Min(routeMax, SteppeTrackNetwork.CanyonStopDistanceOnRoute) : routeMax;

                if (currentDistance > currentMax)
                {
                    currentDistance = currentMax;
                    _currentSpeed = 0f;
                    if (blockedByCanyon)
                    {
                        if (!IsBlockedByCanyon)
                        {
                            TrackEditorController.ShowFirstTimeHazardPopup(
                                "canyon",
                                "CANYON GAP — BRIDGE BROKEN! (ArrayStack + BFS)",
                                "<color=#ffdd66><b>The canyon bridge ahead is destroyed, so the train stopped at the edge!</b></color>\n\n" +
                                "• <b>Build Bridge ([K]):</b> Press <b>[K]</b> or click <b>[Bridge [K]!]</b> above. Lay tracks around rocks using <b>ArrayStack Undo/Redo [Z/Y]</b> — <b>BFS</b> validates the path!\n\n" +
                                "• <b>Detour ([M]):</b> Or open the <b>[Map [M]]</b> and reroute via Saltplain with Dijkstra."
                            );
                            TrackEditorController.PushBigBanner(
                                "CANYON BRIDGE BROKEN! Press [K] to open the Track Editor (ArrayStack Undo/Redo + BFS), or detour via [M]!",
                                isWarning: true);
                        }
                        IsBlockedByCanyon = true;
                        _statusMessage = "Bridge broken! Press [K] or [M]!";
                    }
                    else
                    {
                        IsBlockedByCanyon = false;
                        _statusMessage = $"Arrived at {TrackEditorController.SelectedCityName}!";
                    }
                }
                else
                {
                    IsBlockedByCanyon = false;
                    if (currentDistance < 0f)
                    {
                        currentDistance = 0f;
                        _currentSpeed = 0f;
                    }
                }
            }
            else if (TrackEditorController.IsBridgeBuilt(SteppeTrackNetwork.ActiveRouteCanyonIndex))
            {
                IsBlockedByCanyon = false;
            }
        }

        public void StartSaltStorm()
        {
            _saltStormActive = true;
            _stormShelterDistance = Mathf.Min(SteppeTrackNetwork.TotalRouteLength - 12f, currentDistance + 25f);

            // 3D Fırtına Sığınağını tam 20 metre ileride rayın üstüne yerleştir!
            if (_stormShelterVisual != null)
            {
                SteppeTrackNetwork.SampleActiveRoute(_stormShelterDistance, out Vector3 sPos, out Quaternion sRot);
                _stormShelterVisual.transform.SetPositionAndRotation(new Vector3(sPos.x, 0f, sPos.z), sRot);
                _stormShelterVisual.SetActive(true);
            }

            // İlk Tuz Fırtınasında oyunu durdurup tam ortada net hayatta kalma rehberi göster!
            TrackEditorController.ShowFirstTimeHazardPopup(
                "storm",
                "SALT STORM! (DoublyLinkedList SplitAfter / Concat)",
                "<color=#ffdd66><b>A fierce Salt Storm hit! You need at least 27 m/s effective speed to push through.</b></color>\n\n" +
                "• <b>If Stalled:</b> Your train is too heavy! Press <b>[X]</b> to split rear wagons in <b>O(1) (SplitAfter)</b> and regain speed.\n\n" +
                "• <b>Enter Shelter:</b> Drive 25m ahead with <b>[W]</b> into the green 3D <b>STORM SHELTER</b> to clear the storm!\n\n" +
                "• <b>Recouple:</b> Once clear, reverse with <b>[S]</b> to recouple your wagons in <b>O(1) (Concat)</b>!"
            );

            if (!CanMoveInStorm)
            {
                _currentSpeed = 0f;
                _statusMessage = "STORM STALL! Press [X] to split wagons -> enter Shelter!";
            }
            else
            {
                _statusMessage = "SALT STORM! Speed OK — drive 25m to the green Shelter!";
            }
        }

        // Zero-GC: Oyun başında 1 kez oluşturulan 3D Fırtına Sığınağı tüneli (fırtınada 20m ileride açılır!)
        private void CreateStormShelterVisual()
        {
            if (_stormShelterVisual != null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material matWall   = new Material(shader) { color = new Color(0.32f, 0.35f, 0.38f) };
            Material matRoof   = new Material(shader) { color = new Color(0.16f, 0.58f, 0.30f) };
            Material matBeacon = new Material(shader) { color = new Color(0.35f, 1.00f, 0.55f) };

            _stormShelterVisual = new GameObject("StormShelter_3D");

            // Sol ve sağ kemer duvarlar (tren ortasından rahatça geçer!)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = "ShelterWall";
                wall.transform.parent = _stormShelterVisual.transform;
                wall.transform.localPosition = new Vector3(side * 1.95f, 1.5f, 0f);
                wall.transform.localScale = new Vector3(0.45f, 3.0f, 7.5f);
                Destroy(wall.GetComponent<Collider>());
                wall.GetComponent<MeshRenderer>().sharedMaterial = matWall;
            }

            // Yeşil sığınak çatısı + parlak fener kubbesi
            GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "ShelterRoof";
            roof.transform.parent = _stormShelterVisual.transform;
            roof.transform.localPosition = new Vector3(0f, 3.15f, 0f);
            roof.transform.localScale = new Vector3(4.6f, 0.45f, 8.0f);
            Destroy(roof.GetComponent<Collider>());
            roof.GetComponent<MeshRenderer>().sharedMaterial = matRoof;

            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "ShelterBeacon";
            beacon.transform.parent = _stormShelterVisual.transform;
            beacon.transform.localPosition = new Vector3(0f, 3.9f, 0f);
            beacon.transform.localScale = new Vector3(1.2f, 1.2f, 1.2f);
            Destroy(beacon.GetComponent<Collider>());
            beacon.GetComponent<MeshRenderer>().sharedMaterial = matBeacon;

            // Üstünde net 3D "SIĞINAK" tabelası
            GameObject labelObj = new GameObject("ShelterLabel");
            labelObj.transform.parent = _stormShelterVisual.transform;
            labelObj.transform.localPosition = new Vector3(0f, 5.2f, 0f);
            labelObj.transform.rotation = Quaternion.Euler(36f, -40f, 0f);
            TextMesh tm = labelObj.AddComponent<TextMesh>();
            tm.text = "STORM SHELTER";
            tm.fontSize = 54;
            tm.characterSize = 0.14f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.fontStyle = FontStyle.Bold;
            tm.color = new Color(0.55f, 1f, 0.65f);

            _stormShelterVisual.SetActive(false);
        }

        private void LateUpdate()
        {
            // Lokomotif ve vagonların 3D konumlarını aktif kavisli rayda günceller
            SteppeTrackNetwork.SampleActiveRoute(currentDistance, out Vector3 locoPos, out Quaternion locoRot);
            transform.SetPositionAndRotation(locoPos, locoRot);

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

            // Geniş ve yüksek açılı (46°) izometrik kamera: tren, tüm vagonlar ve her iki yandaki haydutlar %100 görünür!
            if (mainCamera != null)
            {
                Vector3 activeOffset = BanditWaveController.IsWaveActive
                    ? new Vector3(cameraOffset.x + 2f, cameraOffset.y + 4f, cameraOffset.z - 2f)
                    : cameraOffset;
                Vector3 targetCamPos = locoPos + activeOffset;
                mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, targetCamPos, Time.deltaTime * 8f);
                mainCamera.transform.rotation = Quaternion.Euler(46f, -40f, 0f);
            }
        }

        private static string WagonDisplayEn(string internalName)
        {
            if (internalName.Contains("Zırhlı")) return "Armored Wagon";
            if (internalName.Contains("Yolcu"))  return "Passenger Wagon";
            return "Cargo Wagon";
        }

        private void AttachWagonVisual(GameObject prefabToSpawn, string name)
        {
            int cost = name.Contains("Yolcu") ? MarketBoard.PassengerWagonCost : MarketBoard.CargoWagonCost;
            string enName = WagonDisplayEn(name);
            var market = TrackEditorController.SharedMarket;
            if (market != null && !market.TrySpendGold(cost, enName))
            {
                _statusMessage = $"Not enough Gold! {enName} costs {cost}g (Have: {market.Gold}g).";
                return;
            }

            var node = _trainChain.AttachWagon(name);
            var view = SpawnWagonObject(prefabToSpawn, name, node.Value.Distance);

            _activeWagons.Add((node, view));
            SyncHierarchyOrder();
            _statusMessage = $"{enName} attached (-{cost}g · AddLast).";
        }

        private void InsertArmoredWagonInMiddleVisual()
        {
            int cost = MarketBoard.ArmoredWagonCost;
            var market = TrackEditorController.SharedMarket;
            if (market != null && !market.TrySpendGold(cost, "Armored Wagon"))
            {
                _statusMessage = $"Not enough Gold! Armored costs {cost}g (Have: {market.Gold}g).";
                return;
            }

            var (node, insertIdx) = _trainChain.InsertArmoredInMiddle("Zırhlı Vagon");
            if (node == null) return;

            var view = SpawnWagonObject(armoredWagonPrefab != null ? armoredWagonPrefab : cargoWagonPrefab, "Zırhlı Vagon", node.Value.Distance);

            if (insertIdx >= 0 && insertIdx <= _activeWagons.Count)
                _activeWagons.Insert(insertIdx, (node, view));
            else
                _activeWagons.Add((node, view));

            SyncHierarchyOrder();
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + BonusHealthPerArmoredWagon);
            _statusMessage = $"Armored inserted (-{cost}g · +{BonusHealthPerArmoredWagon} HP)!";
        }

        private void RemoveLastWagonVisual()
        {
            if (_activeWagons.Count == 0)
            {
                _statusMessage = "No wagons to detach.";
                return;
            }

            int lastIdx = _activeWagons.Count - 1;
            var lastItem = _activeWagons[lastIdx];
            string removedName = lastItem.Node.Value.Name;
            string enName = WagonDisplayEn(removedName);

            if (_trainChain.RemoveWagon(lastItem.Node))
            {
                if (lastItem.View != null) Destroy(lastItem.View.gameObject);
                _activeWagons.RemoveAt(lastIdx);
                SyncHierarchyOrder();

                int scrap = removedName.Contains("Zırhlı") ? MarketBoard.ArmoredWagonCost / 2
                          : removedName.Contains("Yolcu")  ? MarketBoard.PassengerWagonCost / 2
                          : MarketBoard.CargoWagonCost / 2;
                TrackEditorController.SharedMarket?.AddGold(scrap, $"{enName} scrap");
                CurrentHealth = Mathf.Min(CurrentHealth, MaxHealth);
                _statusMessage = $"{enName} removed (+{scrap}g scrap).";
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
                _statusMessage = "No Armored Wagon in middle.";
                return;
            }

            var item = _activeWagons[armoredIndex];
            if (_trainChain.RemoveWagon(item.Node))
            {
                if (item.View != null) Destroy(item.View.gameObject);
                _activeWagons.RemoveAt(armoredIndex);
                SyncHierarchyOrder();

                int scrap = MarketBoard.ArmoredWagonCost / 2;
                TrackEditorController.SharedMarket?.AddGold(scrap, "Armored Wagon scrap");
                CurrentHealth = Mathf.Min(CurrentHealth, MaxHealth);
                _statusMessage = $"Armored removed (+{scrap}g · Max HP: {MaxHealth}).";
            }
        }

        private void SplitCaravanVisual()
        {
            if (IsCaravanSplit)
            {
                _statusMessage = "Wagons detached! Reverse with [S] to recouple.";
                return;
            }

            if (_activeWagons.Count == 0)
            {
                _statusMessage = "No wagons to split.";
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

            _statusMessage = $"SplitAfter O(1)! Speed {EffectiveSpeed:F0} m/s. [S] to recouple.";
        }

        // Vagonları diziye kopyalamadan bağlı liste MergeSort ile düzenler
        private void AutoArrangeWagonsVisual()
        {
            if (_activeWagons.Count <= 1)
            {
                _statusMessage = "Need at least 2 wagons to sort.";
                return;
            }

            _trainChain.AutoArrange();

            var reordered = new List<(DLNode<WagonState> Node, WagonView View)>(_activeWagons.Count);
            for (var curr = _trainChain.Chain.Head.Next; curr != null; curr = curr.Next)
            {
                for (int i = 0; i < _activeWagons.Count; i++)
                {
                    if (_activeWagons[i].Node == curr)
                    {
                        reordered.Add(_activeWagons[i]);
                        break;
                    }
                }
            }

            _activeWagons.Clear();
            _activeWagons.AddRange(reordered);
            SyncHierarchyOrder();
            _statusMessage = "LinkedList MergeSort: Armored -> Guest -> Cargo!";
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
                _statusMessage = "Wagons recoupled (Concat O(1))!";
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
            if (_stylesReady && _headerStyle != null && _textStyle != null) return;

            _headerStyle = new GUIStyle
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                richText = true
            };
            _headerStyle.normal.textColor = new Color(1f, 0.86f, 0.36f);

            _textStyle = new GUIStyle
            {
                fontSize = 15,
                richText = true,
                wordWrap = true
            };
            _textStyle.normal.textColor = Color.white;

            _speedTextStyle = new GUIStyle
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            _speedTextStyle.normal.textColor = Color.white;

            _gameOverTitleStyle = new GUIStyle
            {
                fontSize = 30,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            _gameOverTitleStyle.normal.textColor = new Color(1f, 0.35f, 0.30f);

            _stylesReady = true;
        }

        private void DrawHudBox(Rect r)
        {
            GUI.DrawTexture(r, _borderGoldTex);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), _panelBg);
        }

        private void OnGUI()
        {
            // Oyun Bitti (Can 0) ekranı — tek tıkla yeniden başlat!
            if (IsGameOver)
            {
                GUI.color = Color.white;
                GUI.contentColor = Color.white;
                EnsureStyles();
                DrawGameOverScreen();
                return;
            }

            // Menü, Pazar veya Ray Editörü açıkken arka plan panellerini gizle (üst üste binmesin!)
            if (TrackEditorController.IsMenuOpen) return;

            GUI.color = Color.white;
            GUI.contentColor = Color.white;
            EnsureStyles();

            // Tuz Fırtınası aktifse ekranda kum/tuz tozu sis efekti göster!
            if (_saltStormActive && _stormHazeTex != null)
            {
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _stormHazeTex);
            }

            // SOL ÜST KONTROLLER: Haydut saldırısı sırasında gizlenir (at arabalarına tıklama alanı %100 açılır!)
            if (!BanditWaveController.IsWaveActive)
            {
                float x = 12f;
                float y = 12f;
                float w = 328f;
                float h = 266f;

                DrawHudBox(new Rect(x, y, w, h));

                GUI.Label(new Rect(x + 14, y + 8, w - 28, 26), "CONTROLS", _headerStyle);

                if (_isRewinding)
                    GUI.Label(new Rect(x + 14, y + 36, w - 28, 24), "<color=#66ffcc><b>TIME COMPASS (RingBuffer Rewind!)</b></color>", _textStyle);
                else if (_saltStormActive)
                    GUI.Label(new Rect(x + 14, y + 36, w - 28, 24), $"<color=#ffdd55><b>STORM! Shelter: {DistanceToStormShelter:F0}m ([X] Split)</b></color>", _textStyle);
                else if (IsCaravanSplit)
                    GUI.Label(new Rect(x + 14, y + 36, w - 28, 24), "<color=#ff6666><b>WAGONS SPLIT! Press [S] or [Shift]!</b></color>", _textStyle);
                else
                    GUI.Label(new Rect(x + 14, y + 36, w - 28, 24), $"<color=#aaddff>{_statusMessage}</color>", _textStyle);

                GUI.Label(new Rect(x + 14, y + 66, w - 28, 24), "<b>[W / S]</b>  Drive Forward / Reverse", _textStyle);
                GUI.Label(new Rect(x + 14, y + 90, w - 28, 24), "<b>[1]</b>  Cargo Wagon (80 Gold · 10t)", _textStyle);
                GUI.Label(new Rect(x + 14, y + 114, w - 28, 24), "<b>[2]</b>  Passenger Wagon (50 Gold · 4 Seats)", _textStyle);
                GUI.Label(new Rect(x + 14, y + 138, w - 28, 24), "<b>[3]</b>  Armored Wagon (120g · +50 HP & Gun)", _textStyle);
                GUI.Label(new Rect(x + 14, y + 162, w - 28, 24), "<b>[4 / 5]</b>  Detach   |   <b>[X]</b>  Split O(1)", _textStyle);
                GUI.Label(new Rect(x + 14, y + 186, w - 28, 24), "<b>[E / F]</b>  Call / Board-Drop Guests", _textStyle);
                GUI.Label(new Rect(x + 14, y + 210, w - 28, 24), "<b>[Q]</b> Bandits  ·  <b>[T]</b> Storm  ·  <b>[C]</b> Sort", _textStyle);
                GUI.Label(new Rect(x + 14, y + 234, w - 28, 24), "<b>[Shift]</b> <color=#66ffcc><b>10s Rewind</b></color>  ·  <b>[M]</b> <color=#88ff99><b>Map</b></color>", _textStyle);
            }

            // ALT ORTA: CANLI ROTA İLERLEME ÇUBUĞU + HIZ GÖSTERGESİ
            DrawSpeedometerAndRouteBar();
        }

        private void DrawSpeedometerAndRouteBar()
        {
            float barW = 490f;
            float barH = 104f;
            float bx = (Screen.width - barW) * 0.5f;
            float by = Screen.height - barH - 15f;

            DrawHudBox(new Rect(bx, by, barW, barH));

            string targetName = TrackEditorController.SelectedCityName;
            float totalLen = Mathf.Max(1f, SteppeTrackNetwork.TotalRouteLength);
            int remaining = Mathf.Max(0, Mathf.RoundToInt(totalLen - currentDistance));
            float routeProgress = Mathf.Clamp01(currentDistance / totalLen);

            int nearCity = SteppeTrackNetwork.GetNearestCity(transform.position, 15f);
            string hereText = nearCity >= 0 ? SteppeTrackNetwork.CityNames[nearCity] : "Steppe Railway";
            string dirHint = remaining <= 6 ? "ARRIVED!" : $"Remaining: <b>{remaining} m</b>";
            string routeInfo = $"<b>{hereText}</b>  ->  <color=#88ff99><b>{targetName}</b></color>  ({dirHint})";

            GUI.Label(new Rect(bx + 12, by + 6, barW - 24, 24), routeInfo, _speedTextStyle);

            Rect routeBg = new Rect(bx + 20, by + 33, barW - 40, 12);
            GUI.DrawTexture(routeBg, _barBgTex);
            GUI.DrawTexture(new Rect(routeBg.x, routeBg.y, routeBg.width * routeProgress, routeBg.height), _barFillTex);

            float absSpeed = Mathf.Abs(_currentSpeed);
            float speedRatio = Mathf.Clamp01(absSpeed / baseSpeed);
            string dir = _currentSpeed > 0.2f ? "▶ FORWARD" : _currentSpeed < -0.2f ? "◀ REVERSE" : "■ STOPPED";

            GUI.Label(new Rect(bx + 12, by + 52, barW - 24, 24),
                $"<b>SPEED: {absSpeed:F0} / {EffectiveSpeed:F0} m/s</b>   <color=#ffdd66>({dir})</color>",
                _speedTextStyle);

            Rect speedBg = new Rect(bx + 20, by + 80, barW - 40, 14);
            GUI.DrawTexture(speedBg, _barBgTex);
            GUI.DrawTexture(new Rect(speedBg.x, speedBg.y, speedBg.width * speedRatio, speedBg.height), _barFillTex);
        }

        private void DrawGameOverScreen()
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _gameOverDimTex);

            float w = 610f;
            float h = 305f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            DrawHudBox(new Rect(x, y, w, h));

            GUI.Label(new Rect(x + 20f, y + 22f, w - 40f, 44f), "GAME OVER — CARAVAN STOPPED!", _gameOverTitleStyle);
            GUI.Label(new Rect(x + 26f, y + 74f, w - 52f, 64f),
                $"<color=#ffddaa>Bandit fire destroyed your train's armor (0 / {MaxHealth} HP)!</color>\n" +
                "<color=#aaddff>Tip: Attach <b>[3] Armored Wagons (+50 HP)</b> & click raiders, or hold <b>[Shift]</b> to rewind!</color>",
                _speedTextStyle);

            Rect rescueRect = new Rect(x + 65f, y + 152f, w - 130f, 54f);
            GUI.DrawTexture(rescueRect, _borderGoldTex);
            GUI.DrawTexture(new Rect(rescueRect.x + 2f, rescueRect.y + 2f, rescueRect.width - 4f, rescueRect.height - 4f), _rescueBtnTex);
            GUI.Label(rescueRect, $"<size=16><b>CONTINUE FROM PREVIOUS CITY ({MaxHealth} HP · No Loss!)</b></size>", _speedTextStyle);

            if (GUI.Button(rescueRect, GUIContent.none, GUIStyle.none))
            {
                RescueToPreviousCity();
            }

            Rect btnRect = new Rect(x + 165f, y + 224f, w - 330f, 48f);
            GUI.DrawTexture(btnRect, _borderGoldTex);
            GUI.DrawTexture(new Rect(btnRect.x + 2f, btnRect.y + 2f, btnRect.width - 4f, btnRect.height - 4f), _restartBtnTex);
            GUI.Label(btnRect, "<size=16><b>↻  RESTART FROM SCRATCH</b></size>", _speedTextStyle);

            if (GUI.Button(btnRect, GUIContent.none, GUIStyle.none))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private void RescueToPreviousCity()
        {
            IsGameOver = false;
            CurrentHealth = MaxHealth;
            currentDistance = 0f;
            _currentSpeed = 0f;
            _saltStormActive = false;
            if (_stormShelterVisual != null) _stormShelterVisual.SetActive(false);

            if (IsCaravanSplit) ForceRecoupleFromTimeCompass();

            SteppeTrackNetwork.SampleActiveRoute(0f, out Vector3 pos, out Quaternion rot);
            transform.SetPositionAndRotation(pos, rot);
            RouteChangeCounter++;
            _statusMessage = $"Returned to previous city ({MaxHealth} HP)!";
            TrackEditorController.PushBigBanner(
                $"✓ RETURNED TO PREVIOUS CITY: No cargo lost — train repaired ({MaxHealth}/{MaxHealth} HP)!",
                isWarning: false, isSuccess: true, duration: 3.8f);
        }
    }
}
