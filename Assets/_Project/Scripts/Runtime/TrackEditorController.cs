using UnityEngine;
using UnityEngine.InputSystem;
using IronCaravan.Simulation;

namespace IronCaravan.Runtime
{
    // HUD panelleri, UIScreenStack menü geçişleri, 5 şehirli pazar, kanyon köprü editörü ve rota haritasını yönetir.
    public sealed class TrackEditorController : MonoBehaviour
    {
        private static bool _isScreenStackOpen = false;
        private static bool _isHazardPopupOpen = false;
        private static bool _isTitleScreenOpen = true;
        private static bool _titleShowingHelp = false;
        private static string _hazardPopupTitle = "";
        private static string _hazardPopupBody = "";
        private static bool _shownBanditPopup = false;
        private static bool _shownStormPopup = false;
        private static bool _shownCanyonPopup = false;

        // Başlangıç Ekranı, Menü VEYA ilk kez karşılaşılan engel bilgilendirme penceresi açıkken oyun güvenle durur!
        public static bool IsMenuOpen => _isScreenStackOpen || _isHazardPopupOpen || _isTitleScreenOpen;
        private static readonly bool[] _bridgesBuilt = new bool[2];
        public static bool IsCanyonBridgeBuilt => _bridgesBuilt[0];
        public static bool IsBridgeBuilt(int canyonIndex) => canyonIndex >= 0 && canyonIndex < _bridgesBuilt.Length && _bridgesBuilt[canyonIndex];
        public static MarketBoard SharedMarket { get; private set; }
        public static string SelectedCityName { get; private set; } = "Ironrock";
        public static float SelectedCityDistance { get; private set; } = 100f;

        // İlk kez Haydut / Fırtına / Kanyon engeli geldiğinde oyunu durdurup tam ortada net bilgi verir!
        public static void ShowFirstTimeHazardPopup(string hazardKey, string title, string body)
        {
            if (hazardKey == "bandit") { if (_shownBanditPopup) return; _shownBanditPopup = true; }
            else if (hazardKey == "storm") { if (_shownStormPopup) return; _shownStormPopup = true; }
            else if (hazardKey == "canyon") { if (_shownCanyonPopup) return; _shownCanyonPopup = true; }

            _hazardPopupTitle = title;
            _hazardPopupBody = body;
            _isHazardPopupOpen = true;
        }

        // Tüm sistemlerin (Telgraf, Makas, Kanyon, Yeni Görev, Eğitim Onayı) kocaman üst bildirim göndermesi için!
        private static string _bigBannerText = "";
        private static float _bigBannerTimer = 0f;
        private static bool _bigBannerIsWarning = false;
        private static bool _bigBannerIsSuccess = false;

        public static void PushBigBanner(string message, bool isWarning = false, bool isSuccess = false, float duration = 4.2f)
        {
            // Aktif bir yeşil eğitim onay mesajını sıradan bir telgraf mesajı yarıda kesmesin!
            if (_bigBannerTimer > 0f && _bigBannerIsSuccess && !isWarning && !isSuccess)
                return;

            _bigBannerText = message;
            _bigBannerTimer = duration;
            _bigBannerIsWarning = isWarning;
            _bigBannerIsSuccess = isSuccess;
        }

        [Header("3D Kanyon Köprüleri (Köprü 1: Güney 0-1, Köprü 2: Kuzey 1-4)")]
        [SerializeField] private GameObject canyonBridgeVisual;
        [SerializeField] private GameObject northCanyonBridgeVisual;

        private const string ScreenMain   = "Main Menu";
        private const string ScreenCanyon = "Canyon Track Editor";
        private const string ScreenHelp   = "Controls & Help";
        private const string ScreenMarket = "Market & 5 City Orders";
        private const string ScreenMap    = "5-City Steppe Map";

        // Saf C# simülasyon yapılarımız (2 ayrı Kanyon Bulmacası + kendi Undo/Redo yığınları!)
        private TrackGrid[] _canyonGrids;
        private TrackEditHistory[] _canyonHistories;
        private int _editingCanyonIndex = 0;
        private TrackGrid _grid => _canyonGrids[_editingCanyonIndex];
        private TrackEditHistory _history => _canyonHistories[_editingCanyonIndex];
        private UIScreenStack _screenStack;
        private MarketBoard _market;
        private LocomotiveController _locomotive;

        // Dijkstra ve BFS rota hesaplaması için 5 şehirli demiryolu grafı
        private RailGraph _steppeMap;
        private int _mapStartCity = 0;
        private int _mapGoalCity = 1;
        private bool _isSaltStormOnDirectLine = false;
        private RouteResult _dijkstraRoute;
        private RouteResult _bfsRoute;
        private string _mapSwitchFeedback = "Click any city icon to switch tracks (Dijkstra + MinHeap shortest path)!";
        private int _lastArrivedCity = 0;
        private int _soldAtCityVisit = -1; // Bu şehir ziyaretinde en az 1 mal satıldıysa "2. MAL SAT" adımını geç!
        // 7 Adımlı Sıralı Başlangıç Rehberi (0..6 eğitim, 7 = tamamlandı!)
        private int _tutorialStep = 0;

        // Pazar tablosu seçimi ve dikkat çekici yanıp sönen geri bildirim
        private int _selectedMarketRow = 0;
        private string _marketSortMode = "Default";
        private string _marketFeedback = "Buy CHEAP (green) local goods and sell them for 2x profit to revive all 5 cities!";
        private bool _marketFeedbackIsAlert = false;
        private float _marketAlertTimer = 0f;

        // Kanyon haritasında seçili kare koordinatı
        private int _cursorX = 1;
        private int _cursorY = 2;
        private string _editorFeedback = "Click empty tiles around rocks to build tracks (ArrayStack Undo/Redo + BFS)!";

        // Zero-GC sabit dokular (Awake içinde 1 kez oluşturulur)
        private Texture2D _dimBgTex;
        private Texture2D _panelBgTex;
        private Texture2D _cardBgTex;
        private Texture2D _borderGoldTex;
        private Texture2D _borderSubtleTex;
        private Texture2D _btnBlueTex;
        private Texture2D _btnBlueHoverTex;
        private Texture2D _btnGreenTex;
        private Texture2D _btnGreenHoverTex;
        private Texture2D _btnAmberTex;
        private Texture2D _btnAmberHoverTex;
        private Texture2D _btnRedTex;
        private Texture2D _btnRedHoverTex;
        private Texture2D _btnDisabledTex;
        private Texture2D _rowAltTex;
        private Texture2D _selectRowTex;
        private Texture2D _victoryBgTex;
        private Texture2D _mapCanvasTex;

        // Kanyon karoları
        private Texture2D _emptyTex;
        private Texture2D _rockTex;
        private Texture2D _trackTex;
        private Texture2D _startTex;
        private Texture2D _goalTex;
        private Texture2D _cursorTex;

        // [M] Haritası için yuvarlak düğümler + 5 Şehir sembolü + Tren ikonu!
        private Texture2D _circleAmberTex;
        private Texture2D _circleGreenTex;
        private Texture2D _circleBlueTex;
        private Texture2D _circleDoneTex;
        private Texture2D _iconWindmill;
        private Texture2D _iconMine;
        private Texture2D _iconSalt;
        private Texture2D _iconDome;
        private Texture2D _iconCoal;
        private Texture2D _iconTrain;
        private Texture2D _iconCoin;
        private Texture2D _pulseGoldTex;
        private Texture2D _closedTrackTex;
        private Texture2D _bannerInfoBgTex;
        private Texture2D _bannerWarnBgTex;

        // Saf GUIStyle önbelleği (bool bayrağı ile %100 güvenli!)
        private bool _stylesReady = false;
        private GUIStyle _titleStyle;
        private GUIStyle _sectionStyle;
        private GUIStyle _textStyle;
        private GUIStyle _smallTextStyle;
        private GUIStyle _centerBoldStyle;
        private GUIStyle _btnLabelStyle;
        private GUIStyle _tileStyle;

        // Harita 6 hattının gerçek uzun mesafe etiketleri (Şehirler arası 11-15 sn sürüş!)
        private static readonly string[] EdgeDistLabels = { "380m", "320m", "470m", "305m", "365m", "290m" };

        private void Awake()
        {
            // Oyun her başladığında tüm static harita ve bildirim durumunu Değirmenköy'e sıfırla!
            SteppeTrackNetwork.ResetToDefaultRoute();
            SelectedCityName = SteppeTrackNetwork.CityNames[1];
            SelectedCityDistance = SteppeTrackNetwork.TotalRouteLength;
            _mapStartCity = 0;
            _mapGoalCity = 1;
            _lastArrivedCity = 0;
            _soldAtCityVisit = -1;
            _isSaltStormOnDirectLine = false;
            _bigBannerText = "";
            _bigBannerTimer = 0f;
            _bigBannerIsWarning = false;
            _bigBannerIsSuccess = false;
            _tutorialStep = 0;

            _canyonGrids = new[] { new TrackGrid(8, 5), TrackGrid.CreateNorthernCanyon(8, 5) };
            _canyonHistories = new[] { new TrackEditHistory(), new TrackEditHistory() };
            _editingCanyonIndex = 0;
            _bridgesBuilt[0] = false;
            _bridgesBuilt[1] = false;

            _screenStack = new UIScreenStack(8);
            // 210 Altın başlangıç: 1 Yolcu (50) + 1 Kargo (80) + İlk Görev 3 Malzeme (75) = 205 Altın -> tam dengeli!
            _market = new MarketBoard(startingGold: 210);
            SharedMarket = _market;
            _locomotive = FindAnyObjectByType<LocomotiveController>();

            _steppeMap = RoutePlanner.CreateSteppeDemoMap();
            RecalculateRoutes(applyToTrain: false);

            _isScreenStackOpen = false;
            _isHazardPopupOpen = false;
            _isTitleScreenOpen = true;
            _titleShowingHelp = false;
            _shownBanditPopup = false;
            _shownStormPopup = false;
            _shownCanyonPopup = false;
            if (canyonBridgeVisual != null) canyonBridgeVisual.SetActive(false);
            if (northCanyonBridgeVisual != null) northCanyonBridgeVisual.SetActive(false);

            BuildTextures();
        }

        private void BuildTextures()
        {
            _dimBgTex         = MakeTex(new Color(0.03f, 0.04f, 0.07f, 0.78f));
            _panelBgTex       = MakeTex(new Color(0.08f, 0.11f, 0.16f, 0.98f));
            _cardBgTex        = MakeTex(new Color(0.12f, 0.16f, 0.23f, 0.98f));
            _mapCanvasTex     = MakeTex(new Color(0.14f, 0.13f, 0.11f, 1.00f)); // Sıcak bozkır harita zemini
            _borderGoldTex    = MakeTex(new Color(0.88f, 0.68f, 0.24f, 1.00f));
            _borderSubtleTex  = MakeTex(new Color(0.28f, 0.36f, 0.48f, 1.00f));

            _btnBlueTex       = MakeTex(new Color(0.18f, 0.30f, 0.48f, 1f));
            _btnBlueHoverTex  = MakeTex(new Color(0.26f, 0.42f, 0.64f, 1f));
            _btnGreenTex      = MakeTex(new Color(0.14f, 0.50f, 0.28f, 1f));
            _btnGreenHoverTex = MakeTex(new Color(0.20f, 0.64f, 0.36f, 1f));
            _btnAmberTex      = MakeTex(new Color(0.72f, 0.46f, 0.12f, 1f));
            _btnAmberHoverTex = MakeTex(new Color(0.88f, 0.58f, 0.16f, 1f));
            _btnRedTex        = MakeTex(new Color(0.62f, 0.18f, 0.18f, 1f));
            _btnRedHoverTex   = MakeTex(new Color(0.78f, 0.24f, 0.24f, 1f));
            _btnDisabledTex   = MakeTex(new Color(0.20f, 0.22f, 0.26f, 0.85f));

            _rowAltTex        = MakeTex(new Color(0.14f, 0.18f, 0.25f, 1f));
            _selectRowTex     = MakeTex(new Color(0.22f, 0.36f, 0.56f, 1f));
            _victoryBgTex     = MakeTex(new Color(0.12f, 0.44f, 0.22f, 1f));

            _emptyTex         = MakeTex(new Color(0.32f, 0.28f, 0.23f, 1f));
            _rockTex          = MakeTex(new Color(0.16f, 0.15f, 0.16f, 1f));
            _trackTex         = MakeTex(new Color(0.88f, 0.56f, 0.18f, 1f));
            _startTex         = MakeTex(new Color(0.18f, 0.52f, 0.86f, 1f));
            _goalTex          = MakeTex(new Color(0.18f, 0.68f, 0.34f, 1f));
            _cursorTex        = MakeTex(new Color(1.00f, 0.92f, 0.25f, 1f));

            // Harita düğüm daireleri
            _circleAmberTex = MakeCircleTex(80, new Color(0.80f, 0.50f, 0.10f, 1f), new Color(1.00f, 0.90f, 0.42f, 1f));
            _circleGreenTex = MakeCircleTex(80, new Color(0.14f, 0.54f, 0.26f, 1f), new Color(0.55f, 1.00f, 0.66f, 1f));
            _circleBlueTex  = MakeCircleTex(80, new Color(0.18f, 0.28f, 0.44f, 1f), new Color(0.62f, 0.78f, 0.98f, 1f));
            _circleDoneTex  = MakeCircleTex(80, new Color(0.16f, 0.42f, 0.36f, 1f), new Color(1.00f, 0.84f, 0.30f, 1f));

            // Özel çizilmiş 5 Şehir Sembolü + Tren Sembolü (Font emojisi bağımlılığı SIFIR!)
            _iconWindmill = CreateWindmillIcon(48);
            _iconMine     = CreateMineIcon(48);
            _iconSalt     = CreateSaltIcon(48);
            _iconDome     = CreateDomeIcon(48);
            _iconCoal     = CreateCoalIcon(48);
            _iconTrain    = CreateTrainIcon(48);
            _iconCoin     = CreateCoinIcon(32);
            _pulseGoldTex    = MakeTex(new Color(0.96f, 0.72f, 0.14f, 1f));
            _closedTrackTex  = MakeTex(new Color(0.24f, 0.24f, 0.27f, 0.90f));
            _bannerInfoBgTex = MakeTex(new Color(0.08f, 0.26f, 0.36f, 0.96f));
            _bannerWarnBgTex = MakeTex(new Color(0.64f, 0.14f, 0.12f, 0.96f));
        }

        private void OnDestroy()
        {
            _isScreenStackOpen = false;
            _isHazardPopupOpen = false;
            _isTitleScreenOpen = false;
            _titleShowingHelp = false;
            _shownBanditPopup = false;
            _shownStormPopup = false;
            _shownCanyonPopup = false;
            _bridgesBuilt[0] = false;
            _bridgesBuilt[1] = false;
            SharedMarket = null;

            DestroyIfValid(_dimBgTex);
            DestroyIfValid(_panelBgTex);
            DestroyIfValid(_cardBgTex);
            DestroyIfValid(_mapCanvasTex);
            DestroyIfValid(_borderGoldTex);
            DestroyIfValid(_borderSubtleTex);
            DestroyIfValid(_btnBlueTex);
            DestroyIfValid(_btnBlueHoverTex);
            DestroyIfValid(_btnGreenTex);
            DestroyIfValid(_btnGreenHoverTex);
            DestroyIfValid(_btnAmberTex);
            DestroyIfValid(_btnAmberHoverTex);
            DestroyIfValid(_btnRedTex);
            DestroyIfValid(_btnRedHoverTex);
            DestroyIfValid(_btnDisabledTex);
            DestroyIfValid(_rowAltTex);
            DestroyIfValid(_selectRowTex);
            DestroyIfValid(_victoryBgTex);
            DestroyIfValid(_emptyTex);
            DestroyIfValid(_rockTex);
            DestroyIfValid(_trackTex);
            DestroyIfValid(_startTex);
            DestroyIfValid(_goalTex);
            DestroyIfValid(_cursorTex);
            DestroyIfValid(_circleAmberTex);
            DestroyIfValid(_circleGreenTex);
            DestroyIfValid(_circleBlueTex);
            DestroyIfValid(_circleDoneTex);
            DestroyIfValid(_iconWindmill);
            DestroyIfValid(_iconMine);
            DestroyIfValid(_iconSalt);
            DestroyIfValid(_iconDome);
            DestroyIfValid(_iconCoal);
            DestroyIfValid(_iconTrain);
            DestroyIfValid(_iconCoin);
            DestroyIfValid(_pulseGoldTex);
            DestroyIfValid(_closedTrackTex);
            DestroyIfValid(_bannerInfoBgTex);
            DestroyIfValid(_bannerWarnBgTex);
        }

        private void Update()
        {
            // Bildirim süresi sadece sürüş ekranındayken aksın (menüde boşa harcanmasın!)
            if (!_screenStack.IsOpen && _bigBannerTimer > 0f)
                _bigBannerTimer -= Time.unscaledDeltaTime;

            if (_marketAlertTimer > 0f)
                _marketAlertTimer -= Time.unscaledDeltaTime;

            // 7 Adımlı Sıralı Eğitim İlerlemesi -> Her adım bitince anında YEŞİL ONAY geri bildirimi verir!
            AdvanceTutorialProgress();

            // Yeni bir şehre varıldığında komşu en yakın 2 şehrin görevlerini otomatik aç!
            if (_locomotive != null && _market != null)
            {
                int near = SteppeTrackNetwork.GetNearestCity(_locomotive.transform.position, 14f);
                if (near >= 0 && near != _lastArrivedCity)
                {
                    _lastArrivedCity = near;
                    int openedCount = _market.UnlockNeighborsOf((CityId)near, out CityId newlyOpened);
                    if (openedCount > 0)
                    {
                        PushBigBanner(
                            $"NEW CITY ORDER UNLOCKED! {CityEn(newlyOpened)} order is now available in [Market [P]]!",
                            isWarning: false);
                    }
                }
            }

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            // Başlangıç (Ana Başlık) Ekranı açıkken [Enter / Space] ile oyuna başla, [Esc] ile yardımdan dön!
            if (_isTitleScreenOpen)
            {
                if (_titleShowingHelp && (keyboard.escapeKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame))
                    _titleShowingHelp = false;
                else if (!_titleShowingHelp && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                    _isTitleScreenOpen = false;
                return;
            }

            // İlk kez çıkan engel bilgilendirme penceresi açıksa [Space / Enter / Esc] ile kapatıp devam et!
            if (_isHazardPopupOpen)
            {
                if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                {
                    _isHazardPopupOpen = false;
                }
                return;
            }

            // Doğrudan hızlı ekran kısayolları: Aynı tuşla HEM AÇAR HEM KAPATIR! ([M], [P], [K], [H])
            if (keyboard.mKey.wasPressedThisFrame) { ToggleDirectScreen(ScreenMap); return; }
            if (keyboard.pKey.wasPressedThisFrame) { ToggleDirectScreen(ScreenMarket); return; }
            if (keyboard.kKey.wasPressedThisFrame) { ToggleDirectScreen(ScreenCanyon); return; }
            if (keyboard.hKey.wasPressedThisFrame) { ToggleDirectScreen(ScreenHelp); return; }

            // [Tab]: Ana Menüyü aç / kapat
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                if (!_screenStack.IsOpen) _screenStack.Open(ScreenMain);
                else _screenStack.CloseAll();
                _isScreenStackOpen = _screenStack.IsOpen;
                return;
            }

            if (!_screenStack.IsOpen) return;

            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame)
            {
                _screenStack.Back();
                _isScreenStackOpen = _screenStack.IsOpen;
                return;
            }

            string current = _screenStack.CurrentScreen;
            if (current == ScreenMain)        HandleMainMenuInput(keyboard);
            else if (current == ScreenCanyon) HandleCanyonEditorInput(keyboard);
            else if (current == ScreenMarket) HandleMarketInput(keyboard);
        }

        private void ToggleDirectScreen(string screenName)
        {
            if (_screenStack.CurrentScreen == screenName)
            {
                _screenStack.CloseAll();
            }
            else
            {
                if (screenName == ScreenCanyon)
                {
                    // Kanyon Editörü açılırken aktif güzergahın köprüsünü otomatik seç!
                    if (SteppeTrackNetwork.ActiveRouteCanyonIndex == 1 || (_bridgesBuilt[0] && !_bridgesBuilt[1]))
                        _editingCanyonIndex = 1;
                    else
                        _editingCanyonIndex = 0;
                }
                _screenStack.CloseAll();
                _screenStack.Open(ScreenMain);
                _screenStack.Open(screenName);
            }
            _isScreenStackOpen = _screenStack.IsOpen;
        }

        private void HandleMainMenuInput(Keyboard keyboard)
        {
            if (keyboard.digit1Key.wasPressedThisFrame)      _screenStack.Open(ScreenCanyon);
            else if (keyboard.digit2Key.wasPressedThisFrame) _screenStack.Open(ScreenHelp);
            else if (keyboard.digit3Key.wasPressedThisFrame) _screenStack.Open(ScreenMarket);
            else if (keyboard.digit4Key.wasPressedThisFrame) _screenStack.Open(ScreenMap);
        }

        private void RecalculateRoutes(bool applyToTrain = false)
        {
            if (_steppeMap == null) return;

            if (_locomotive != null)
            {
                int here = SteppeTrackNetwork.GetNearestCity(_locomotive.transform.position, 18f);
                if (here >= 0) _mapStartCity = here;
            }

            _steppeMap.SetStormOnLine(0, 1, _isSaltStormOnDirectLine);
            _dijkstraRoute = RoutePlanner.FindFastestRouteDijkstra(_steppeMap, _mapStartCity, _mapGoalCity);
            _bfsRoute = RoutePlanner.FindFewestHopsBFS(_steppeMap, _mapStartCity, _mapGoalCity);

            SelectedCityName = SteppeTrackNetwork.CityNames[_mapGoalCity];
            SelectedCityDistance = SteppeTrackNetwork.TotalRouteLength;

            if (applyToTrain && _dijkstraRoute != null && _dijkstraRoute.Found && _dijkstraRoute.Path.Length >= 2)
            {
                SteppeTrackNetwork.SetActiveRoute(_dijkstraRoute.Path);
                SelectedCityDistance = SteppeTrackNetwork.TotalRouteLength;
                if (_locomotive != null) _locomotive.StartNewRouteFromCurrentCity();
            }
        }

        private CityId GetCurrentCity()
        {
            if (_locomotive == null) return CityId.Degirmenkoy;
            int cityIdx = SteppeTrackNetwork.GetNearestCity(_locomotive.transform.position, 22f);
            if (cityIdx >= 0 && cityIdx < MarketBoard.TotalCityCount)
                return (CityId)cityIdx;
            return (CityId)_mapStartCity;
        }

        private void HandleMarketInput(Keyboard keyboard)
        {
            CityId city = GetCurrentCity();

            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                _selectedMarketRow = Mathf.Max(0, _selectedMarketRow - 1);
            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                _selectedMarketRow = Mathf.Min(_market.MarketCount - 1, _selectedMarketRow + 1);

            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                _market.SortByPrice(city);
                _marketSortMode = "Price";
                _marketFeedback = "Sorted by Price using stable custom MergeSort O(n log n).";
            }
            else if (keyboard.digit2Key.wasPressedThisFrame)
            {
                _market.SortByWeight();
                _marketSortMode = "Weight";
                _marketFeedback = "Sorted by Weight using stable custom MergeSort O(n log n).";
            }
            else if (keyboard.digit3Key.wasPressedThisFrame)
            {
                _market.SortByRarityDescending(city);
                _marketSortMode = "Rarity";
                _marketFeedback = "Sorted by local scarcity/rarity using stable custom MergeSort.";
            }
            else if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                BuyMarketItemAt(_selectedMarketRow);
            else if (keyboard.rKey.wasPressedThisFrame)
                RefundLastPurchase();
            else if (keyboard.uKey.wasPressedThisFrame)
                UndoLastSaleAtCurrentCity();
            else if (keyboard.gKey.wasPressedThisFrame)
                AutoLoadAtCurrentCity();
            else if (keyboard.vKey.wasPressedThisFrame)
                SellAllAtCurrentCity();
        }

        private void SetMarketNotice(string msg, bool isAlert)
        {
            _marketFeedback = msg;
            _marketFeedbackIsAlert = isAlert;
            _marketAlertTimer = isAlert ? 4.2f : 0f;
        }

        private void BuyMarketItemAt(int index)
        {
            CityId city = GetCurrentCity();
            int cap = _locomotive != null ? _locomotive.CargoCapacity : 0;
            if (cap == 0)
            {
                SetMarketNotice("NO CARGO WAGON! Attach a Cargo Wagon (80 Gold) first!", isAlert: true);
                return;
            }

            var item = _market.GetMarketItem(index);
            string enName = GoodEn(item.Name);
            if (!_market.IsCheapAt(item, city))
            {
                SetMarketNotice($"{enName} is not produced here — buy it cheap (green) in another city and sell here for 2x!", isAlert: true);
                return;
            }

            int price = _market.GetPriceAt(item, city);
            if (_market.BuyGood(index, cap, city))
                SetMarketNotice($"✓ BOUGHT: {enName} (-{price} Gold · InsertionSort). Left: {_market.Gold}g · Cargo: {_market.TotalInventoryWeight}/{cap}t", isAlert: false);
            else if (_market.Gold < price)
                SetMarketNotice($"NOT ENOUGH GOLD! {enName} costs {price} Gold (Have: {_market.Gold} Gold)!", isAlert: true);
            else
                SetMarketNotice($"CARGO FULL! ({_market.TotalInventoryWeight}/{cap} Tons) — Click [+ Buy Cargo Wagon] on the right!", isAlert: true);
        }

        private void RefundLastPurchase()
        {
            if (_market.RefundLastGood(out string name, out int goldBack))
                SetMarketNotice($"✓ BUY UNDONE (ArrayStack): {GoodEn(name)} (+{goldBack} Gold refunded).", isAlert: false);
            else
                SetMarketNotice("No recent purchase to undo.", isAlert: false);
        }

        private void UndoLastSaleAtCurrentCity()
        {
            CityId city = GetCurrentCity();
            int cap = _locomotive != null ? _locomotive.CargoCapacity : 0;
            if (_market.UndoLastSale(cap, city, out string name, out int paidGold))
                SetMarketNotice($"✓ SALE UNDONE (ArrayStack): {GoodEn(name)} (-{paidGold} Gold) restored! Accept the order and sell again.", isAlert: false);
            else if (_market.UndoableSaleCount == 0)
                SetMarketNotice("No sale to undo at this city.", isAlert: false);
            else
                SetMarketNotice("Cannot undo sale (not enough free cargo tons or gold).", isAlert: true);
        }

        private void AutoLoadAtCurrentCity()
        {
            CityId city = GetCurrentCity();
            int cap = _locomotive != null ? _locomotive.CargoCapacity : 0;
            if (cap == 0)
            {
                SetMarketNotice("CARGO FULL! Attach a Cargo Wagon (80 Gold) for Auto-Load!", isAlert: true);
                return;
            }

            int minCheapWeight = 99;
            int minCheapPrice = 9999;
            for (int i = 0; i < _market.MarketCount; i++)
            {
                var g = _market.GetMarketItem(i);
                if (_market.IsCheapAt(g, city))
                {
                    if (g.Weight < minCheapWeight) minCheapWeight = g.Weight;
                    int p = _market.GetPriceAt(g, city);
                    if (p < minCheapPrice) minCheapPrice = p;
                }
            }

            int bought = _market.AutoLoadGreedy(cap, city);
            int freeTons = cap - _market.TotalInventoryWeight;
            if (bought > 0)
                SetMarketNotice($"✓ AUTO-LOAD (Greedy): Loaded {bought} cheap local goods! ({_market.TotalInventoryWeight}/{cap} Tons)", isAlert: false);
            else if (freeTons < minCheapWeight)
                SetMarketNotice($"CARGO FULL! ({_market.TotalInventoryWeight}/{cap} Tons · Only {freeTons}t free!)", isAlert: true);
            else if (_market.Gold < minCheapPrice)
                SetMarketNotice($"NOT ENOUGH GOLD! Cheapest local good is {minCheapPrice} Gold (Have: {_market.Gold} Gold).", isAlert: true);
            else
                SetMarketNotice("No more suitable cheap goods available here.", isAlert: true);
        }

        private void SellAllAtCurrentCity()
        {
            CityId city = GetCurrentCity();
            int earned = _market.SellAllGoods(city, out int count);
            if (count > 0)
            {
                _soldAtCityVisit = (int)city;
                if (_market.UndoableSaleCount > 0 && _market.IsOrderUnlocked(city) && !_market.IsOrderAccepted(city) && !_market.IsCityRevived(city))
                    SetMarketNotice($"You sold before accepting {CityEn(city)}'s order! Click [Accept Order] + [Undo Sale [U]]!", isAlert: true);
                else
                    SetMarketNotice($"✓ SOLD: {count} goods for +{earned} Gold! Total: {_market.Gold} Gold.", isAlert: false);
            }
            else
                SetMarketNotice("No goods in cargo to sell.", isAlert: true);
        }

        private void HandleCanyonEditorInput(Keyboard keyboard)
        {
            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                _cursorY = Mathf.Max(0, _cursorY - 1);
            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                _cursorY = Mathf.Min(_grid.Height - 1, _cursorY + 1);
            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
                _cursorX = Mathf.Max(0, _cursorX - 1);
            if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
                _cursorX = Mathf.Min(_grid.Width - 1, _cursorX + 1);

            if (keyboard.spaceKey.wasPressedThisFrame)
                ToggleTrackAt(_cursorX, _cursorY);

            if (keyboard.zKey.wasPressedThisFrame)
            {
                if (_history.Undo()) { SyncBridgeState(); _editorFeedback = "Undo applied (ArrayStack O(1))."; }
                else _editorFeedback = "Nothing left to undo.";
            }

            if (keyboard.yKey.wasPressedThisFrame)
            {
                if (_history.Redo()) { SyncBridgeState(); _editorFeedback = "Redo applied (ArrayStack O(1))."; }
                else _editorFeedback = "Nothing left to redo.";
            }
        }

        private void ToggleTrackAt(int tx, int ty)
        {
            if (_grid.CanEdit(tx, ty))
            {
                TileKind next = _grid.GetTile(tx, ty) == TileKind.Empty ? TileKind.Track : TileKind.Empty;
                _history.Do(new SetTrackCommand(_grid, tx, ty, next));
                SyncBridgeState();
                _editorFeedback = next == TileKind.Track
                    ? $"Placed track at ({tx}, {ty}) via Command Pattern."
                    : $"Removed track at ({tx}, {ty}) via Command Pattern.";
            }
            else
            {
                _editorFeedback = "Cannot build on Rocks, Start, or City tiles!";
            }
        }

        private void SyncBridgeState()
        {
            bool wasComplete = _bridgesBuilt[_editingCanyonIndex];
            bool nowComplete = _grid.IsPathComplete();
            _bridgesBuilt[_editingCanyonIndex] = nowComplete;

            GameObject visual = _editingCanyonIndex == 0 ? canyonBridgeVisual : northCanyonBridgeVisual;
            if (visual != null) visual.SetActive(nowComplete);

            if (!wasComplete && nowComplete)
            {
                string bridgeName = _editingCanyonIndex == 0 ? "SOUTH CANYON BRIDGE" : "NORTH MOUNTAIN BRIDGE";
                PushBigBanner($"✓ {bridgeName} BUILT (BFS Path Validated)! You can now cross the 3D bridge!", isSuccess: true, duration: 4.5f);
            }
        }

        private void EnsureStyles()
        {
            if (_stylesReady && _titleStyle != null && _btnLabelStyle != null) return;

            _titleStyle = new GUIStyle
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            _titleStyle.normal.textColor = new Color(1.00f, 0.86f, 0.36f);

            _sectionStyle = new GUIStyle
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                richText = true
            };
            _sectionStyle.normal.textColor = new Color(1.00f, 0.86f, 0.40f);

            _textStyle = new GUIStyle
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft,
                richText = true,
                wordWrap = true
            };
            _textStyle.normal.textColor = Color.white;

            _smallTextStyle = new GUIStyle
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft,
                richText = true,
                wordWrap = true
            };
            _smallTextStyle.normal.textColor = new Color(0.92f, 0.95f, 1.00f);

            _centerBoldStyle = new GUIStyle
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true,
                wordWrap = true
            };
            _centerBoldStyle.normal.textColor = Color.white;

            _btnLabelStyle = new GUIStyle
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            _btnLabelStyle.normal.textColor = Color.white;

            _tileStyle = new GUIStyle
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            _tileStyle.normal.textColor = Color.white;

            _stylesReady = true;
        }

        private void OnGUI()
        {
            if (_locomotive != null && _locomotive.IsGameOver) return;
            GUI.color = Color.white;
            GUI.contentColor = Color.white;
            GUI.backgroundColor = Color.white;
            EnsureStyles();

            // Oyun Başlangıç Menüsü (Title Screen) açıksa şık açılış ekranını çiz!
            if (_isTitleScreenOpen)
            {
                DrawTitleScreen();
                return;
            }

            // İlk kez çıkan engel bilgilendirme kartı açıksa oyunu durdurup tam ortada büyükçe göster!
            if (_isHazardPopupOpen)
            {
                DrawHazardBriefingPopup();
                return;
            }

            if (!_screenStack.IsOpen)
            {
                // Haydut saldırısı sırasında yan panelleri gizle -> at arabalarına her açıdan rahatça tıkla!
                if (!BanditWaveController.IsWaveActive)
                {
                    DrawQuickAccessDockBar();
                    DrawHudOrdersCard();
                }
                DrawBigLiveBanner();
                return;
            }

            // Arka planı koyulaştır -> 3D dünya & 3D tabelalar menü yazılarıyla ASLA karışmaz!
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _dimBgTex);

            float w = Mathf.Min(880f, Screen.width - 30f);
            float h = Mathf.Min(640f, Screen.height - 24f);
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            DrawPanel(new Rect(x, y, w, h), _panelBgTex, _borderGoldTex, 2f);

            // Üst Başlık Bandı
            DrawPanel(new Rect(x + 2f, y + 2f, w - 4f, 48f), _cardBgTex, _borderSubtleTex, 1f);
            string current = _screenStack.CurrentScreen;
            GUI.Label(new Rect(x + 16f, y + 10f, w - 32f, 32f),
                $"{current.ToUpper()}   <color=#88ccff><size=15>(UI Screen Stack: {_screenStack.Depth})</size></color>",
                _titleStyle);

            if (current == ScreenMain)        DrawMainMenu(x, y, w, h);
            else if (current == ScreenCanyon) DrawCanyonEditor(x, y, w);
            else if (current == ScreenHelp)   DrawHelpScreen(x, y, w);
            else if (current == ScreenMarket) DrawMarketScreen(x, y, w);
            else if (current == ScreenMap)    DrawMapScreen(x, y, w);

            // Alt kısımda büyük, belirgin Geri & Oyuna Dön butonları
            if (DrawButton(new Rect(x + 24f, y + h - 48f, 195f, 36f), "←  Back (Esc)", _btnBlueTex, _btnBlueHoverTex))
            {
                _screenStack.Back();
                _isScreenStackOpen = _screenStack.IsOpen;
            }
            if (DrawButton(new Rect(x + w - 219f, y + h - 48f, 195f, 36f), "✕  Resume (Tab)", _btnRedTex, _btnRedHoverTex))
            {
                _screenStack.CloseAll();
                _isScreenStackOpen = false;
            }
        }

        // =====================================================================
        // PROFESYONEL BAŞLANGIÇ MENÜSÜ (START / TITLE SCREEN UI)
        // =====================================================================
        private void DrawTitleScreen()
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _dimBgTex);

            if (_titleShowingHelp)
            {
                float hw = Mathf.Min(840f, Screen.width - 36f);
                float hh = Mathf.Min(610f, Screen.height - 28f);
                float hx = (Screen.width - hw) * 0.5f;
                float hy = (Screen.height - hh) * 0.5f;

                DrawPanel(new Rect(hx, hy, hw, hh), _panelBgTex, _borderGoldTex, 2.5f);
                DrawPanel(new Rect(hx + 2f, hy + 2f, hw - 4f, 48f), _cardBgTex, _borderSubtleTex, 1f);
                GUI.Label(new Rect(hx + 16f, hy + 10f, hw - 32f, 32f), "HOW TO PLAY — CONTROLS & DATA STRUCTURES", _titleStyle);

                DrawHelpScreen(hx, hy, hw);

                if (DrawButton(new Rect(hx + (hw - 260f) * 0.5f, hy + hh - 50f, 260f, 38f), "←  BACK TO TITLE", _btnAmberTex, _btnAmberHoverTex, 15))
                    _titleShowingHelp = false;
                return;
            }

            float w = Mathf.Min(720f, Screen.width - 36f);
            float h = 548f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            DrawPanel(new Rect(x - 4f, y - 4f, w + 8f, h + 8f), _panelBgTex, _borderSubtleTex, 2f);
            DrawPanel(new Rect(x, y, w, h), _panelBgTex, _borderGoldTex, 2.5f);
            DrawPanel(new Rect(x + 4f, y + 4f, w - 8f, 134f), _cardBgTex, _borderGoldTex, 1f);

            Texture2D[] crestIcons = { _iconWindmill, _iconMine, _iconTrain, _iconSalt, _iconDome, _iconCoal };
            float iconRowW = crestIcons.Length * 58f;
            float iconStartX = x + (w - iconRowW) * 0.5f + 8f;
            for (int i = 0; i < crestIcons.Length; i++)
            {
                if (crestIcons[i] != null)
                {
                    float sz = i == 2 ? 46f : 38f;
                    float oy = i == 2 ? 13f : 17f;
                    GUI.DrawTexture(new Rect(iconStartX + i * 58f, y + oy, sz, sz), crestIcons[i]);
                }
            }

            GUI.Label(new Rect(x + 20f, y + 64f, w - 40f, 38f),
                "<size=32><color=#ffdd55><b>IRON CARAVAN</b></color></size>", _titleStyle);
            GUI.DrawTexture(new Rect(x + 160f, y + 104f, w - 320f, 1.5f), _borderGoldTex);
            GUI.Label(new Rect(x + 20f, y + 108f, w - 40f, 24f),
                "<color=#aaddff><b>5-CITY STEPPE RAILWAY · CUSTOM DATA STRUCTURES & STRATEGY</b></color>", _centerBoldStyle);

            float pillY = y + 152f;
            float pillW = (w - 84f) / 3f;
            DrawPanel(new Rect(x + 28f, pillY, pillW, 76f), _cardBgTex, _btnGreenHoverTex, 1.5f);
            GUI.Label(new Rect(x + 34f, pillY + 8f, pillW - 12f, 60f),
                "<color=#88ff99><b>5 CITIES & MARKET</b></color>\n<size=12>MergeSort + Dijkstra\nRevive all 5 cities!</size>", _centerBoldStyle);

            DrawPanel(new Rect(x + 42f + pillW, pillY, pillW, 76f), _cardBgTex, _btnAmberHoverTex, 1.5f);
            GUI.Label(new Rect(x + 48f + pillW, pillY + 8f, pillW - 12f, 60f),
                "<color=#ffdd66><b>CANYON & STORM</b></color>\n<size=12>ArrayStack Undo + BFS\nSplitAfter O(1) shelter!</size>", _centerBoldStyle);

            DrawPanel(new Rect(x + 56f + pillW * 2f, pillY, pillW, 76f), _cardBgTex, _btnRedHoverTex, 1.5f);
            GUI.Label(new Rect(x + 62f + pillW * 2f, pillY + 8f, pillW - 12f, 60f),
                "<color=#ff8877><b>BANDITS & REWIND</b></color>\n<size=12>RaycastNonAlloc Gun\n[Shift] RingBuffer 10s!</size>", _centerBoldStyle);

            float bw = 370f;
            float bx = x + (w - bw) * 0.5f;

            if (DrawButton(new Rect(bx, y + 250f, bw, 58f), "▶   START GAME", _btnGreenTex, _btnGreenHoverTex, 21))
            {
                _isTitleScreenOpen = false;
            }

            if (DrawButton(new Rect(bx, y + 322f, bw, 46f), "?   HOW TO PLAY  (CONTROLS)", _btnBlueTex, _btnBlueHoverTex, 16))
            {
                _titleShowingHelp = true;
            }

            if (DrawButton(new Rect(bx, y + 380f, bw, 42f), "✕   QUIT GAME", _btnRedTex, _btnRedHoverTex, 15))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }

            DrawPanel(new Rect(x + 28f, y + h - 92f, w - 56f, 68f), _cardBgTex, _borderGoldTex, 1.5f);
            GUI.Label(new Rect(x + 40f, y + h - 85f, w - 80f, 24f),
                "<color=#ffdd55><size=13><b>★  CREDITS · DEVELOPER  ★</b></size></color>", _centerBoldStyle);
            GUI.Label(new Rect(x + 40f, y + h - 60f, w - 80f, 28f),
                "<size=17><color=#ffffff><b>Onur Karyağ</b></color>   <color=#88ccff><b>·  23120954</b></color></size>   <color=#aabbcc><size=13>(DGDE307 · Iron Caravan)</size></color>",
                _centerBoldStyle);
        }

        // =====================================================================
        // İLK KARŞILAŞMA ENGEL BİLGİLENDİRME PENCERESİ (Oyunu Durdurur & Açıklar!)
        // =====================================================================
        private void DrawHazardBriefingPopup()
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _dimBgTex);

            float w = Mathf.Min(680f, Screen.width - 40f);
            float h = 340f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            DrawPanel(new Rect(x, y, w, h), _panelBgTex, _pulseGoldTex, 3f);
            DrawPanel(new Rect(x + 3f, y + 3f, w - 6f, 54f), _bannerWarnBgTex, _borderGoldTex, 1f);

            GUI.Label(new Rect(x + 16f, y + 12f, w - 32f, 36f), _hazardPopupTitle, _titleStyle);

            DrawPanel(new Rect(x + 24f, y + 72f, w - 48f, 186f), _cardBgTex, _borderSubtleTex, 1f);
            GUI.Label(new Rect(x + 40f, y + 84f, w - 80f, 164f), _hazardPopupBody, _textStyle);

            if (DrawButton(new Rect(x + (w - 290f) * 0.5f, y + h - 62f, 290f, 44f),
                "▶  GOT IT, CONTINUE [Space]", _btnGreenTex, _btnGreenHoverTex, 17))
            {
                _isHazardPopupOpen = false;
            }
        }

        // =====================================================================
        // HER ZAMAN GÖRÜNÜR ÜST HIZLI MENÜ ÇUBUĞU (Akıllı Yanıp Sönme ile!)
        // =====================================================================
        private void DrawQuickAccessDockBar()
        {
            float pulse = Mathf.PingPong(Time.unscaledTime * 3.2f, 1f);
            bool blinkPhase = pulse > 0.45f;

            bool needBridge  = _locomotive != null && _locomotive.IsBlockedByCanyon && !IsBridgeBuilt(SteppeTrackNetwork.ActiveRouteCanyonIndex);
            bool needMap     = _locomotive != null && _locomotive.IsAtRouteGoal && !needBridge;
            bool hasNoActiveQuest = _market != null &&
                                    !_market.IsDegirmenkoyOrderAccepted &&
                                    !_market.IsDemirkayaOrderAccepted &&
                                    !_market.IsTuzovasiOrderAccepted &&
                                    !_market.IsIpekhanOrderAccepted &&
                                    !_market.IsKomurtepeOrderAccepted;
            bool needMarket  = !needBridge && (hasNoActiveQuest || (_market != null && _market.InventoryCount > 0 && _locomotive != null && _locomotive.IsAtRouteGoal));

            float dockW = 468f;
            float dockH = 48f;
            float dx = (Screen.width - dockW) * 0.5f;
            float dy = 10f;

            DrawPanel(new Rect(dx, dy, dockW, dockH), _panelBgTex, needBridge && blinkPhase ? _btnRedHoverTex : _borderGoldTex, 2f);

            float bw = 108f;
            float bh = 36f;
            float gap = 8f;
            float bx = dx + 6f;
            float by = dy + 6f;

            // 1. MAP [M]
            Texture2D mapBg = (needMap && blinkPhase) ? _pulseGoldTex : _btnGreenTex;
            if (DrawDockButton(new Rect(bx, by, bw, bh), _iconTrain, "Map [M]", mapBg, _btnGreenHoverTex, needMap && blinkPhase))
                ToggleDirectScreen(ScreenMap);

            // 2. MARKET [P]
            Texture2D mktBg = (needMarket && blinkPhase) ? _pulseGoldTex : _btnAmberTex;
            if (DrawDockButton(new Rect(bx + (bw + gap), by, bw, bh), _iconDome, "Market [P]", mktBg, _btnAmberHoverTex, needMarket && blinkPhase))
                ToggleDirectScreen(ScreenMarket);

            // 3. BRIDGE [K]
            Texture2D brgBg = needBridge ? (blinkPhase ? _btnRedHoverTex : _pulseGoldTex) : _btnBlueTex;
            string brgTxt = needBridge ? "Bridge [K]!" : "Bridge [K]";
            if (DrawDockButton(new Rect(bx + (bw + gap) * 2f, by, bw, bh), _iconMine, brgTxt, brgBg, _btnBlueHoverTex, needBridge))
                ToggleDirectScreen(ScreenCanyon);

            // 4. HELP [H]
            if (DrawDockButton(new Rect(bx + (bw + gap) * 3f, by, bw, bh), _iconWindmill, "Help [H]", _btnBlueTex, _btnBlueHoverTex, false))
                ToggleDirectScreen(ScreenHelp);
        }

        private bool DrawDockButton(Rect r, Texture2D icon, string label, Texture2D bg, Texture2D hoverBg, bool highlightBorder)
        {
            bool hovered = r.Contains(Event.current.mousePosition);
            GUI.DrawTexture(r, (hovered || highlightBorder) ? _borderGoldTex : _borderSubtleTex);
            GUI.DrawTexture(new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f), hovered ? hoverBg : bg);

            if (icon != null)
                GUI.DrawTexture(new Rect(r.x + 5f, r.y + 6f, 24f, 24f), icon);

            int prev = _btnLabelStyle.fontSize;
            _btnLabelStyle.fontSize = 13;
            GUI.Label(new Rect(r.x + 28f, r.y, r.width - 30f, r.height), label, _btnLabelStyle);
            _btnLabelStyle.fontSize = prev;

            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        // =====================================================================
        // KOCAMAN, ÇAKIŞMASIZ ÜST-ORTA TELGRAF & ACİL ÖNCELİK BANDI
        // =====================================================================
        private void DrawBigLiveBanner()
        {
            // Haydut saldırısı aktifken aynı yeri kırmızı savaş uyarısına bırak
            if (BanditWaveController.IsWaveActive) return;

            // Sol (328px) ve Sağ (330px) kutularla ASLA çakışmayan tam orta genişlik!
            float maxSafeW = Mathf.Max(340f, Screen.width - 704f);
            float w = Mathf.Min(580f, maxSafeW);
            float h = 58f;
            float x = (Screen.width - w) * 0.5f;
            float y = 64f;

            // 1. EN ACİL DURUMLAR (Fırtına / Yıkık Köprü / Kopan Vagon) her şeyin üstüne çıkar!
            if (TryGetUrgentPriorityAlert(out string urgentMsg))
            {
                float pulse = Mathf.PingPong(Time.unscaledTime * 4f, 1f);
                DrawPanel(new Rect(x, y, w, h), _bannerWarnBgTex, pulse > 0.5f ? _pulseGoldTex : _borderGoldTex, 2.5f);
                GUI.Label(new Rect(x + 12f, y + 4f, w - 24f, h - 8f), $"<size=15><b>{urgentMsg}</b></size>", _centerBoldStyle);
                return;
            }

            // 2. CANLI TELGRAF BİLDİRİMİ (Eğitim adımları 1..7 bitene kadar ve inecek yolcu varken adımı gizlemez!)
            if (_tutorialStep >= 7 && StationController.DisembarkablePassengersCount == 0 && _bigBannerTimer > 0f && !string.IsNullOrEmpty(_bigBannerText))
            {
                Texture2D bg = _bigBannerIsWarning ? _bannerWarnBgTex
                             : (_bigBannerIsSuccess ? _victoryBgTex : _bannerInfoBgTex);
                DrawPanel(new Rect(x, y, w, h), bg, _borderGoldTex, 2f);
                GUI.Label(new Rect(x + 12f, y + 4f, w - 24f, h - 8f), $"<size=15><b>{_bigBannerText}</b></size>", _centerBoldStyle);
                return;
            }

            // 3. NORMAL AKIŞ: İLK KEZ OYNAYAN İÇİN SIRADAKİ NET ADIM (Yolda sorunsuz sürerken "[W] sür" yazısı gizlenir!)
            string guide = GetLiveOnboardingStep(out bool shouldPulse);
            if (string.IsNullOrEmpty(guide)) return;

            float gPulse = Mathf.PingPong(Time.unscaledTime * 3.6f, 1f);
            Texture2D border = (shouldPulse && gPulse > 0.45f) ? _pulseGoldTex : _borderSubtleTex;
            Texture2D boxBg  = (shouldPulse && gPulse > 0.45f) ? _bannerInfoBgTex : _panelBgTex;
            DrawPanel(new Rect(x, y, w, h), boxBg, border, shouldPulse ? 2.2f : 1.5f);
            GUI.Label(new Rect(x + 12f, y + 4f, w - 24f, h - 8f), $"<size=14>{guide}</size>", _centerBoldStyle);
        }

        private bool TryGetUrgentPriorityAlert(out string message)
        {
            message = null;
            if (_locomotive == null) return false;

            if (_locomotive.IsSaltStormActive)
            {
                float dist = _locomotive.DistanceToStormShelter;
                message = _locomotive.IsStalledByStorm
                    ? $"URGENT — SALT STORM! Speed {_locomotive.EffectiveSpeed:F0} < 27 m/s (STALLED)! Press [X] (SplitAfter O(1)) & reach SHELTER ({dist:F0}m)!"
                    : $"SALT STORM! Speed OK — drive [W] into the green 3D SHELTER ({dist:F0}m ahead) to clear the storm!";
                return true;
            }

            if (_locomotive.IsBlockedByCanyon && !IsBridgeBuilt(SteppeTrackNetwork.ActiveRouteCanyonIndex))
            {
                string which = SteppeTrackNetwork.ActiveRouteCanyonIndex == 1 ? "NORTH CANYON BRIDGE" : "SOUTH CANYON BRIDGE";
                message = $"URGENT — {which} BROKEN! Press [K] to build it (ArrayStack Undo/Redo + BFS) or detour via [M]!";
                return true;
            }

            if (_locomotive.IsCaravanSplit)
            {
                message = "URGENT — WAGONS DETACHED! Reverse [S] to recouple (Concat O(1)) or hold [Shift] to rewind!";
                return true;
            }

            return false;
        }

        private void AdvanceTutorialProgress()
        {
            if (_tutorialStep >= 7 || _locomotive == null || _market == null) return;

            // Adımlar ASLA süreyle otomatik geçmez; oyuncu adımı gerçekten tamamlayana kadar bekler!
            switch (_tutorialStep)
            {
                case 0: // 1. Yolcu Vagonu Al [2]
                    if (_locomotive.PassengerCapacity > 0) _tutorialStep = 1;
                    break;

                case 1: // 2. Perona Yolcu Çağır [E]
                    if (StationController.WaitingPassengersCount > 0 || StationController.BoardedPassengersCount > 0) _tutorialStep = 2;
                    break;

                case 2: // 3. Yolcuyu Trene Bindir [F]
                    if (StationController.BoardedPassengersCount > 0) _tutorialStep = 3;
                    break;

                case 3: // 4. Kargo Vagonu Al [1]
                    if (_locomotive.CargoCapacity > 0) _tutorialStep = 4;
                    break;

                case 4: // 5. İlk Şehir Görevini Al [P]
                    if (HasAnyAcceptedOrder()) _tutorialStep = 5;
                    break;

                case 5: // 6. Ucuz Görev Malı Yükle [P]
                    if (_market.InventoryCount > 0) _tutorialStep = 6;
                    break;

                case 6: // 7. Yola Çık [W]
                    if (_locomotive.CurrentDistance > 12f)
                    {
                        _tutorialStep = 7;
                        PushBigBanner("✓ TUTORIAL COMPLETE! Arrive to drop off passengers [F] (+30 Gold) & sell goods in Market [P]!", isSuccess: true, duration: 5.0f);
                    }
                    break;
            }
        }

        private string GetLiveOnboardingStep(out bool shouldPulse)
        {
            shouldPulse = false;
            if (_locomotive == null || _market == null) return "Welcome to Iron Caravan!";
            if (_market.IsAllCitiesRevived)
                return "<color=#66ff88><b>VICTORY! ALL 5 CITIES REVIVED!</b></color> You are free to explore the steppe.";

            // PRESENTATION-READY 7-STEP ONBOARDING: Names the live data structure on every step!
            if (_tutorialStep < 7)
            {
                shouldPulse = true;
                return _tutorialStep switch
                {
                    0 => "<color=#ffeb77><b>STEP 1/7 (DoublyLinkedList):</b></color> Press <b>[2]</b> to attach a Passenger Wagon (50 Gold · 4 seats · +30 Gold/guest).",
                    1 => "<color=#66ff88><b>✓ Wagon Attached!</b></color> <color=#ffeb77><b>STEP 2/7 (RingQueue FIFO + ObjectPool):</b></color> Press <b>[E]</b> to summon passengers (up to 4)!",
                    2 => "<color=#66ff88><b>✓ Passengers Queued!</b></color> <color=#ffeb77><b>STEP 3/7 (FIFO Dequeue):</b></color> Press <b>[F]</b> to board before 20s patience runs out!",
                    3 => "<color=#66ff88><b>✓ Passengers Boarded!</b></color> <color=#ffeb77><b>STEP 4/7 (DoublyLinkedList.AddLast):</b></color> Press <b>[1]</b> to attach a Cargo Wagon (80 Gold · 10t)!",
                    4 => "<color=#66ff88><b>✓ Cargo Wagon Ready!</b></color> <color=#ffeb77><b>STEP 5/7 (UIScreenStack):</b></color> Open <b>[Market [P]]</b> and accept the active city order (+100 Gold)!",
                    5 => "<color=#66ff88><b>✓ Order Accepted!</b></color> <color=#ffeb77><b>STEP 6/7 (Custom MergeSort):</b></color> Buy CHEAP (green) order goods in <b>[Market [P]]</b> (10t cap)!",
                    _ => _locomotive.CurrentSpeed > 1f
                        ? ""
                        : $"<color=#66ff88><b>✓ Cargo Loaded!</b></color> <color=#ffeb77><b>STEP 7/7:</b></color> Hold <b>[W]</b> to drive toward <b>{SelectedCityName.ToUpper()}</b>!"
                };
            }

            // POST-TUTORIAL LIVE STEP GUIDE (1. Drop Off -> 2. Sell -> 3. [M] Route -> 4. [P] Order -> 5. Buy Cheap -> 6. Board -> 7. [W] Drive)
            int nearCity = SteppeTrackNetwork.GetNearestCity(_locomotive.transform.position, 18f);
            if (nearCity >= 0)
            {
                // 1. DROP OFF ARRIVING PASSENGERS (+30 Gold each)
                int disembarkCount = StationController.DisembarkablePassengersCount;
                if (disembarkCount > 0)
                {
                    shouldPulse = true;
                    int reward = disembarkCount * MarketBoard.PassengerTicketReward;
                    return $"<color=#ffeb55><b>1. DROP OFF PASSENGERS:</b></color> <b>{disembarkCount} onboard</b> — press <b>[F]</b> to disembark (<b>+{reward} Gold</b>)!";
                }

                // 2. SELL PROFITABLE / ORDER GOODS
                CityId cityHere = (CityId)nearCity;
                if (_soldAtCityVisit != nearCity && _market.InventoryCount > 0 && HasProfitableCargoForCity(cityHere))
                {
                    shouldPulse = true;
                    return "<color=#66ff88><b>2. SELL CARGO:</b></color> Open <b>[Market [P]]</b> and sell goods needed here to complete the order (+100 Gold)!";
                }

                // 3. SELECT NEXT ROUTE ON MAP (Dijkstra + MinHeap)
                if (_locomotive.IsAtRouteGoal)
                {
                    shouldPulse = true;
                    return "<color=#88ff99><b>3. PLAN ROUTE (Dijkstra + MinHeap):</b></color> Arrived! Open <b>[Map [M]]</b> to pick your next city!";
                }

                // 4. ACCEPT OPEN ORDER ALONG THE CHOSEN ROUTE
                if (TryGetNextUnacceptedOrderOnRoute(out CityId nextQuestCity))
                {
                    shouldPulse = true;
                    return $"<color=#ffdd66><b>4. ACCEPT ORDER:</b></color> Open <b>[Market [P]]</b> and accept the <b>{CityEn(nextQuestCity).ToUpper()}</b> order (+100 Gold)!";
                }

                // 5. BUY CHEAP LOCAL GOODS BEFORE DEPARTING
                if (CanBuyLocalCheapGoodAt(cityHere) && !HasGoodBoughtAt(cityHere))
                {
                    shouldPulse = true;
                    return $"<color=#ffdd66><b>5. BUY CHEAP GOODS (MergeSort):</b></color> Open <b>[Market [P]]</b> and buy cheap (green) goods at {CityEn(cityHere)}!";
                }

                // 6. BOARD NEW PASSENGERS FROM PLATFORM
                if (_locomotive.PassengerCapacity > 0 && StationController.BoardedPassengersCount == 0)
                {
                    shouldPulse = true;
                    return "<color=#ffeb77><b>6. BOARD PASSENGERS (RingQueue FIFO):</b></color> Press <b>[E]</b> to summon, then <b>[F]</b> to board (+30 Gold/guest)!";
                }
            }

            else if (SteppeTrackNetwork.GetNearestCity(_locomotive.transform.position, 28f) < 0)
            {
                _soldAtCityVisit = -1;
                _market.ClearSaleHistory();
            }

            // EARLY DEPARTURE WARNINGS (3m - 90m) -> Reverse with [S]
            if (_locomotive.CurrentDistance > 3f && _locomotive.CurrentDistance < 90f)
            {
                CityId startCity = (CityId)_mapStartCity;
                if (CanBuyLocalCheapGoodAt(startCity) && !HasGoodBoughtAt(startCity))
                {
                    shouldPulse = true;
                    return "<color=#ffbb55><b>⚠️ FORGOT CHEAP CARGO!</b></color> Reverse with <b>[S]</b> and buy cheap goods in <b>[Market [P]]</b>!";
                }

                if (_locomotive.PassengerCapacity > 0 && StationController.BoardedPassengersCount == 0)
                {
                    shouldPulse = true;
                    return "<color=#ffbb55><b>⚠️ FORGOT PASSENGERS!</b></color> Reverse with <b>[S]</b> to the platform and press <b>[E]/[F]</b> (+30 Gold/guest)!";
                }
            }

            // Hide drive prompt once already moving
            if (_locomotive.CurrentSpeed > 1f)
            {
                return "";
            }

            int rem = Mathf.Max(0, Mathf.RoundToInt(SteppeTrackNetwork.TotalRouteLength - _locomotive.CurrentDistance));
            return $"<color=#99ddff><b>TARGET: {SelectedCityName.ToUpper()}</b></color> — Hold <b>[W]</b> to drive! (Remaining: {rem} m)";
        }

        private bool HasGoodBoughtAt(CityId city)
        {
            for (int i = 0; i < _market.InventoryCount; i++)
                if (_market.GetInventoryItem(i).PurchasedAt == city) return true;
            return false;
        }

        private bool CanBuyLocalCheapGoodAt(CityId city)
        {
            int cap = _locomotive != null ? _locomotive.CargoCapacity : 0;
            int freeTons = cap - _market.TotalInventoryWeight;
            if (freeTons <= 0) return false;

            for (int i = 0; i < _market.MarketCount; i++)
            {
                var g = _market.GetMarketItem(i);
                if (_market.IsCheapAt(g, city) && g.Weight <= freeTons && _market.Gold >= _market.GetPriceAt(g, city))
                    return true;
            }
            return false;
        }

        private bool HasAnyAcceptedOrder()
        {
            for (int c = 0; c < MarketBoard.TotalCityCount; c++)
                if (_market.IsOrderAccepted((CityId)c)) return true;
            return false;
        }

        private bool TryGetNextUnacceptedOrderOnRoute(out CityId nextCity)
        {
            int[] path = SteppeTrackNetwork.ActiveCityPath;
            if (path != null)
            {
                for (int i = 1; i < path.Length; i++)
                {
                    CityId cid = (CityId)path[i];
                    if (_market.IsOrderUnlocked(cid) && !_market.IsOrderAccepted(cid) && !_market.IsCityRevived(cid))
                    {
                        nextCity = cid;
                        return true;
                    }
                }
            }

            CityId goal = (CityId)_mapGoalCity;
            if (_market.IsOrderUnlocked(goal) && !_market.IsOrderAccepted(goal) && !_market.IsCityRevived(goal))
            {
                nextCity = goal;
                return true;
            }

            nextCity = CityId.Demirkaya;
            return false;
        }

        private static bool IsGoodWantedByCity(string goodName, CityId city)
        {
            return city switch
            {
                CityId.Degirmenkoy => goodName == "Kömür" || goodName == "Bakır" || goodName == "Demir",
                CityId.Demirkaya   => goodName == "Buğday" || goodName == "Tuz" || goodName == "Baharat",
                CityId.Tuzovasi    => goodName == "Buğday" || goodName == "Demir",
                CityId.Ipekhan     => goodName == "Tuz" || goodName == "Kömür",
                CityId.Komurtepe   => goodName == "Baharat" || goodName == "Bakır" || goodName == "Demir",
                _                  => false
            };
        }

        private bool HasProfitableCargoForCity(CityId city)
        {
            for (int i = 0; i < _market.InventoryCount; i++)
            {
                if (!_market.IsCheapAt(_market.GetInventoryItem(i), city)) return true;
            }
            return false;
        }

        // Bu şehir, [M] Haritasında şu an AÇIK olan seçili güzergahın hedef/durak şehirlerinden biri mi?
        private bool IsCityOnOpenDestinationRoute(int cityIndex)
        {
            if (cityIndex == _mapGoalCity) return true;
            int[] path = SteppeTrackNetwork.ActiveCityPath;
            if (path == null) return false;
            for (int i = 1; i < path.Length; i++)
            {
                if (path[i] == cityIndex) return true;
            }
            return false;
        }

        // Pure display mappers so Game.Simulation internals & all 42 unit tests stay 100% untouched!
        private static string CityEn(CityId cid) => SteppeTrackNetwork.CityNames[(int)cid];

        private static string GoodEn(string internalName) => internalName switch
        {
            "Buğday"  => "Wheat",
            "Tuz"     => "Salt",
            "Baharat" => "Spice",
            "Kömür"   => "Coal",
            "Bakır"   => "Copper",
            "Demir"   => "Iron",
            _         => internalName
        };

        private static string OrderTitleEn(CityId cid) => cid switch
        {
            CityId.Degirmenkoy => "Millhaven (Ore)",
            CityId.Demirkaya   => "Ironrock (Food)",
            CityId.Tuzovasi    => "Saltplain (Build)",
            CityId.Ipekhan     => "Silkkeep (Caravan)",
            CityId.Komurtepe   => "Coalpeak (Industry)",
            _                  => "City Order"
        };

        private string OrderProgressEn(CityId cid) => cid switch
        {
            CityId.Degirmenkoy => $"Coal {_market.DeliveredCoal}/1 · Copper {_market.DeliveredCopper}/1 · Iron {_market.DeliveredIron}/1 (9t)",
            CityId.Demirkaya   => $"Wheat {_market.DeliveredWheat}/1 · Salt {_market.DeliveredSalt}/1 · Spice {_market.DeliveredSpice}/1 (9t)",
            CityId.Tuzovasi    => $"Wheat {_market.TuzovasiWheat}/2 · Iron {_market.TuzovasiIron}/2 (12t · 2 Wagons)",
            CityId.Ipekhan     => $"Salt {_market.IpekhanSalt}/2 · Coal {_market.IpekhanCoal}/2 (14t · 2 Wagons)",
            CityId.Komurtepe   => $"Spice {_market.KomurtepeSpice}/2 · Copper {_market.KomurtepeCopper}/3 · Iron {_market.KomurtepeIron}/1 (15t)",
            _                  => ""
        };

        private static string OrderHowToEn(CityId cid) => cid switch
        {
            CityId.Degirmenkoy => "Buy cheap Ore at Ironrock -> sell at Millhaven!",
            CityId.Demirkaya   => "Buy cheap Food at Millhaven -> sell at Ironrock!",
            CityId.Tuzovasi    => "2 Wheat (Millhaven) + 2 Iron (Ironrock) -> Saltplain!",
            CityId.Ipekhan     => "2 Salt + 2 Coal (Saltplain) -> sell at Silkkeep!",
            CityId.Komurtepe   => "Spice/Copper (Silkkeep) + Iron (Ironrock) -> Coalpeak!",
            _                  => ""
        };

        private static string TranslateGoldLogEn(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return raw;
            return raw
                .Replace("Altın", "Gold")
                .Replace("Buğday", "Wheat")
                .Replace("Tuz", "Salt")
                .Replace("Baharat", "Spice")
                .Replace("Kömür", "Coal")
                .Replace("Bakır", "Copper")
                .Replace("Demir", "Iron")
                .Replace("Değirmenköy", "Millhaven")
                .Replace("Demirkaya", "Ironrock")
                .Replace("Tuzovası", "Saltplain")
                .Replace("İpekhan", "Silkkeep")
                .Replace("Kömürtepe", "Coalpeak")
                .Replace("Görev Ödülü!", "Order Bonus!")
                .Replace("satışı geri alındı", "sale undone")
                .Replace("alımı", "bought")
                .Replace("satışı", "sold")
                .Replace("iade", "refund")
                .Replace("hurda", "scrap")
                .Replace("Kargo Vagonu", "Cargo Wagon")
                .Replace("Yolcu Vagonu", "Passenger Wagon")
                .Replace("Zırhlı Vagon", "Armored Wagon");
        }

        // SOL ALT ANLAŞILIR "ACTIVE ORDERS & GOLD" KARTI!
        private void DrawHudOrdersCard()
        {
            if (_market == null) return;

            float gx = 12f;
            float gw = 435f;
            float gh = 268f;
            float gy = Screen.height - gh - 12f;

            DrawPanel(new Rect(gx, gy, gw, gh), _panelBgTex, _borderGoldTex, 2f);

            int seats = _locomotive != null ? _locomotive.PassengerCapacity : 0;
            int cargoCap = _locomotive != null ? _locomotive.CargoCapacity : 0;

            if (_iconCoin != null)
                GUI.DrawTexture(new Rect(gx + 14f, gy + 10f, 24f, 24f), _iconCoin);

            GUI.Label(new Rect(gx + 44f, gy + 8f, gw - 58f, 30f),
                $"<size=20><color=#ffdd55><b>{_market.Gold} GOLD</b></color></size>   <color=#aaddff>Seats: {seats} · Cargo: {_market.TotalInventoryWeight}/{cargoCap}t</color>",
                _textStyle);

            GUI.DrawTexture(new Rect(gx + 12f, gy + 42f, gw - 24f, 1f), _borderSubtleTex);

            int nearCity = _locomotive != null ? SteppeTrackNetwork.GetNearestCity(_locomotive.transform.position, 18f) : -1;
            int totalActive = 0;
            for (int c = 0; c < MarketBoard.TotalCityCount; c++)
                if (_market.IsOrderAccepted((CityId)c) && !_market.IsCityRevived((CityId)c)) totalActive++;

            GUI.Label(new Rect(gx + 14f, gy + 48f, gw - 28f, 24f),
                $"<color=#ffdd55><b>ACTIVE ORDERS  ({totalActive} Active · {_market.RevivedCityCount}/5 Cities Revived):</b></color>",
                _smallTextStyle);

            float ty = gy + 74f;
            int shownActive = 0;
            int firstShown = -1;

            int[] priorityCities = { nearCity, _mapGoalCity, 0, 1, 2, 3, 4 };
            for (int p = 0; p < priorityCities.Length && shownActive < 2; p++)
            {
                int c = priorityCities[p];
                if (c < 0 || c >= MarketBoard.TotalCityCount || c == firstShown) continue;
                CityId cid = (CityId)c;
                if (!_market.IsOrderAccepted(cid) || _market.IsCityRevived(cid)) continue;

                bool isCurrentCity = c == nearCity;
                string badge = isCurrentCity ? " (HERE!)" : (c == _mapGoalCity ? " (TARGET)" : "");
                DrawPanel(new Rect(gx + 12f, ty, gw - 24f, 64f), _cardBgTex, isCurrentCity ? _pulseGoldTex : _btnGreenHoverTex, isCurrentCity ? 1.8f : 1f);
                GUI.Label(new Rect(gx + 20f, ty + 3f, gw - 40f, 20f),
                    $"<color=#88ff99><b>► {CityEn(cid).ToUpper()}{badge} (+100 Gold)</b></color>", _smallTextStyle);
                GUI.Label(new Rect(gx + 20f, ty + 22f, gw - 40f, 20f),
                    $"<b>Needs:</b> {OrderProgressEn(cid)}", _smallTextStyle);
                GUI.Label(new Rect(gx + 20f, ty + 41f, gw - 40f, 20f),
                    $"<color=#ffdd88><b>Tip:</b> {OrderHowToEn(cid)}</color>", _smallTextStyle);

                ty += 69f;
                if (shownActive == 0) firstShown = c;
                shownActive++;
            }

            if (shownActive == 0)
            {
                DrawPanel(new Rect(gx + 12f, ty, gw - 24f, 88f), _cardBgTex, _borderGoldTex, 1f);
                if (_market.IsAllCitiesRevived)
                {
                    GUI.Label(new Rect(gx + 20f, ty + 18f, gw - 40f, 52f),
                        "<color=#66ff88><b>VICTORY! ALL 5 CITY ORDERS COMPLETED!</b></color>", _textStyle);
                }
                else if (seats == 0 && cargoCap == 0)
                {
                    GUI.Label(new Rect(gx + 20f, ty + 8f, gw - 40f, 24f),
                        "<color=#ffdd66><b>STEP 1: Attach Wagons (DoublyLinkedList)!</b></color>", _textStyle);
                    GUI.Label(new Rect(gx + 20f, ty + 34f, gw - 40f, 46f),
                        "Press <b>[2]</b> Passenger Wagon (50g) & <b>[1]</b> Cargo Wagon (80g), then accept an order in <b>[Market [P]]</b>!",
                        _smallTextStyle);
                }
                else
                {
                    GUI.Label(new Rect(gx + 20f, ty + 8f, gw - 40f, 24f),
                        "<color=#ffdd66><b>STEP 2: No active city order yet!</b></color>", _textStyle);
                    GUI.Label(new Rect(gx + 20f, ty + 34f, gw - 40f, 46f),
                        "Open <b>[Market [P]]</b> above and accept an open city order to earn <b>+100 Gold</b>!",
                        _smallTextStyle);
                }
            }

            GUI.DrawTexture(new Rect(gx + 12f, gy + gh - 52f, gw - 24f, 1f), _borderSubtleTex);
            string lastGold = _market.GoldLogCount > 0
                ? $"Last: {TranslateGoldLogEn(_market.GetGoldLog(0))}"
                : "<color=#99b8cc>Earn Gold from Guests (+30g) & 2x City Trade!</color>";
            GUI.Label(new Rect(gx + 14f, gy + gh - 48f, gw - 28f, 22f), lastGold, _smallTextStyle);

            string bridgeLine = (_bridgesBuilt[0] && _bridgesBuilt[1])
                ? "<color=#66ff88><b>[✓] Both Canyon Bridges Built (2/2)!</b></color>"
                : $"<color=#ffbb66>Bridges: {(_bridgesBuilt[0] ? 1 : 0) + (_bridgesBuilt[1] ? 1 : 0)}/2 built · {(totalActive > 2 ? $"+{totalActive - 2} more in [P]" : "[Bridge [K]]")}</color>";
            GUI.Label(new Rect(gx + 14f, gy + gh - 26f, gw - 28f, 22f), bridgeLine, _smallTextStyle);
        }

        private void DrawMainMenu(float x, float y, float w, float h)
        {
            GUI.Label(new Rect(x + 40f, y + 66f, w - 80f, 30f),
                "<color=#cce2ff>Click a screen or press a number key (managed by <b>UIScreenStack / ArrayStack</b>):</color>",
                _textStyle);

            float bx = x + 130f;
            float bw = w - 260f;
            float bh = 54f;
            float by = y + 114f;

            if (DrawButton(new Rect(bx, by, bw, bh), "[4]   5-CITY STEPPE MAP   (Dijkstra + MinHeap + BFS)", _btnGreenTex, _btnGreenHoverTex))
                _screenStack.Open(ScreenMap);

            if (DrawButton(new Rect(bx, by + 68f, bw, bh), "[3]   MARKET & 5 CITY ORDERS   (MergeSort + ArrayStack)", _btnAmberTex, _btnAmberHoverTex))
                _screenStack.Open(ScreenMarket);

            if (DrawButton(new Rect(bx, by + 136f, bw, bh), "[1]   CANYON TRACK EDITOR   (Command Pattern + Undo/Redo)", _btnBlueTex, _btnBlueHoverTex))
                _screenStack.Open(ScreenCanyon);

            if (DrawButton(new Rect(bx, by + 204f, bw, bh), "[2]   CONTROLS & DATA STRUCTURES GUIDE", _btnBlueTex, _btnBlueHoverTex))
                _screenStack.Open(ScreenHelp);

            if (DrawButton(new Rect(bx, by + 286f, bw, 48f), "[Esc]   RESUME GAME", _btnRedTex, _btnRedHoverTex))
            {
                _screenStack.CloseAll();
                _isScreenStackOpen = false;
            }
        }

        private void DrawCanyonEditor(float x, float y, float w)
        {
            float tabY = y + 58f;
            string tab0 = _bridgesBuilt[0] ? "✓ Bridge 1: South (Millhaven - Ironrock)" : "Bridge 1: South (Millhaven - Ironrock)";
            string tab1 = _bridgesBuilt[1] ? "✓ Bridge 2: North (Ironrock - Coalpeak)"  : "Bridge 2: North (Ironrock - Coalpeak)";
            if (DrawButton(new Rect(x + 28f, tabY, 396f, 30f), tab0,
                _editingCanyonIndex == 0 ? _btnAmberTex : _btnBlueTex, _btnAmberHoverTex, 13))
            {
                _editingCanyonIndex = 0;
            }
            if (DrawButton(new Rect(x + 436f, tabY, 396f, 30f), tab1,
                _editingCanyonIndex == 1 ? _btnAmberTex : _btnBlueTex, _btnAmberHoverTex, 13))
            {
                _editingCanyonIndex = 1;
            }

            bool isDone = _bridgesBuilt[_editingCanyonIndex];
            string statusLine = isDone
                ? "<color=#66ff88><b>BRIDGE COMPLETE (BFS Verified)! The 3D canyon bridge is now open!</b></color>"
                : $"<color=#ffdd66>{_editorFeedback}</color>";

            GUI.Label(new Rect(x + 28f, y + 94f, w - 56f, 24f), statusLine, _textStyle);
            GUI.Label(new Rect(x + 28f, y + 118f, w - 56f, 22f),
                $"<b>Undo Stack:</b> {_history.UndoCount}   |   <b>Redo Stack:</b> {_history.RedoCount}   |   <color=#aaddff>Click tiles to lay tracks (<b>ArrayStack O(1)</b>)!</color>",
                _smallTextStyle);

            float tileSize = 58f;
            float gap = 5f;
            float gridW = _grid.Width * (tileSize + gap);
            float startX = x + (w - gridW) * 0.5f;
            float startY = y + 146f;

            for (int gy = 0; gy < _grid.Height; gy++)
            {
                for (int gx = 0; gx < _grid.Width; gx++)
                {
                    Rect r = new Rect(startX + gx * (tileSize + gap), startY + gy * (tileSize + gap), tileSize, tileSize);

                    if (gx == _cursorX && gy == _cursorY)
                        GUI.DrawTexture(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), _cursorTex);

                    TileKind kind = _grid.GetTile(gx, gy);
                    GUI.DrawTexture(r, GetTextureForTile(kind));

                    if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                    {
                        _cursorX = gx;
                        _cursorY = gy;
                        ToggleTrackAt(gx, gy);
                    }

                    string label = kind switch
                    {
                        TileKind.Start => "START",
                        TileKind.Goal  => "CITY",
                        TileKind.Rock  => "ROCK",
                        TileKind.Track => "=== ",
                        _              => ""
                    };
                    if (!string.IsNullOrEmpty(label))
                        GUI.Label(r, label, _tileStyle);
                }
            }

            float ctrlY = startY + _grid.Height * (tileSize + gap) + 14f;
            if (DrawButton(new Rect(x + 220f, ctrlY, 200f, 38f), "↩  Undo [Z]", _btnAmberTex, _btnAmberHoverTex))
            {
                if (_history.Undo()) { SyncBridgeState(); _editorFeedback = "Undo applied (ArrayStack O(1))."; }
            }
            if (DrawButton(new Rect(x + 440f, ctrlY, 200f, 38f), "↪  Redo [Y]", _btnBlueTex, _btnBlueHoverTex))
            {
                if (_history.Redo()) { SyncBridgeState(); _editorFeedback = "Redo applied (ArrayStack O(1))."; }
            }
        }

        private void DrawHelpScreen(float x, float y, float w)
        {
            DrawPanel(new Rect(x + 28f, y + 66f, w - 56f, 480f), _cardBgTex, _borderSubtleTex, 1f);
            float ty = y + 82f;
            float lh = 34f;

            GUI.Label(new Rect(x + 48f, ty, w - 96f, 28f), "<b>[W / S]</b>  Drive Forward / Reverse along 5-city curved railway", _textStyle); ty += lh;
            GUI.Label(new Rect(x + 48f, ty, w - 96f, 28f), "<b>[M]</b>  <color=#88ff99><b>5-City Visual Map</b></color> — Dijkstra (MinHeap) + BFS shortest path", _textStyle); ty += lh;
            GUI.Label(new Rect(x + 48f, ty, w - 96f, 28f), "<b>[P] / [K] / [Tab]</b>  Market (MergeSort) · Canyon Bridge (ArrayStack Undo) · Menu Stack", _textStyle); ty += lh;
            GUI.Label(new Rect(x + 48f, ty, w - 96f, 28f), "<b>[1 / 2 / 3]</b>  Cargo (80g) · Passenger (50g) · Armored Turret (120g) — DoublyLinkedList", _textStyle); ty += lh;
            GUI.Label(new Rect(x + 48f, ty, w - 96f, 28f), "<b>[4 / 5] / [X]</b>  Detach Wagon (50% scrap) · Split Caravan O(1) (SplitAfter / Concat)", _textStyle); ty += lh;
            GUI.Label(new Rect(x + 48f, ty, w - 96f, 28f), "<b>[E / F]</b>  Call & Board/Drop Guests — RingQueue FIFO + Lazy Cancel + ObjectPool", _textStyle); ty += lh;
            GUI.Label(new Rect(x + 48f, ty, w - 96f, 28f), "<b>[C]</b>  Auto-Arrange Wagons using LinkedList MergeSort (No Array Copy!)", _textStyle); ty += lh;
            GUI.Label(new Rect(x + 48f, ty, w - 96f, 28f), "<b>[Q] + MOUSE CLICK</b>  Shoot Bandit Carts via Physics.RaycastNonAlloc (+25g)", _textStyle); ty += lh;
            GUI.Label(new Rect(x + 48f, ty, w - 96f, 28f), "<b>[Shift] (Hold)</b>  <color=#66ffcc>Time Compass — 10s Zero-GC Rewind (500-slot RingBuffer)</color>", _textStyle); ty += lh;
            GUI.Label(new Rect(x + 48f, ty + 10f, w - 96f, 44f),
                "<color=#ffdd66><b>GOAL:</b> Trade across all 5 steppe cities, complete every city's order (+100 Gold each), and revive the entire railway!</color>",
                _textStyle);
        }

        private void DrawMarketScreen(float x, float y, float w)
        {
            CityId city = GetCurrentCity();
            int cargoCap = _locomotive != null ? _locomotive.CargoCapacity : 0;

            if (_market.IsAllCitiesRevived)
            {
                DrawPanel(new Rect(x + 24f, y + 58f, w - 48f, 34f), _victoryBgTex, _borderGoldTex, 1f);
                GUI.Label(new Rect(x + 34f, y + 62f, w - 68f, 26f),
                    "<color=#ffffff><b>VICTORY! ALL 5 STEPPE CITIES HAVE BEEN REVIVED!</b></color>",
                    _centerBoldStyle);
            }
            else
            {
                GUI.Label(new Rect(x + 26f, y + 58f, 340f, 28f),
                    $"<color=#88ff99><b>CITY: {CityEn(city).ToUpper()}</b></color>", _textStyle);
                if (_iconCoin != null)
                    GUI.DrawTexture(new Rect(x + 372f, y + 60f, 22f, 22f), _iconCoin);
                GUI.Label(new Rect(x + 400f, y + 58f, 440f, 28f),
                    $"<color=#ffdd55><b>{_market.Gold} GOLD</b></color>   |   <b>CARGO: {_market.TotalInventoryWeight}/{cargoCap} Tons</b>",
                    _textStyle);
            }

            DrawPanel(new Rect(x + 24f, y + 90f, w - 48f, 152f), _cardBgTex, _borderSubtleTex, 1f);
            GUI.Label(new Rect(x + 34f, y + 95f, w - 68f, 22f),
                "<color=#ffdd55><b>CITY ORDERS — Buy requested goods cheap elsewhere and SELL THEM AT THAT CITY (+100 Gold):</b></color>",
                _smallTextStyle);

            float qy = y + 120f;
            for (int c = 0; c < MarketBoard.TotalCityCount; c++)
            {
                CityId cid = (CityId)c;
                bool unlocked = _market.IsOrderUnlocked(cid);
                bool revived = _market.IsCityRevived(cid);
                bool accepted = _market.IsOrderAccepted(cid);
                bool isHere = cid == city;
                bool onOpenRoute = IsCityOnOpenDestinationRoute(c);

                string cityPrefix = isHere ? "<color=#88ff99>► </color>" : "  ";
                string progText;
                if (!unlocked)
                    progText = "<color=#778899>LOCKED — Unlocks when visiting a neighboring city</color>";
                else if (revived)
                    progText = "<color=#66ff88><b>REVIVED! (+100 Gold Earned)</b></color>";
                else if (!accepted && !onOpenRoute)
                    progText = "<color=#99aabb>Route closed — select this city on [M] Map to unlock order!</color>";
                else
                    progText = OrderProgressEn(cid);

                GUI.Label(new Rect(x + 34f, qy, 210f, 22f), $"{cityPrefix}<b>{OrderTitleEn(cid)}</b>", _smallTextStyle);
                GUI.Label(new Rect(x + 248f, qy, 385f, 22f), progText, _smallTextStyle);

                if (!unlocked)
                {
                    DrawDisabledButton(new Rect(x + w - 210f, qy - 1f, 174f, 22f), "LOCKED", 12);
                }
                else if (!accepted && !revived)
                {
                    if (onOpenRoute)
                    {
                        if (DrawButton(new Rect(x + w - 210f, qy - 1f, 174f, 22f), "Accept Order (+100)", _btnAmberTex, _btnAmberHoverTex, 13))
                        {
                            _market.AcceptOrder(cid);
                            _marketFeedback = $"{CityEn(cid)} order accepted! Buy cheap goods and deliver them.";
                            PushBigBanner($"ORDER ACCEPTED: {CityEn(cid)} ({OrderProgressEn(cid)})!", false);
                        }
                    }
                    else
                    {
                        DrawDisabledButton(new Rect(x + w - 210f, qy - 1f, 174f, 22f), "Route Closed ([M])", 12);
                    }
                }
                else if (!revived)
                {
                    GUI.Label(new Rect(x + w - 210f, qy, 174f, 22f), "<color=#66ff88><b>ACTIVE</b></color>", _centerBoldStyle);
                }
                else
                {
                    GUI.Label(new Rect(x + w - 210f, qy, 174f, 22f), "<color=#ffdd55><b>COMPLETED</b></color>", _centerBoldStyle);
                }

                qy += 24f;
            }

            if (cargoCap == 0 && _locomotive != null)
            {
                DrawPanel(new Rect(x + 24f, y + 243f, w - 266f, 28f), _bannerWarnBgTex, _pulseGoldTex, 1.5f);
                GUI.Label(new Rect(x + 32f, y + 246f, w - 282f, 22f),
                    "<color=#ffeb77><b>You need a Cargo Wagon to buy goods! Attach one here -></b></color>", _smallTextStyle);
                if (DrawButton(new Rect(x + w - 238f, y + 243f, 214f, 28f), "+ Buy Cargo Wagon (80)", _btnGreenTex, _btnGreenHoverTex, 13))
                {
                    _locomotive.BuyCargoWagonFromUI();
                    SetMarketNotice("✓ Cargo Wagon (10t) attached! You can now buy cheap (green) goods.", isAlert: false);
                }
            }
            else if (_marketFeedbackIsAlert && _marketAlertTimer > 0f)
            {
                float mPulse = Mathf.PingPong(Time.unscaledTime * 5.0f, 1f);
                bool showBuyWagonBtn = _locomotive != null && _marketFeedback.Contains("CARGO FULL");
                float boxW = showBuyWagonBtn ? (w - 266f) : (w - 48f);

                DrawPanel(new Rect(x + 24f, y + 242f, boxW, 29f),
                    mPulse > 0.45f ? _btnRedHoverTex : _bannerWarnBgTex,
                    mPulse > 0.45f ? _pulseGoldTex : _borderGoldTex, 2f);
                GUI.Label(new Rect(x + 30f, y + 245f, boxW - 12f, 23f),
                    $"<color=#fff299><b>{_marketFeedback}</b></color>", _centerBoldStyle);

                if (showBuyWagonBtn && DrawButton(new Rect(x + w - 236f, y + 242f, 212f, 29f), "+ Buy Cargo Wagon (80)", _btnGreenTex, _btnGreenHoverTex, 13))
                {
                    _locomotive.BuyCargoWagonFromUI();
                    SetMarketNotice($"✓ Extra Cargo Wagon (+10t) attached! Capacity: {_locomotive.CargoCapacity} Tons.", isAlert: false);
                }
            }
            else
            {
                GUI.Label(new Rect(x + 26f, y + 247f, w - 52f, 22f), $"<color=#99ddff>{_marketFeedback}</color>", _smallTextStyle);
            }

            float sortY = y + 273f;
            GUI.Label(new Rect(x + 26f, sortY + 4f, 155f, 24f), "<b>Sort (MergeSort):</b>", _smallTextStyle);
            if (DrawButton(new Rect(x + 185f, sortY, 128f, 30f), "Price ↑ [1]", _btnBlueTex, _btnBlueHoverTex, 14))
            {
                _market.SortByPrice(city);
                _marketSortMode = "Price";
                _marketFeedback = "Sorted by Price using stable custom MergeSort O(n log n).";
            }
            if (DrawButton(new Rect(x + 321f, sortY, 136f, 30f), "Weight ↑ [2]", _btnBlueTex, _btnBlueHoverTex, 14))
            {
                _market.SortByWeight();
                _marketSortMode = "Weight";
                _marketFeedback = "Sorted by Weight using stable custom MergeSort O(n log n).";
            }
            if (DrawButton(new Rect(x + 465f, sortY, 168f, 30f), "Local Rarity ↓ [3]", _btnBlueTex, _btnBlueHoverTex, 14))
            {
                _market.SortByRarityDescending(city);
                _marketSortMode = "Rarity";
                _marketFeedback = "Sorted by local scarcity/rarity using stable custom MergeSort.";
            }
            GUI.Label(new Rect(x + 645f, sortY + 4f, 200f, 24f), $"<color=#ffdd66>Active: {_marketSortMode}</color>", _smallTextStyle);

            float rowY = y + 310f;
            GUI.Label(new Rect(x + 32f,  rowY, 100f, 22f), "<color=#ffdd55><b>GOOD</b></color>", _smallTextStyle);
            GUI.Label(new Rect(x + 136f, rowY, 90f,  22f), "<color=#ffdd55><b>PRICE</b></color>", _smallTextStyle);
            GUI.Label(new Rect(x + 228f, rowY, 55f,  22f), "<color=#ffdd55><b>TON</b></color>", _smallTextStyle);
            GUI.Label(new Rect(x + 286f, rowY, 100f, 22f), "<color=#ffdd55><b>RARITY</b></color>", _smallTextStyle);
            GUI.Label(new Rect(x + 390f, rowY, 240f, 22f), "<color=#ffdd55><b>STATUS / CARGO</b></color>", _smallTextStyle);
            GUI.Label(new Rect(x + 640f, rowY, 200f, 22f), "<color=#ffdd55><b>ACTION</b></color>", _smallTextStyle);

            rowY += 24f;
            for (int i = 0; i < _market.MarketCount; i++)
            {
                var item = _market.GetMarketItem(i);
                string enGood = GoodEn(item.Name);
                bool selected = i == _selectedMarketRow;

                if (selected)
                    GUI.DrawTexture(new Rect(x + 24f, rowY - 2f, w - 48f, 32f), _selectRowTex);
                else if (i % 2 == 0)
                    GUI.DrawTexture(new Rect(x + 24f, rowY - 2f, w - 48f, 32f), _rowAltTex);

                int priceHere = _market.GetPriceAt(item, city);
                int rarityHere = _market.GetRarityAt(item, city);
                bool isCheap = _market.IsCheapAt(item, city);
                int inBag = _market.CountInInventory(item.Name);
                bool needed = _market.IsNeededForOrder(item.Name);

                string rarityTag = rarityHere == 3 ? "<color=#ff99ff>Very Rare</color>"
                                 : rarityHere == 2 ? "<color=#ffdd88>Rare</color>"
                                 : "<color=#88ff99>Plentiful</color>";

                bool wantedHere = _market.IsOrderAccepted(city) && !_market.IsCityRevived(city) && IsGoodWantedByCity(item.Name, city);
                string badge;
                if (inBag > 0 && wantedHere)
                    badge = $"<color=#ffee55><b>★ ORDER ITEM ({inBag}) — SELL!</b></color>";
                else if (inBag > 0 && !isCheap)
                    badge = $"<color=#ffbb66><b>IN CARGO ({inBag}) -> SELL 2x!</b></color>";
                else if (inBag > 0)
                    badge = $"<color=#66ffcc><b>IN CARGO ({inBag} pcs)</b></color>";
                else if (isCheap && needed)
                    badge = "<color=#66ff88><b>CHEAP & NEEDED FOR ORDER!</b></color>";
                else if (isCheap)
                    badge = "<color=#99ff99>CHEAP (Local Supply)</color>";
                else
                    badge = "<color=#ff8877>2x SCARCE (Buy Elsewhere)</color>";

                bool canAfford = _market.Gold >= priceHere;
                bool fitsCargo = cargoCap > 0 && (_market.TotalInventoryWeight + item.Weight <= cargoCap);
                string priceLabel = (isCheap && !canAfford)
                    ? $"<color=#ff8877><b>{priceHere} Gold</b></color>"
                    : $"{priceHere} Gold";

                GUI.Label(new Rect(x + 32f,  rowY + 3f, 100f, 24f), $"<b>{enGood}</b>", _textStyle);
                GUI.Label(new Rect(x + 136f, rowY + 3f, 90f,  24f), priceLabel, _textStyle);
                GUI.Label(new Rect(x + 228f, rowY + 3f, 55f,  24f), $"{item.Weight}t", _textStyle);
                GUI.Label(new Rect(x + 286f, rowY + 3f, 100f, 24f), rarityTag, _smallTextStyle);
                GUI.Label(new Rect(x + 390f, rowY + 3f, 245f, 24f), badge, _smallTextStyle);

                if (!isCheap)
                {
                    DrawDisabledButton(new Rect(x + 640f, rowY, 92f, 28f), "Scarce", 12);
                }
                else if (!canAfford)
                {
                    if (DrawButton(new Rect(x + 640f, rowY, 92f, 28f), "<color=#ff9988>No Gold</color>", _btnDisabledTex, _btnDisabledTex, 12))
                    {
                        _selectedMarketRow = i;
                        BuyMarketItemAt(i);
                    }
                }
                else if (!fitsCargo)
                {
                    if (DrawButton(new Rect(x + 640f, rowY, 92f, 28f), "<color=#ffdd88>Full!</color>", _btnRedTex, _btnRedHoverTex, 12))
                    {
                        _selectedMarketRow = i;
                        BuyMarketItemAt(i);
                    }
                }
                else
                {
                    if (DrawButton(new Rect(x + 640f, rowY, 92f, 28f), "+ Buy", _btnGreenTex, _btnGreenHoverTex, 14))
                    {
                        _selectedMarketRow = i;
                        BuyMarketItemAt(i);
                    }
                }

                if (inBag > 0)
                {
                    if (DrawButton(new Rect(x + 740f, rowY, 96f, 28f), "- Sell",
                        !isCheap ? _btnAmberTex : _btnRedTex,
                        !isCheap ? _btnAmberHoverTex : _btnRedHoverTex, 14))
                    {
                        if (_market.SellOneGood(item.Name, city, out int earned, out bool bonus))
                        {
                            _soldAtCityVisit = (int)city;
                            if (bonus)
                                SetMarketNotice($"★ ORDER COMPLETED! {enGood} sold (+{earned} Gold, incl. +100 Bonus)!", isAlert: false);
                            else if (!_market.IsOrderAccepted(city) && !_market.IsCityRevived(city) && IsGoodWantedByCity(item.Name, city))
                                SetMarketNotice($"Sold before accepting {CityEn(city)}'s order! Use [Undo Sale [U]] -> Accept Order -> Sell!", isAlert: true);
                            else
                                SetMarketNotice($"✓ Sold 1 {enGood} (+{earned} Gold)!", isAlert: false);
                        }
                    }
                }
                else
                {
                    DrawDisabledButton(new Rect(x + 740f, rowY, 96f, 28f), "- Sell", 14);
                }

                rowY += 34f;
            }

            float actionY = y + 544f;
            if (DrawButton(new Rect(x + 24f,  actionY, 200f, 38f), "Auto-Load (Cheap) [G]", _btnAmberTex, _btnAmberHoverTex, 14))
                AutoLoadAtCurrentCity();

            if (DrawButton(new Rect(x + 234f, actionY, 194f, 38f), "Undo Buy [R]", _btnRedTex, _btnRedHoverTex, 14))
                RefundLastPurchase();

            int undoSales = _market.UndoableSaleCount;
            if (undoSales > 0)
            {
                if (DrawButton(new Rect(x + 438f, actionY, 206f, 38f), $"Undo Sale ({undoSales}) [U]", _btnBlueTex, _btnBlueHoverTex, 14))
                    UndoLastSaleAtCurrentCity();
            }
            else
            {
                DrawDisabledButton(new Rect(x + 438f, actionY, 206f, 38f), "Undo Sale [U]", 13);
            }

            if (DrawButton(new Rect(x + 654f, actionY, 202f, 38f), "Sell All Cargo [V]", _btnGreenTex, _btnGreenHoverTex, 14))
                SellAllAtCurrentCity();
        }

        private void DrawMapScreen(float x, float y, float w)
        {
            int currentCity = _locomotive != null ? SteppeTrackNetwork.GetNearestCity(_locomotive.transform.position, 18f) : _mapStartCity;
            if (currentCity >= 0 && currentCity != _mapStartCity)
            {
                _mapStartCity = currentCity;
                RecalculateRoutes(applyToTrain: false);
            }

            Rect mapRect = new Rect(x + 24f, y + 58f, w - 48f, 456f);
            DrawPanel(mapRect, _mapCanvasTex, _borderGoldTex, 2f);

            DrawPanel(new Rect(mapRect.x + 10f, mapRect.y + 8f, mapRect.width - 20f, 30f), _bannerInfoBgTex, _borderGoldTex, 1f);
            GUI.Label(new Rect(mapRect.x + 16f, mapRect.y + 10f, mapRect.width - 32f, 26f),
                $"<color=#ffeb77><b>{_mapSwitchFeedback}</b></color>",
                _centerBoldStyle);

            Vector2[] nodePos =
            {
                new Vector2(mapRect.x + 125f, mapRect.y + 342f),
                new Vector2(mapRect.x + 175f, mapRect.y + 114f),
                new Vector2(mapRect.x + 415f, mapRect.y + 356f),
                new Vector2(mapRect.x + 722f, mapRect.y + 266f),
                new Vector2(mapRect.x + 558f, mapRect.y + 102f)
            };

            Texture2D[] cityIcons = { _iconWindmill, _iconMine, _iconSalt, _iconDome, _iconCoal };
            string[] citySpecs = { "Food / Mill", "Iron / Mine", "Salt / Pools", "Silk / Keep", "Coal / Silos" };
            string[] edgeHazards = { "CANYON 1", "STORM", "BANDITS", "STORM", "CANYON 2", "BANDITS" };

            for (int e = 0; e < SteppeTrackNetwork.TrackEdges.Length; e++)
            {
                int a = SteppeTrackNetwork.TrackEdges[e].A;
                int b = SteppeTrackNetwork.TrackEdges[e].B;
                bool isStormEdge = _isSaltStormOnDirectLine && ((a == 0 && b == 1) || (a == 1 && b == 0));
                bool isOnRoute = IsEdgeOnPath(_dijkstraRoute, a, b);
                bool isClosedDirectBranch = !isOnRoute && !isStormEdge && (a == _mapStartCity || b == _mapStartCity);

                Texture2D lineTex = isStormEdge ? _btnRedTex
                                  : (isOnRoute ? _btnGreenHoverTex
                                  : (isClosedDirectBranch ? _closedTrackTex : _borderSubtleTex));
                float thickness = isOnRoute ? 10f : (isStormEdge ? 8f : 4f);
                DrawMapLine(nodePos[a], nodePos[b], thickness, lineTex);

                Vector2 mid = (nodePos[a] + nodePos[b]) * 0.5f;
                if (isStormEdge)
                {
                    DrawPanel(new Rect(mid.x - 56f, mid.y - 13f, 112f, 26f), _btnRedTex, _borderGoldTex, 1f);
                    GUI.Label(new Rect(mid.x - 56f, mid.y - 13f, 112f, 26f), "STORM (3x)", _centerBoldStyle);
                }
                else if (isOnRoute)
                {
                    DrawPanel(new Rect(mid.x - 62f, mid.y - 13f, 124f, 26f), _btnGreenTex, _borderGoldTex, 1f);
                    GUI.Label(new Rect(mid.x - 62f, mid.y - 13f, 124f, 26f), $"▶ {EdgeDistLabels[e]} · {edgeHazards[e]}", _centerBoldStyle);
                }
                else if (isClosedDirectBranch)
                {
                    DrawPanel(new Rect(mid.x - 38f, mid.y - 11f, 76f, 22f), _closedTrackTex, _borderSubtleTex, 1f);
                    GUI.Label(new Rect(mid.x - 38f, mid.y - 11f, 76f, 22f), "<color=#999999><size=11>✕ CLOSED</size></color>", _centerBoldStyle);
                }
                else
                {
                    DrawPanel(new Rect(mid.x - 48f, mid.y - 11f, 96f, 22f), _panelBgTex, _borderSubtleTex, 1f);
                    GUI.Label(new Rect(mid.x - 48f, mid.y - 11f, 96f, 22f), $"<size=11>{EdgeDistLabels[e]} · {edgeHazards[e]}</size>", _centerBoldStyle);
                }
            }

            for (int c = 0; c < _steppeMap.Count; c++)
            {
                bool isHere = c == _mapStartCity;
                bool isGoal = c == _mapGoalCity;
                bool revived = _market != null && _market.IsCityRevived((CityId)c);

                Texture2D circleTex = isHere ? _circleAmberTex : (isGoal ? _circleGreenTex : (revived ? _circleDoneTex : _circleBlueTex));

                float diam = 78f;
                Rect circleRect = new Rect(nodePos[c].x - diam * 0.5f, nodePos[c].y - diam * 0.5f, diam, diam);
                GUI.DrawTexture(circleRect, circleTex);

                Rect iconRect = new Rect(nodePos[c].x - 22f, nodePos[c].y - 22f, 44f, 44f);
                GUI.DrawTexture(iconRect, cityIcons[c]);

                Rect tagRect = new Rect(nodePos[c].x - 76f, circleRect.y + diam + 2f, 152f, 40f);
                DrawPanel(tagRect, _panelBgTex, isHere ? _borderGoldTex : (isGoal ? _btnGreenHoverTex : _borderSubtleTex), 1.5f);

                string titleColor = isHere ? "#ffdd55" : (isGoal ? "#77ff99" : "#ffffff");
                string questTag = revived ? "<color=#66ff88>✓ Done</color>" : $"<color=#aaccff>{citySpecs[c]}</color>";
                GUI.Label(new Rect(tagRect.x, tagRect.y + 1f, tagRect.width, 20f),
                    $"<color={titleColor}><b>{SteppeTrackNetwork.CityNames[c].ToUpper()}</b></color>", _centerBoldStyle);
                GUI.Label(new Rect(tagRect.x, tagRect.y + 19f, tagRect.width, 19f),
                    $"<size=12>{questTag}</size>", _centerBoldStyle);

                Rect hitArea = new Rect(tagRect.x, circleRect.y, tagRect.width, diam + tagRect.height + 4f);
                if (GUI.Button(hitArea, GUIContent.none, GUIStyle.none))
                {
                    if (c != _mapStartCity)
                    {
                        _mapGoalCity = c;
                        RecalculateRoutes(applyToTrain: true);
                        _mapSwitchFeedback = $"TRACK SWITCHED (Dijkstra)! Route locked to {SteppeTrackNetwork.CityNames[c].ToUpper()} (other branches closed)!";
                    }
                    else
                    {
                        _mapSwitchFeedback = $"Already at {SteppeTrackNetwork.CityNames[c]}! Click another city to plan a route.";
                    }
                }
            }

            Vector2 trainMapPos = ComputeTrainPositionOnMap(nodePos);
            Rect trainBadge = new Rect(trainMapPos.x - 24f, trainMapPos.y - 54f, 48f, 34f);
            DrawPanel(new Rect(trainBadge.x - 26f, trainBadge.y - 20f, 100f, 20f), _btnAmberTex, _borderGoldTex, 1f);
            GUI.Label(new Rect(trainBadge.x - 26f, trainBadge.y - 20f, 100f, 20f), "<size=12><b>TRAIN HERE</b></size>", _centerBoldStyle);
            GUI.DrawTexture(trainBadge, _iconTrain);

            if (DrawButton(new Rect(mapRect.x + mapRect.width - 216f, mapRect.y + mapRect.height - 46f, 204f, 36f),
                "✓  Confirm Route [M]", _btnGreenTex, _btnGreenHoverTex, 15))
            {
                _screenStack.CloseAll();
                _isScreenStackOpen = false;
            }

            float barY = y + 528f;
            DrawPanel(new Rect(x + 24f, barY, w - 48f, 38f), _cardBgTex, _btnGreenHoverTex, 1.5f);
            GUI.Label(new Rect(x + 38f, barY + 7f, w - 76f, 24f),
                $"<color=#88ff99><b>Dijkstra Route:</b></color> {FormatRoutePath(_dijkstraRoute)} <color=#ffdd66>({_dijkstraRoute.TotalCost:F0}m)</color>   |   <color=#aaddff>BFS Hops: {(_bfsRoute != null && _bfsRoute.Found ? _bfsRoute.Path.Length - 1 : 0)} · Storm lines need 27 m/s ([X] split)!</color>",
                _smallTextStyle);
        }

        private Vector2 ComputeTrainPositionOnMap(Vector2[] nodePos)
        {
            if (_locomotive == null) return nodePos[_mapStartCity];
            int near = SteppeTrackNetwork.GetNearestCity(_locomotive.transform.position, 14f);
            if (near >= 0) return nodePos[near];

            // Yoldaysa aktif Dijkstra rotasındaki ilerleme yüzdesine göre haritada tam konumunu çiz!
            int[] path = SteppeTrackNetwork.ActiveCityPath;
            if (path == null || path.Length < 2) return nodePos[_mapStartCity];

            float frac = Mathf.Clamp01(_locomotive.CurrentDistance / Mathf.Max(1f, SteppeTrackNetwork.TotalRouteLength));
            float scaled = frac * (path.Length - 1);
            int seg = Mathf.Min(path.Length - 2, Mathf.FloorToInt(scaled));
            float localT = scaled - seg;
            return Vector2.Lerp(nodePos[path[seg]], nodePos[path[seg + 1]], localT);
        }

        // =====================================================================
        // KUSURSUZ PANEL & BUTON ÇİZİCİLERİ (Unity 6'da %100 Opak ve Okunaklı!)
        // =====================================================================
        private void DrawPanel(Rect r, Texture2D bg, Texture2D border, float thickness)
        {
            GUI.DrawTexture(r, border);
            GUI.DrawTexture(new Rect(r.x + thickness, r.y + thickness, r.width - thickness * 2f, r.height - thickness * 2f), bg);
        }

        private bool DrawButton(Rect r, string text, Texture2D bg, Texture2D hoverBg, int fontSize = 16)
        {
            bool hovered = r.Contains(Event.current.mousePosition);
            GUI.DrawTexture(r, hovered ? _borderGoldTex : _borderSubtleTex);
            GUI.DrawTexture(new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f), hovered ? hoverBg : bg);

            int prevSize = _btnLabelStyle.fontSize;
            _btnLabelStyle.fontSize = fontSize;
            GUI.Label(r, text, _btnLabelStyle);
            _btnLabelStyle.fontSize = prevSize;

            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        private void DrawDisabledButton(Rect r, string text, int fontSize = 14)
        {
            GUI.DrawTexture(r, _btnDisabledTex);
            int prevSize = _btnLabelStyle.fontSize;
            _btnLabelStyle.fontSize = fontSize;
            GUI.Label(r, $"<color=#778899>{text}</color>", _btnLabelStyle);
            _btnLabelStyle.fontSize = prevSize;
        }

        private static bool IsEdgeOnPath(RouteResult route, int a, int b)
        {
            if (route == null || !route.Found || route.Path == null) return false;
            for (int i = 0; i < route.Path.Length - 1; i++)
            {
                int u = route.Path[i];
                int v = route.Path[i + 1];
                if ((u == a && v == b) || (u == b && v == a)) return true;
            }
            return false;
        }

        private static void DrawMapLine(Vector2 p1, Vector2 p2, float thickness, Texture2D tex)
        {
            Vector2 diff = p2 - p1;
            float len = diff.magnitude;
            if (len < 1f) return;

            float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
            Matrix4x4 prevMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, p1);
            GUI.DrawTexture(new Rect(p1.x, p1.y - thickness * 0.5f, len, thickness), tex);
            GUI.matrix = prevMatrix;
        }

        private string FormatRoutePath(RouteResult route)
        {
            if (route == null || !route.Found || route.Path.Length == 0) return "No route";
            string s = SteppeTrackNetwork.CityNames[route.Path[0]];
            for (int i = 1; i < route.Path.Length; i++)
                s += " -> " + SteppeTrackNetwork.CityNames[route.Path[i]];
            return s;
        }

        private Texture2D GetTextureForTile(TileKind kind)
        {
            return kind switch
            {
                TileKind.Start => _startTex,
                TileKind.Goal  => _goalTex,
                TileKind.Rock  => _rockTex,
                TileKind.Track => _trackTex,
                _              => _emptyTex
            };
        }

        // =====================================================================
        // PROSEDÜREL PİKSEL SANATI SEMBOL ÜRETİCİLERİ (5 Şehir + Lokomotif!)
        // =====================================================================
        private static Texture2D CreateBlankIcon(int s)
        {
            Texture2D t = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    t.SetPixel(x, y, clear);
            return t;
        }

        private static void FillRect(Texture2D t, int x0, int y0, int w, int h, Color c)
        {
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    if (x >= 0 && x < t.width && y >= 0 && y < t.height)
                        t.SetPixel(x, y, c);
        }

        private static void DrawThickLine(Texture2D t, int x0, int y0, int x1, int y1, int rad, Color c)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            if (steps == 0) return;
            for (int i = 0; i <= steps; i++)
            {
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, (float)i / steps));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, (float)i / steps));
                FillRect(t, px - rad, py - rad, rad * 2 + 1, rad * 2 + 1, c);
            }
        }

        // 0: Değirmenköy -> Yel Değirmeni Sembolü!
        private static Texture2D CreateWindmillIcon(int s)
        {
            Texture2D t = CreateBlankIcon(s);
            Color tower = new Color(0.95f, 0.88f, 0.68f);
            Color roof  = new Color(0.86f, 0.30f, 0.22f);
            Color sail  = new Color(1.00f, 0.96f, 0.82f);
            Color wood  = new Color(0.38f, 0.22f, 0.10f);

            FillRect(t, 17, 6, 14, 24, tower);
            FillRect(t, 19, 30, 10, 6, roof);
            FillRect(t, 21, 6, 6, 9, wood); // Kapı
            DrawThickLine(t, 8, 12, 40, 44, 2, wood);
            DrawThickLine(t, 40, 12, 8, 44, 2, wood);
            DrawThickLine(t, 10, 14, 38, 42, 1, sail);
            DrawThickLine(t, 38, 14, 10, 42, 1, sail);
            FillRect(t, 21, 25, 6, 6, roof);
            t.Apply();
            return t;
        }

        // 1: Demirkaya -> Kazma & Maden Sembolü!
        private static Texture2D CreateMineIcon(int s)
        {
            Texture2D t = CreateBlankIcon(s);
            Color steel  = new Color(0.84f, 0.90f, 0.98f);
            Color handle = new Color(0.86f, 0.56f, 0.22f);
            Color ore    = new Color(0.98f, 0.62f, 0.26f);

            // Kazma sapı
            DrawThickLine(t, 10, 8, 36, 34, 2, handle);
            // Kavisli çelik kazma başı
            DrawThickLine(t, 22, 40, 37, 35, 3, steel);
            DrawThickLine(t, 37, 35, 41, 18, 3, steel);
            // Altta parlayan maden külçesi
            FillRect(t, 8, 28, 10, 8, ore);
            FillRect(t, 10, 34, 6, 4, steel);
            t.Apply();
            return t;
        }

        // 2: Tuzovası -> Parlak Beyaz Tuz Piramidi & Havuz Sembolü!
        private static Texture2D CreateSaltIcon(int s)
        {
            Texture2D t = CreateBlankIcon(s);
            Color saltLight = new Color(0.96f, 0.99f, 1.00f);
            Color saltShade = new Color(0.72f, 0.90f, 0.98f);
            Color pool      = new Color(0.32f, 0.84f, 0.94f);

            FillRect(t, 6, 6, 36, 6, pool); // Tuz havuzu
            for (int row = 0; row < 26; row++)
            {
                int half = Mathf.Max(1, 16 - (row * 16 / 26));
                FillRect(t, 24 - half, 12 + row, half, 1, saltLight);
                FillRect(t, 24, 12 + row, half, 1, saltShade);
            }
            t.Apply();
            return t;
        }

        // 3: İpekhan -> Altın Kubbeli Kervansaray Sembolü!
        private static Texture2D CreateDomeIcon(int s)
        {
            Texture2D t = CreateBlankIcon(s);
            Color gold = new Color(1.00f, 0.84f, 0.24f);
            Color wall = new Color(0.94f, 0.88f, 0.74f);
            Color arch = new Color(0.30f, 0.18f, 0.10f);

            FillRect(t, 8, 8, 32, 16, wall);  // Ana duvar
            FillRect(t, 19, 8, 10, 11, arch); // Kemerli kapı
            // Altın kubbe yarım dairesi
            for (int dy = 0; dy <= 14; dy++)
            {
                int half = Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0f, 14f * 14f - dy * dy)));
                FillRect(t, 24 - half, 24 + dy, half * 2, 1, gold);
            }
            FillRect(t, 23, 38, 2, 7, gold); // Alem
            t.Apply();
            return t;
        }

        // 4: Kömürtepe -> Kömür Siloları & Baca Sembolü!
        private static Texture2D CreateCoalIcon(int s)
        {
            Texture2D t = CreateBlankIcon(s);
            Color dark  = new Color(0.18f, 0.20f, 0.24f);
            Color rim   = new Color(0.75f, 0.80f, 0.86f);
            Color ember = new Color(1.00f, 0.42f, 0.16f);

            FillRect(t, 7,  8, 11, 22, dark);
            FillRect(t, 20, 8, 11, 26, dark);
            FillRect(t, 33, 8, 8,  32, dark); // Yüksek baca
            FillRect(t, 7,  29, 11, 3, rim);
            FillRect(t, 20, 33, 11, 3, rim);
            FillRect(t, 33, 39, 8,  3, ember); // Kızıl kor / duman ucu
            FillRect(t, 10, 12, 5, 5, ember);
            t.Apply();
            return t;
        }

        // CANLI TREN SEMBOLÜ (Haritada konumumuzu gösteren parlak buharlı lokomotif!)
        private static Texture2D CreateTrainIcon(int s)
        {
            Texture2D t = CreateBlankIcon(s);
            Color body   = new Color(0.95f, 0.24f, 0.18f);
            Color gold   = new Color(1.00f, 0.86f, 0.25f);
            Color dark   = new Color(0.12f, 0.14f, 0.18f);
            Color smoke  = new Color(0.94f, 0.96f, 1.00f);

            // Beyaz duman bulutları
            FillRect(t, 26, 36, 8, 6, smoke);
            FillRect(t, 18, 40, 10, 6, smoke);
            // Baca + Kazan + Kabin
            FillRect(t, 32, 24, 6, 12, dark);
            FillRect(t, 18, 16, 22, 12, dark);
            FillRect(t, 8,  16, 14, 18, body);
            FillRect(t, 11, 24, 8,  6, gold); // Kabin penceresi
            FillRect(t, 6,  13, 36, 4, gold); // Alt şasi
            // 3 Tekerlek
            FillRect(t, 10, 6, 7, 7, dark); FillRect(t, 12, 8, 3, 3, gold);
            FillRect(t, 21, 6, 7, 7, dark); FillRect(t, 23, 8, 3, 3, gold);
            FillRect(t, 32, 6, 7, 7, dark); FillRect(t, 34, 8, 3, 3, gold);
            t.Apply();
            return t;
        }

        // PARLAK ALTIN SİKKE SEMBOLÜ (Sol Alt Kasa & Pazar Üst Bandı!)
        private static Texture2D CreateCoinIcon(int s)
        {
            Texture2D t = CreateBlankIcon(s);
            Color rim   = new Color(0.84f, 0.56f, 0.08f);
            Color gold  = new Color(1.00f, 0.84f, 0.22f);
            Color shine = new Color(1.00f, 0.96f, 0.68f);
            float c = s * 0.5f;
            float rOuter = c - 1.5f;
            float rInner = c - 4.5f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c + 0.5f;
                    float dy = y - c + 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= rInner) t.SetPixel(x, y, gold);
                    else if (d <= rOuter) t.SetPixel(x, y, rim);
                }
            }
            // Ortada parlak dikey sikke motifi ve üst parıltı
            FillRect(t, s / 2 - 2, s / 2 - 6, 4, 12, shine);
            FillRect(t, s / 2 - 6, s / 2 + 4, 4, 3, shine);
            t.Apply();
            return t;
        }

        private static Texture2D MakeCircleTex(int size, Color fill, Color border)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float r = size * 0.5f;
            float rInner = r - 4f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - r + 0.5f;
                    float dy = y - r + 0.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist <= rInner) tex.SetPixel(x, y, fill);
                    else if (dist <= r - 0.5f) tex.SetPixel(x, y, border);
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeTex(Color color)
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }

        private static void DestroyIfValid(Texture2D tex)
        {
            if (tex != null) Destroy(tex);
        }
    }
}
