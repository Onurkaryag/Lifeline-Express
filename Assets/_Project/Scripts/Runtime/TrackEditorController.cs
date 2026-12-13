using UnityEngine;
using UnityEngine.InputSystem;
using IronCaravan.Simulation;

namespace IronCaravan.Runtime
{
    /* =========================================================================
       4. AŞAMA (SPRINT 4) - MENÜ YIĞINI VE KANYON RAY EDİTÖRÜ KONTROLCÜSÜ
       -------------------------------------------------------------------------
       SLAYT REFERANSLARI:
         - Slayt 6 & 15: TrackEditHistory (Çift ArrayStack: _undo ve _redo)
                         ve IEditorCommand (SetTrackCommand).
         - Slayt 15 & 21: UIScreenStack (ArrayStack ile menüde Geri / Back tuşu)
                          ve Kanyon Ray Döşeme Bulmacası (Canyon puzzle).
       KONTROLLER (FARE GEREKTİRMEZ):
         - [Tab]: Menüyü açar
         - [Esc / Backspace]: Bir önceki menü ekranına döner (UIScreenStack.Back)
         - Kanyon Editöründe: [WASD / Oklar] İmleç | [Space] Ray Koy/Sil
                              [Ctrl+Z veya Z] Geri Al | [Ctrl+Y veya Y] İleri Al
       ========================================================================= */
    public sealed class TrackEditorController : MonoBehaviour
    {
        // Diğer kontrolcüler (LocomotiveController, StationController) menü açıkken dursun diye
        public static bool IsMenuOpen { get; private set; }
        // 3D dünyada kanyon köprüsünün kurulup kurulmadığı bilgisi
        public static bool IsCanyonBridgeBuilt { get; private set; }

        [Header("3D Kanyon Köprüsü (Editör tamamlanınca aktif olur)")]
        [SerializeField] private GameObject canyonBridgeVisual;

        private const string ScreenMain = "Ana Menü";
        private const string ScreenCanyon = "Kanyon Ray Editörü";
        private const string ScreenHelp = "Kontroller & Yardım";

        // Saf C# simülasyon yapılarımız
        private TrackGrid _grid;
        private TrackEditHistory _history;
        private UIScreenStack _screenStack;

        // Kanyon haritasında seçili kare koordinatı
        private int _cursorX = 1;
        private int _cursorY = 2;
        private bool _isPathComplete = false;
        private string _editorFeedback = "Kayaların etrafından ray döşeyip Hedef Şehre ulaşın!";

        // Zero-GC için bir kez oluşturulan renkli dokular
        private Texture2D _overlayBg;
        private Texture2D _emptyTex;
        private Texture2D _rockTex;
        private Texture2D _trackTex;
        private Texture2D _startTex;
        private Texture2D _goalTex;
        private Texture2D _cursorTex;

        private GUIStyle _overlayStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _textStyle;
        private GUIStyle _tileStyle;

        private void Awake()
        {
            _grid = new TrackGrid(8, 5);
            _history = new TrackEditHistory();
            _screenStack = new UIScreenStack(8);
            IsMenuOpen = false;
            IsCanyonBridgeBuilt = false;

            // Oyun başında kanyon köprüsü henüz kurulmamış (gizli)
            if (canyonBridgeVisual != null)
            {
                canyonBridgeVisual.SetActive(false);
            }

            _overlayBg = MakeTex(new Color(0.06f, 0.08f, 0.12f, 0.95f));
            _emptyTex  = MakeTex(new Color(0.32f, 0.28f, 0.23f, 1f));   // Bozkır toprağı
            _rockTex   = MakeTex(new Color(0.18f, 0.17f, 0.17f, 1f));   // Kanyon kayası
            _trackTex  = MakeTex(new Color(0.85f, 0.55f, 0.20f, 1f));   // Döşenen ray (turuncu-altın)
            _startTex  = MakeTex(new Color(0.20f, 0.55f, 0.85f, 1f));   // Başlangıç (mavi)
            _goalTex   = MakeTex(new Color(0.20f, 0.72f, 0.35f, 1f));   // Hedef şehir (yeşil)
            _cursorTex = MakeTex(new Color(1.00f, 0.92f, 0.25f, 1f));   // Seçili imleç çerçevesi (sarı)
        }

        private void OnDestroy()
        {
            IsMenuOpen = false;
            IsCanyonBridgeBuilt = false;
            DestroyIfValid(_overlayBg);
            DestroyIfValid(_emptyTex);
            DestroyIfValid(_rockTex);
            DestroyIfValid(_trackTex);
            DestroyIfValid(_startTex);
            DestroyIfValid(_goalTex);
            DestroyIfValid(_cursorTex);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            // [Tab]: Menü kapalıysa Ana Menüyü aç; açıksa tamamen kapat
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                if (!_screenStack.IsOpen)
                {
                    _screenStack.Open(ScreenMain);
                }
                else
                {
                    _screenStack.CloseAll();
                }
                IsMenuOpen = _screenStack.IsOpen;
                return;
            }

            if (!_screenStack.IsOpen) return;

            // Slayt 15: [Esc] veya [Backspace] -> Menü yığınında her zaman BİR ÖNCEKİ ekrana dön!
            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame)
            {
                _screenStack.Back();
                IsMenuOpen = _screenStack.IsOpen;
                return;
            }

            string current = _screenStack.CurrentScreen;

            if (current == ScreenMain)
            {
                HandleMainMenuInput(keyboard);
            }
            else if (current == ScreenCanyon)
            {
                HandleCanyonEditorInput(keyboard);
            }
        }

        private void HandleMainMenuInput(Keyboard keyboard)
        {
            // [1]: Kanyon Ray Editörünü aç (UIScreenStack.Open)
            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                _screenStack.Open(ScreenCanyon);
            }
            // [2]: Kontroller & Yardım ekranını aç (UIScreenStack.Open)
            else if (keyboard.digit2Key.wasPressedThisFrame)
            {
                _screenStack.Open(ScreenHelp);
            }
        }

        private void HandleCanyonEditorInput(Keyboard keyboard)
        {
            // İmleç hareketi (W/A/S/D veya Ok tuşları)
            if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                _cursorY = Mathf.Max(0, _cursorY - 1);
            if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                _cursorY = Mathf.Min(_grid.Height - 1, _cursorY + 1);
            if (keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame)
                _cursorX = Mathf.Max(0, _cursorX - 1);
            if (keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
                _cursorX = Mathf.Min(_grid.Width - 1, _cursorX + 1);

            // [Space]: Seçili kareye ray döşe veya kaldır (IEditorCommand + TrackEditHistory.Do)
            if (keyboard.spaceKey.wasPressedThisFrame)
            {
                if (_grid.CanEdit(_cursorX, _cursorY))
                {
                    TileKind next = _grid.GetTile(_cursorX, _cursorY) == TileKind.Empty
                        ? TileKind.Track
                        : TileKind.Empty;

                    _history.Do(new SetTrackCommand(_grid, _cursorX, _cursorY, next));
                    SyncBridgeState();
                    _editorFeedback = next == TileKind.Track
                        ? $"({_cursorX}, {_cursorY}) karesine ray döşendi."
                        : $"({_cursorX}, {_cursorY}) karesindeki ray kaldırıldı.";
                }
                else
                {
                    _editorFeedback = "⚠️ Kaya, Başlangıç veya Hedef kareye ray döşenemez!";
                }
            }

            // Slayt 15: [Ctrl + Z] (veya Unity Editor rahatlığı için tek başına Z) -> UNDO
            if (keyboard.zKey.wasPressedThisFrame)
            {
                if (_history.Undo())
                {
                    SyncBridgeState();
                    _editorFeedback = "↩️ Son hamle geri alındı (Undo).";
                }
                else
                {
                    _editorFeedback = "Geri alınacak hamle kalmadı.";
                }
            }

            // Slayt 15: [Ctrl + Y] (veya tek başına Y) -> REDO
            if (keyboard.yKey.wasPressedThisFrame)
            {
                if (_history.Redo())
                {
                    SyncBridgeState();
                    _editorFeedback = "↪️ Geri alınan hamle tekrar uygulandı (Redo).";
                }
                else
                {
                    _editorFeedback = "İleri alınacak hamle kalmadı.";
                }
            }
        }

        // Haritada yol tamamlandıysa 3D kanyon köprüsünü açar, Undo ile bozulursa kapatır
        private void SyncBridgeState()
        {
            _isPathComplete = _grid.IsPathComplete();
            IsCanyonBridgeBuilt = _isPathComplete;

            if (canyonBridgeVisual != null)
            {
                canyonBridgeVisual.SetActive(_isPathComplete);
            }
        }

        private void EnsureStyles()
        {
            if (_overlayStyle != null) return;

            _overlayStyle = new GUIStyle(GUI.skin.box);
            _overlayStyle.normal.background = _overlayBg;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                richText = true
            };
            _titleStyle.normal.textColor = new Color(1f, 0.85f, 0.4f);

            _textStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                richText = true,
                wordWrap = true
            };
            _textStyle.normal.textColor = Color.white;

            _tileStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _tileStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            if (!_screenStack.IsOpen) return;

            EnsureStyles();

            float w = 680f;
            float h = 500f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.Box(new Rect(x, y, w, h), GUIContent.none, _overlayStyle);

            string current = _screenStack.CurrentScreen;
            GUI.Label(new Rect(x + 20, y + 16, w - 40, 32), $"🧭 {current.ToUpper()}  <color=#99ccff>(Yığın Derinliği: {_screenStack.Depth})</color>", _titleStyle);

            if (current == ScreenMain)
            {
                DrawMainMenu(x, y, w);
            }
            else if (current == ScreenCanyon)
            {
                DrawCanyonEditor(x, y, w);
            }
            else if (current == ScreenHelp)
            {
                DrawHelpScreen(x, y, w);
            }

            GUI.Label(new Rect(x + 24, y + h - 36, w - 48, 24),
                "<color=#ffdd88><b>[Esc / Backspace]:</b> Bir Önceki Ekrana Dön (UIScreenStack.Back)   |   <b>[Tab]:</b> Menüyü Kapat</color>",
                _textStyle);
        }

        private void DrawMainMenu(float x, float y, float w)
        {
            GUI.Label(new Rect(x + 40, y + 80, w - 80, 30),
                "Menü ekranları kendi yazdığımız <b>ArrayStack</b> tabanlı <b>UIScreenStack</b> ile yönetilir.", _textStyle);

            GUI.Label(new Rect(x + 60, y + 150, w - 120, 32),
                "<b>[1]</b>   🛠️  <b>Kanyon Ray Editörü</b> (Ray Döşe + Ctrl+Z / Ctrl+Y)", _textStyle);
            GUI.Label(new Rect(x + 60, y + 195, w - 120, 32),
                "<b>[2]</b>   📖  <b>Kontroller & Yardım</b> (Alt Menü Örneği)", _textStyle);
            GUI.Label(new Rect(x + 60, y + 240, w - 120, 32),
                "<b>[Esc]</b> 🚂  <b>Oyuna Geri Dön</b>", _textStyle);
        }

        private void DrawCanyonEditor(float x, float y, float w)
        {
            string pathBanner = _isPathComplete
                ? "<color=#66ff88><b>✅ KANYON HATTI TAMAMLANDI! İki şehir birbirine bağlandı!</b></color>"
                : $"<color=#aaddff>{_editorFeedback}</color>";

            GUI.Label(new Rect(x + 24, y + 54, w - 48, 28), pathBanner, _textStyle);
            GUI.Label(new Rect(x + 24, y + 82, w - 48, 24),
                $"<b>Undo Yığını:</b> {_history.UndoCount}   |   <b>Redo Yığını:</b> {_history.RedoCount}   |   <b>Seçili Kare:</b> ({_cursorX}, {_cursorY})",
                _textStyle);

            // 8 x 5 Kanyon Izgarasını Çiz
            float tileSize = 54f;
            float gap = 5f;
            float gridW = _grid.Width * (tileSize + gap);
            float startX = x + (w - gridW) * 0.5f;
            float startY = y + 118f;

            for (int gy = 0; gy < _grid.Height; gy++)
            {
                for (int gx = 0; gx < _grid.Width; gx++)
                {
                    float tx = startX + gx * (tileSize + gap);
                    float ty = startY + gy * (tileSize + gap);

                    // Seçili imlecin etrafına parlak sarı çerçeve çiz
                    if (gx == _cursorX && gy == _cursorY)
                    {
                        GUI.DrawTexture(new Rect(tx - 3, ty - 3, tileSize + 6, tileSize + 6), _cursorTex);
                    }

                    TileKind kind = _grid.GetTile(gx, gy);
                    GUI.DrawTexture(new Rect(tx, ty, tileSize, tileSize), GetTextureForTile(kind));

                    string label = kind switch
                    {
                        TileKind.Start => "BAŞ",
                        TileKind.Goal  => "ŞEHİR",
                        TileKind.Rock  => "KAYA",
                        TileKind.Track => "═══",
                        _              => ""
                    };

                    if (!string.IsNullOrEmpty(label))
                    {
                        GUI.Label(new Rect(tx, ty, tileSize, tileSize), label, _tileStyle);
                    }
                }
            }

            GUI.Label(new Rect(x + 24, y + 422, w - 48, 24),
                "<b>[WASD / Oklar]:</b> Kare Seç   |   <b>[Space]:</b> Ray Koy/Sil   |   <b>[Ctrl+Z / Z]:</b> Geri Al   |   <b>[Ctrl+Y / Y]:</b> İleri Al",
                _textStyle);
        }

        private void DrawHelpScreen(float x, float y, float w)
        {
            GUI.Label(new Rect(x + 40, y + 80, w - 80, 26), "<b>Oyun İçi Tek El Kontrolleri:</b>", _textStyle);
            GUI.Label(new Rect(x + 50, y + 118, w - 100, 24), "• <b>[W / S]:</b> Treni İleri / Geri Sür (ve kopan vagonlara kenetlen)", _textStyle);
            GUI.Label(new Rect(x + 50, y + 148, w - 100, 24), "• <b>[1 / 2 / 3]:</b> Kargo / Yolcu (+4 Koltuk) / Zırhlı Vagon Ekle", _textStyle);
            GUI.Label(new Rect(x + 50, y + 178, w - 100, 24), "• <b>[4 / 5]:</b> Sondaki Vagonu / Aradaki Zırhlıyı Sil", _textStyle);
            GUI.Label(new Rect(x + 50, y + 208, w - 100, 24), "• <b>[Q]:</b> Haydut Saldırısı (Treni İkiye Böl)", _textStyle);
            GUI.Label(new Rect(x + 50, y + 238, w - 100, 24), "• <b>[E / F]:</b> Perona Yolcu Çağır / Sıradaki Yolcuyu Trene Al", _textStyle);
            GUI.Label(new Rect(x + 50, y + 268, w - 100, 24), "• <b>[A / D]:</b> Telgraf Geçmişinde Gez", _textStyle);
            GUI.Label(new Rect(x + 50, y + 298, w - 100, 24), "• <b>[Tab]:</b> Ana Menü & Kanyon Ray Editörü", _textStyle);
            GUI.Label(new Rect(x + 40, y + 345, w - 80, 30), "<color=#88ffaa>Şimdi [Esc] tuşuna basıp Ana Menüye geri dönmeyi deneyin!</color>", _textStyle);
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
