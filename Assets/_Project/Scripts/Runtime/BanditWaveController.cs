using UnityEngine;
using UnityEngine.InputSystem;
using IronCaravan.Collections;
using IronCaravan.Simulation;

namespace IronCaravan.Runtime
{
    /* =========================================================================
       6. AŞAMA (SPRINT 6) - HAREKETLİ HAYDUT ARAÇLARI VE FARELİ ZIRHLI TOP
       -------------------------------------------------------------------------
       SLAYT REFERANSLARI:
         - Slayt 12: Physics.RaycastAll YASAK -> RaycastNonAlloc + hazır dizi (Bandit aiming!)
         - Slayt 12 & 15: ObjectPool (kendi ArrayStack'imizle Zero-GC haydut aracı havuzu)
         - Slayt 18: EventScheduler (MinHeap ile zamanlanmış haydut dalgası)
         - Slayt 21: Sprint 6 Delivers: bandits, Time Compass, demo
       OYNANIŞ:
         - [Q] tuşuyla (veya zamanlı olayla) ray kenarında trenle yarışan 4 kırmızı
           Haydut Saldırı Aracı belirir ve trene ateş açar!
         - Zırhlı Vagonun ([3]) varsa: Fareyle doğrudan haydut araçlarının üstüne
           TIKLA -> Zırhlı Vagonun topu döner, parlak top ışını atar ve aracı patlatır (+25 Altın)!
         - Süre bitmeden (10 sn) hepsini vuramazsan veya Zırhlı Vagonun yoksa:
           Haydutlar kancayı keser (SplitAfter)!
       ========================================================================= */
    public sealed class BanditWaveController : MonoBehaviour
    {
        // [HOCA DEĞİŞTİR DERSE]: Haydut sayısı, ödülü ve kanca kesme süresi (tam sayı)
        [SerializeField] private int banditsPerWave = 4;
        [SerializeField] private int bountyPerBandit = 25;
        [SerializeField] private float cutCouplingTime = 10f;
        [SerializeField] private LocomotiveController locomotive;
        [SerializeField] private GameObject banditPrefab;

        // Slayt 12 KURALI: RaycastNonAlloc için önceden ayrılmış sabit dizi (Zero-GC!)
        private readonly RaycastHit[] _aimHits = new RaycastHit[8];

        private ObjectPool<GameObject> _banditPool;
        private readonly GameObject[] _activeBandits = new GameObject[10];
        private readonly float[] _banditZOffsets = new float[10];
        private readonly float[] _banditXOffsets = new float[10];
        private int _activeCount = 0;

        private EventScheduler _scheduler;
        private Camera _mainCamera;

        // Görsel Efektler (Bir kez oluşturulur - Zero-GC!)
        private LineRenderer _cannonBeam;
        private LineRenderer _banditLaser;
        private GameObject _explosionFlash;
        private float _cannonBeamTimer = 0f;
        private float _banditLaserTimer = 0f;
        private float _nextBanditShotTime = 0f;

        public static bool IsWaveActive { get; private set; }

        private float _remainingTime = 0f;
        private bool _waveActive = false;
        private int _lastAmbushedRouteId = -1;
        private int _wavesSpawnedCount = 0;
        private float _stormClearCooldown = 0f;

        // Saldırı uyarı şeridi & Can Barı & Kritik Zaman Pusulası uyarısı (Zero-GC)
        private Texture2D _alertBg;
        private Texture2D _alertBorder;
        private Texture2D _hpBgTex;
        private Texture2D _hpGreenTex;
        private Texture2D _hpRedTex;
        private Texture2D _rewindHintBgTex;
        private Texture2D _rewindHintBorderTex;
        private bool _stylesReady = false;
        private GUIStyle _alertTextStyle;
        private float _rewindEscapeTimer = 0f;

        private void Awake()
        {
            IsWaveActive = false;
            if (locomotive == null)
                locomotive = FindFirstObjectByType<LocomotiveController>();
            _mainCamera = Camera.main;

            _banditPool = new ObjectPool<GameObject>(
                createFunc: CreateBanditVehicleFallback,
                onGet: obj => obj.SetActive(true),
                onRelease: obj => obj.SetActive(false),
                initialCapacity: 8
            );

            // Slayt 18: Haydut dalgaları her güzergahın ortasında MinHeap EventScheduler ile tetiklenir!
            _scheduler = new EventScheduler();
            _lastAmbushedRouteId = -1;
            _wavesSpawnedCount = 0;
            _stormClearCooldown = 0f;

            SetupVisualEffects();

            _alertBg = new Texture2D(1, 1);
            _alertBg.SetPixel(0, 0, new Color(0.62f, 0.10f, 0.10f, 0.96f));
            _alertBg.Apply();

            _alertBorder = new Texture2D(1, 1);
            _alertBorder.SetPixel(0, 0, new Color(1.00f, 0.78f, 0.24f, 1f));
            _alertBorder.Apply();

            _hpBgTex = new Texture2D(1, 1);
            _hpBgTex.SetPixel(0, 0, new Color(0.14f, 0.08f, 0.08f, 0.96f));
            _hpBgTex.Apply();

            _hpGreenTex = new Texture2D(1, 1);
            _hpGreenTex.SetPixel(0, 0, new Color(0.18f, 0.78f, 0.34f, 1f));
            _hpGreenTex.Apply();

            _hpRedTex = new Texture2D(1, 1);
            _hpRedTex.SetPixel(0, 0, new Color(0.92f, 0.22f, 0.18f, 1f));
            _hpRedTex.Apply();

            _rewindHintBgTex = new Texture2D(1, 1);
            _rewindHintBgTex.SetPixel(0, 0, new Color(0.06f, 0.34f, 0.44f, 0.98f));
            _rewindHintBgTex.Apply();

            _rewindHintBorderTex = new Texture2D(1, 1);
            _rewindHintBorderTex.SetPixel(0, 0, new Color(0.35f, 0.96f, 1.00f, 1f));
            _rewindHintBorderTex.Apply();
        }

        private void OnDestroy()
        {
            IsWaveActive = false;
            if (_alertBg != null) Destroy(_alertBg);
            if (_alertBorder != null) Destroy(_alertBorder);
            if (_hpBgTex != null) Destroy(_hpBgTex);
            if (_hpGreenTex != null) Destroy(_hpGreenTex);
            if (_hpRedTex != null) Destroy(_hpRedTex);
            if (_rewindHintBgTex != null) Destroy(_rewindHintBgTex);
            if (_rewindHintBorderTex != null) Destroy(_rewindHintBorderTex);
        }

        private void SetupVisualEffects()
        {
            Shader beamShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");

            // 1. Zırhlı Vagon Top Işını (Parlak sarı-turuncu kalın ışın)
            GameObject cannonObj = new GameObject("CannonBeamFX");
            cannonObj.transform.parent = transform;
            _cannonBeam = cannonObj.AddComponent<LineRenderer>();
            _cannonBeam.positionCount = 2;
            _cannonBeam.startWidth = 0.28f;
            _cannonBeam.endWidth = 0.14f;
            _cannonBeam.material = new Material(beamShader) { color = new Color(1f, 0.78f, 0.15f) };
            _cannonBeam.enabled = false;

            // 2. Haydut Silah Ateşi Işını (Kırmızı ince ışın)
            GameObject banditObj = new GameObject("BanditShotFX");
            banditObj.transform.parent = transform;
            _banditLaser = banditObj.AddComponent<LineRenderer>();
            _banditLaser.positionCount = 2;
            _banditLaser.startWidth = 0.12f;
            _banditLaser.endWidth = 0.08f;
            _banditLaser.material = new Material(beamShader) { color = new Color(1f, 0.2f, 0.15f) };
            _banditLaser.enabled = false;

            // 3. Patlama Parlaması (Tekrar kullanılır - Zero-GC)
            _explosionFlash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _explosionFlash.name = "CannonExplosionFX";
            _explosionFlash.transform.parent = transform;
            _explosionFlash.transform.localScale = new Vector3(2.2f, 2.2f, 2.2f);
            Destroy(_explosionFlash.GetComponent<Collider>());
            var expRend = _explosionFlash.GetComponent<MeshRenderer>();
            if (expRend != null) expRend.material = new Material(beamShader) { color = new Color(1f, 0.55f, 0.1f) };
            _explosionFlash.SetActive(false);
        }

        private void Update()
        {
            if (TrackEditorController.IsMenuOpen || locomotive == null) return;
            if (locomotive.IsGameOver)
            {
                if (_waveActive) ClearAllBanditsToPool();
                return;
            }

            float now = Time.time;

            // Efekt sürelerini kapat
            if (_cannonBeamTimer > 0f)
            {
                _cannonBeamTimer -= Time.deltaTime;
                if (_cannonBeamTimer <= 0f)
                {
                    _cannonBeam.enabled = false;
                    _explosionFlash.SetActive(false);
                }
            }
            if (_banditLaserTimer > 0f)
            {
                _banditLaserTimer -= Time.deltaTime;
                if (_banditLaserTimer <= 0f) _banditLaser.enabled = false;
            }

            // Fırtına aktifken veya vagon kopukken (fırtına sonrası geri bağlarken) 4 sn haydut çıkmasın!
            if (locomotive.IsSaltStormActive || locomotive.IsCaravanSplit)
            {
                _stormClearCooldown = 4.0f;
            }
            else if (_stormClearCooldown > 0f)
            {
                _stormClearCooldown -= Time.deltaTime;
            }

            // 1. Slayt 18: Her güzergahın ortasında MinHeap EventScheduler ile pusu kur!
            // Fırtınalı hatlarda (Tuzovası <-> İpekhan vb.) ÖNCE fırtına + sığınak + vagon bağlama biter,
            // haydutlar ANCAK ikinci yarıda (%58..%82) güvenli mesafede gelir!
            if (!_waveActive && _lastAmbushedRouteId != locomotive.RouteChangeCounter && _stormClearCooldown <= 0f)
            {
                float totalLen = Mathf.Max(1f, SteppeTrackNetwork.TotalRouteLength);
                float progress = locomotive.CurrentDistance / totalLen;
                bool onOpenTrack = SteppeTrackNetwork.GetNearestCity(locomotive.transform.position, 22f) < 0;
                bool beforeOrOnCanyon = SteppeTrackNetwork.ActiveRouteUsesCanyonBridge &&
                                        (!TrackEditorController.IsBridgeBuilt(SteppeTrackNetwork.ActiveRouteCanyonIndex) ||
                                         locomotive.CurrentDistance < SteppeTrackNetwork.CanyonStopDistanceOnRoute + 145f);

                bool inAmbushZone;
                if (SteppeTrackNetwork.ActiveRouteUsesCanyonBridge)
                    inAmbushZone = !beforeOrOnCanyon && progress <= 0.82f;
                else if (SteppeTrackNetwork.ActiveRouteHasSaltStormZone)
                    inAmbushZone = progress >= 0.58f && progress <= 0.82f;
                else
                    inAmbushZone = progress >= 0.25f && progress <= 0.55f;

                if (onOpenTrack && inAmbushZone && !locomotive.IsSaltStormActive && !locomotive.IsCaravanSplit && !locomotive.IsBlockedByCanyon)
                {
                    _lastAmbushedRouteId = locomotive.RouteChangeCounter;
                    _scheduler.ScheduleEvent(WorldEventKind.BanditWave, "Bozkır Haydutları Pusu Kurdu!", now);
                }
            }

            if (!_waveActive && _scheduler.TryPopDueEvent(now, out ScheduledWorldEvent due))
            {
                if (due.Kind == WorldEventKind.BanditWave)
                {
                    bool onOpenTrack = SteppeTrackNetwork.GetNearestCity(locomotive.transform.position, 22f) < 0;
                    if (onOpenTrack && !locomotive.IsSaltStormActive && !locomotive.IsCaravanSplit && !locomotive.IsBlockedByCanyon && _stormClearCooldown <= 0f)
                    {
                        SpawnBanditAmbush();
                    }
                }
            }

            // 2. [Q] Tuşu: Manuel haydut saldırısı başlat
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.qKey.wasPressedThisFrame && !_waveActive)
            {
                SpawnBanditAmbush();
            }

            if (!_waveActive) return;

            // ZAMAN PUSULASI ([Shift]) ile zamanı geri sarıyorsan haydutlar ateş edemez;
            // 1.4 sn geri sarınca pusudan tamamen kurtulup canın da geri yüklenir!
            if (locomotive.IsRewinding)
            {
                _rewindEscapeTimer += Time.deltaTime;
                if (_rewindEscapeTimer >= 1.4f)
                {
                    _rewindEscapeTimer = 0f;
                    ClearAllBanditsToPool();
                    TrackEditorController.PushBigBanner(
                        "✓ ZAMAN PUSULASI! Zamanı geri sarıp pusudan ve hasardan kurtuldun! ([3] Zırhlı Vagon alabilirsin)",
                        isSuccess: true, duration: 4.8f);
                }
                return;
            }
            _rewindEscapeTimer = 0f;

            // GÜVENLİ BÖLGE (SAFE ZONE): Herhangi bir şehrin istasyonuna ulaştığın an şehir muhafızları haydutları kaçırır!
            if (SteppeTrackNetwork.GetNearestCity(locomotive.transform.position, 17f) >= 0)
            {
                ClearAllBanditsToPool();
                TrackEditorController.PushBigBanner("✓ ŞEHRE SIĞINDIN! Şehir muhafızları haydutları püskürttü!", isSuccess: true, duration: 4.0f);
                return;
            }

            // 3. Haydut araçlarını trenle paralel yarışacak şekilde hareket ettir!
            UpdateChasingBanditVehicles(now);

            // 4. Fareyle Haydut Aracına Tıklayıp Zırhlı Topla Ateş Etme (Slayt 12: RaycastNonAlloc!)
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && locomotive.HasArmoredWagon)
            {
                TryShootClickedBandit(mouse.position.ReadValue());
            }

            // 5. Geri sayım: Süre dolarsa (veya Zırhlı Vagon yoksa) kancayı keserler!
            _remainingTime -= Time.deltaTime;
            if (_remainingTime <= 0f)
            {
                locomotive.TriggerBanditCutCoupling();
                ClearAllBanditsToPool();
            }
        }

        public void SpawnBanditAmbush()
        {
            ClearAllBanditsToPool();

            // Görevler ilerledikçe haydut at arabası sayısı artar: 3 -> 4 -> 5 -> 6 -> 7!
            int revivedCities = TrackEditorController.SharedMarket != null ? TrackEditorController.SharedMarket.RevivedCityCount : 0;
            int scaledCount = Mathf.Clamp(3 + revivedCities, 3, 7);
            int count = Mathf.Clamp(scaledCount, 1, _activeBandits.Length);

            Vector3 trainPos = locomotive.transform.position;
            Vector3 right = locomotive.transform.right;
            Vector3 forward = locomotive.transform.forward;

            for (int i = 0; i < count; i++)
            {
                GameObject vehicle = _banditPool.Get();
                // Haydut at arabaları trenin HEM SAĞ HEM SOL kanadından kuşatır!
                float sideSign = (i % 2 == 0) ? 1f : -1f;
                int lane = (i / 2) % 2;
                _banditXOffsets[i] = sideSign * (5.2f + lane * 2.8f);
                _banditZOffsets[i] = -7f + ((i / 2) * 5.2f);
                Vector3 spawnPos = trainPos + right * (_banditXOffsets[i] + sideSign * 6f) + forward * (_banditZOffsets[i] - 4f);
                spawnPos.y = 0.5f;
                vehicle.transform.SetPositionAndRotation(spawnPos, locomotive.transform.rotation);
                _activeBandits[_activeCount++] = vehicle;
            }

            _waveActive = true;
            _wavesSpawnedCount++;
            // İlk saldırı alışma/uyarı dalgası (6 sn), sonraki saldırılar daha zor ve uzun (10-14 sn)!
            bool isFirstWarningWave = _wavesSpawnedCount == 1 && !locomotive.HasArmoredWagon;
            _remainingTime = locomotive.HasArmoredWagon ? 14f : (isFirstWarningWave ? 6.0f : 10.5f);
            _nextBanditShotTime = Time.time + 0.65f;

            // İlk Haydut Saldırısında oyunu durdurup tam ortada 2 net seçeneği açıkça anlat!
            TrackEditorController.ShowFirstTimeHazardPopup(
                "bandit",
                "HAYDUT AT ARABALARI PUSU KURDU!",
                "<color=#ffdd66><b>Bozkır haydutları iki yandan kervanına ateş açtı! Durumuna göre seç:</b></color>\n\n" +
                "• <b>1) Zırhlı Vagonun Varsa (EN HIZLI):</b> <b>[3] Zırhlı Vagon</b> (+50 Max HP & Top) ile kırmızı at arabalarına <b>FAREYLE TIKLAYIP</b> zaman kaybetmeden yol üstünde patlat (+25 Altın)!\n\n" +
                "• <b>2) Alternatif Kaçış ([Shift] Basılı Tut):</b> Zırhlı vagonun yoksa veya yetişemiyorsan <b>[Shift] basılı tutup zamanı geri sararak</b> pusudan ve hasardan kurtulabilirsin."
            );
        }

        private void UpdateChasingBanditVehicles(float now)
        {
            Vector3 trainPos = locomotive.transform.position;
            Vector3 right = locomotive.transform.right;
            Vector3 forward = locomotive.transform.forward;
            Quaternion trainRot = locomotive.transform.rotation;

            for (int i = 0; i < _activeCount; i++)
            {
                GameObject b = _activeBandits[i];
                if (b == null) continue;

                // Virajlı ve dallanan raylarda bile trenle paralel yarışan araç hareketi!
                float wobble = Mathf.Sin(now * 3f + i * 1.7f) * 0.5f;
                Vector3 targetPos = trainPos + right * (_banditXOffsets[i] + wobble) + forward * _banditZOffsets[i];
                targetPos.y = 0.5f;

                b.transform.position = Vector3.Lerp(b.transform.position, targetPos, Time.deltaTime * 5f);
                b.transform.rotation = Quaternion.Slerp(b.transform.rotation, trainRot, Time.deltaTime * 6f);
            }

            // Haydut başı hasar SABİT (14 HP; ilk uyarı dalgası 10 HP), ama hayatta kalan araba sayısı arttıkça
            // ateş sıklığı artar -> 5-7 at arabası çok yüksek toplam hasar vurur, çoklu Zırhlı Vagon (+50 HP) şart olur!
            if (_activeCount > 0 && now >= _nextBanditShotTime)
            {
                int shooterIdx = Random.Range(0, _activeCount);
                Vector3 from = _activeBandits[shooterIdx].transform.position + new Vector3(0f, 1.3f, 0f);
                Vector3 to = locomotive.transform.position + new Vector3(0f, 0.8f, -2f);
                _banditLaser.SetPosition(0, from);
                _banditLaser.SetPosition(1, to);
                _banditLaser.enabled = true;
                _banditLaserTimer = 0.22f;

                float dynamicInterval = Mathf.Max(0.32f, 1.55f / _activeCount);
                _nextBanditShotTime = now + dynamicInterval;

                bool isFirstWarningWave = _wavesSpawnedCount == 1 && !locomotive.HasArmoredWagon;
                int dmg = isFirstWarningWave ? 10 : 14;
                locomotive.TakeBanditDamage(dmg);
                if (locomotive.IsGameOver)
                {
                    ClearAllBanditsToPool();
                }
            }
        }

        /* ---------------------------------------------------------------------
           SLAYT 12 KURALI: Physics.RaycastNonAlloc + hazır _aimHits dizisi!
           Oyuncunun fareyle tıkladığı haydut aracını bulur, Zırhlı Vagon topunu
           ona çevirip ateş eder ve aracı patlatır (+25 Altın)!
           --------------------------------------------------------------------- */
        private void TryShootClickedBandit(Vector2 screenPos)
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            Ray ray = _mainCamera.ScreenPointToRay(screenPos);
            int hitCount = Physics.RaycastNonAlloc(ray, _aimHits, 180f);

            int targetIndex = -1;
            for (int h = 0; h < hitCount; h++)
            {
                Transform hitRoot = _aimHits[h].transform.root;
                for (int i = 0; i < _activeCount; i++)
                {
                    if (_activeBandits[i] != null && _activeBandits[i].transform == hitRoot)
                    {
                        targetIndex = i;
                        break;
                    }
                }
                if (targetIndex != -1) break;
            }

            if (targetIndex == -1) return;

            GameObject target = _activeBandits[targetIndex];
            Vector3 turretPos = locomotive.GetArmoredTurretPosition();
            Vector3 hitPos = target.transform.position + new Vector3(0f, 0.8f, 0f);

            // Zırhlı Vagon top namlusunu hedefe çevir!
            Transform turret = locomotive.GetArmoredTurretTransform();
            if (turret != null)
            {
                Vector3 lookDir = hitPos - turret.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.01f)
                    turret.rotation = Quaternion.LookRotation(lookDir) * Quaternion.Euler(0f, -90f, 0f);
            }

            // Parlak Top Atışı Işını + Patlama Parlaması!
            _cannonBeam.SetPosition(0, turretPos);
            _cannonBeam.SetPosition(1, hitPos);
            _cannonBeam.enabled = true;
            _explosionFlash.transform.position = hitPos;
            _explosionFlash.SetActive(true);
            _cannonBeamTimer = 0.25f;

            // Vurulan haydut aracını havuza iade et (Destroy yok!)
            _banditPool.Release(target);
            _activeBandits[targetIndex] = _activeBandits[_activeCount - 1];
            _banditXOffsets[targetIndex] = _banditXOffsets[_activeCount - 1];
            _banditZOffsets[targetIndex] = _banditZOffsets[_activeCount - 1];
            _activeBandits[--_activeCount] = null;

            TrackEditorController.SharedMarket?.AddGold(bountyPerBandit, "Zırhlı Top: Haydut Aracı Vuruldu");

            if (_activeCount == 0)
            {
                _waveActive = false;
            }
        }

        private void ClearAllBanditsToPool()
        {
            for (int i = 0; i < _activeCount; i++)
            {
                if (_activeBandits[i] != null)
                {
                    _banditPool.Release(_activeBandits[i]);
                    _activeBandits[i] = null;
                }
            }
            _activeCount = 0;
            _waveActive = false;
        }

        private GameObject CreateBanditVehicleFallback()
        {
            if (banditPrefab != null) return Instantiate(banditPrefab);

            GameObject buggy = GameObject.CreatePrimitive(PrimitiveType.Cube);
            buggy.name = "SteppeBanditBuggy_Pooled";
            buggy.transform.localScale = new Vector3(1.6f, 1.1f, 2.6f);
            var rend = buggy.GetComponent<MeshRenderer>();
            if (rend != null) rend.material.color = new Color(0.78f, 0.15f, 0.12f);
            return buggy;
        }

        private void OnGUI()
        {
            IsWaveActive = _waveActive;
            if (!_waveActive || TrackEditorController.IsMenuOpen || locomotive == null || locomotive.IsGameOver) return;

            GUI.color = Color.white;
            GUI.contentColor = Color.white;

            if (!_stylesReady || _alertTextStyle == null)
            {
                _alertTextStyle = new GUIStyle
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    richText = true,
                    wordWrap = true
                };
                _alertTextStyle.normal.textColor = Color.white;
                _stylesReady = true;
            }

            float w = Mathf.Min(580f, Mathf.Max(340f, Screen.width - 704f));
            float x = (Screen.width - w) * 0.5f;
            GUI.DrawTexture(new Rect(x, 64f, w, 86f), _alertBorder);
            GUI.DrawTexture(new Rect(x + 2f, 66f, w - 4f, 82f), _alertBg);

            string msg = locomotive.HasArmoredWagon
                ? $"HAYDUT SALDIRISI! Zırhlı topun hazır — kırmızı araçlara FAREYLE TIKLA (+25 Altın)! (Kalan: {_activeCount} · {_remainingTime:F1} sn)"
                : $"HAYDUT SALDIRISI! Zırhlı Vagonun YOK ([3] ile alabilirsin · {_remainingTime:F1} sn)";
            GUI.Label(new Rect(x + 10f, 68f, w - 20f, 44f), msg, _alertTextStyle);

            // HAYDUT SALDIRISI BOYUNCA GÖRÜNEN TREN CAN BARI (Her Zırhlı Vagon +50 Max HP ekler!)
            float hpRatio = Mathf.Clamp01((float)locomotive.CurrentHealth / Mathf.Max(1, locomotive.MaxHealth));
            Rect hpOuter = new Rect(x + 24f, 116f, w - 48f, 24f);
            GUI.DrawTexture(hpOuter, _alertBorder);
            GUI.DrawTexture(new Rect(hpOuter.x + 1.5f, hpOuter.y + 1.5f, hpOuter.width - 3f, hpOuter.height - 3f), _hpBgTex);
            GUI.DrawTexture(new Rect(hpOuter.x + 2f, hpOuter.y + 2f, (hpOuter.width - 4f) * hpRatio, hpOuter.height - 4f),
                hpRatio > 0.35f ? _hpGreenTex : _hpRedTex);
            GUI.Label(hpOuter, $"<size=13><b>TREN CANI: {locomotive.CurrentHealth} / {locomotive.MaxHealth} HP  (Zırhlı Vagon: {locomotive.ArmoredWagonCount})</b></size>", _alertTextStyle);

            // ZAMAN PUSULASI ([Shift]) DURUMA GÖRE NET ANLATILIR (Zorunlu değil — Zırhlı yoksa veya yetişemezsen alternatif!)
            bool isCritical = hpRatio <= 0.50f;
            float rPulse = Mathf.PingPong(Time.unscaledTime * (isCritical ? 6.0f : 2.0f), 1f);
            Rect hintRect = new Rect(x, 156f, w, 46f);
            GUI.DrawTexture(hintRect, (isCritical && rPulse > 0.45f) ? _alertBorder : _rewindHintBorderTex);
            GUI.DrawTexture(new Rect(hintRect.x + 2.5f, hintRect.y + 2.5f, hintRect.width - 5f, hintRect.height - 5f),
                (isCritical && rPulse > 0.45f) ? _alertBg : _rewindHintBgTex);

            string rewindMsg;
            if (isCritical)
                rewindMsg = "<color=#ffee55><size=15><b>CANIN %50 ALTI! Yetişemiyorsan [Shift] BASILI TUT → Zamanı geri sarıp treni kurtar!</b></size></color>";
            else if (locomotive.HasArmoredWagon)
                rewindMsg = "<color=#aaffff><size=13><b>Alternatif (İsteğe Bağlı):</b> Vurmak daha hızlıdır; zorlanırsan <b>[Shift] basılı tutup</b> zamanı geri sarabilirsin.</size></color>";
            else
                rewindMsg = "<color=#99ffff><size=14><b>ZIRHLI VAGONUN YOK! [Shift] BASILI TUT → Zamanı geri sarıp hasar almadan kurtul!</b></size></color>";

            GUI.Label(new Rect(hintRect.x + 10f, hintRect.y + 4f, hintRect.width - 20f, hintRect.height - 8f), rewindMsg, _alertTextStyle);
        }
    }
}
