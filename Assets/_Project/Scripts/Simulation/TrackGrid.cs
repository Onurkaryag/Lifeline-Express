using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /* =========================================================================
       4. AŞAMA (SPRINT 4) - KANYON RAY HARİTASI VE RAY KOYMA KOMUTU
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 15 (200 steps undo) ve Slayt 21 (Canyon puzzle).
       MANTIK: 8 x 5 karelik sade kanyon bulmacası.
               - Başlangıç (Start) sol kenarda, Hedef Şehir (Goal) sağ kenarda.
               - Ortada kanyon kayaları (Rock) var; oyuncu etrafından ray (Track) döşer.
               - Yolun tamamlanıp tamamlanmadığı kendi RingQueue'muzla (BFS) kontrol edilir.
       ========================================================================= */

    public enum TileKind
    {
        Empty, // Boş arazi (ray döşenebilir)
        Rock,  // Kanyon kayası (engel, ray döşenemez)
        Track, // Oyuncunun döşediği demiryolu rayı
        Start, // Başlangıç noktası
        Goal   // Hedef şehir
    }

    /// <summary>
    /// Saf C# kanyon haritası ızgarası (Unity bağımsız).
    /// </summary>
    public sealed class TrackGrid
    {
        private readonly TileKind[] _tiles;

        // [HOCA DEĞİŞTİR DERSE]: Kanyon haritasının genişlik ve yüksekliği (varsayılan 8 x 5)
        public int Width { get; }
        public int Height { get; }
        public int StartX { get; private set; }
        public int StartY { get; private set; }
        public int GoalX { get; private set; }
        public int GoalY { get; private set; }

        public TrackGrid(int width = 8, int height = 5)
        {
            Width = width;
            Height = height;
            _tiles = new TileKind[width * height];
            SetupDefaultCanyon();
        }

        public void SetupDefaultCanyon()
        {
            for (int i = 0; i < _tiles.Length; i++)
                _tiles[i] = TileKind.Empty;

            // Sol ortada Başlangıç, sağ ortada Hedef Şehir
            StartX = 0;
            StartY = Height / 2;
            GoalX = Width - 1;
            GoalY = Height / 2;

            SetTile(StartX, StartY, TileKind.Start);
            SetTile(GoalX, GoalY, TileKind.Goal);

            // Ortada basit kanyon kayaları (bulmaca engeli)
            if (Width >= 8 && Height >= 5)
            {
                SetTile(3, 1, TileKind.Rock);
                SetTile(3, 2, TileKind.Rock);
                SetTile(4, 2, TileKind.Rock);
                SetTile(4, 3, TileKind.Rock);
            }
        }

        // 2. KANYON BULMACASI (Demirkaya <-> Kömürtepe Kuzey Dağ Kanyonu — daha zorlu kaya engelleri!)
        public static TrackGrid CreateNorthernCanyon(int width = 8, int height = 5)
        {
            var grid = new TrackGrid(width, height);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (grid.GetTile(x, y) == TileKind.Rock)
                        grid.SetTile(x, y, TileKind.Empty);

            if (width >= 8 && height >= 5)
            {
                grid.SetTile(2, 1, TileKind.Rock);
                grid.SetTile(2, 2, TileKind.Rock);
                grid.SetTile(2, 3, TileKind.Rock);
                grid.SetTile(5, 0, TileKind.Rock);
                grid.SetTile(5, 1, TileKind.Rock);
                grid.SetTile(5, 2, TileKind.Rock);
                grid.SetTile(4, 4, TileKind.Rock);
            }
            return grid;
        }

        public bool IsInside(int x, int y)
        {
            return x >= 0 && x < Width && y >= 0 && y < Height;
        }

        public TileKind GetTile(int x, int y)
        {
            return _tiles[y * Width + x];
        }

        public void SetTile(int x, int y, TileKind kind)
        {
            _tiles[y * Width + x] = kind;
        }

        // Sadece boş araziye ray koyulabilir veya var olan ray kaldırılabilir
        public bool CanEdit(int x, int y)
        {
            if (!IsInside(x, y)) return false;
            TileKind current = GetTile(x, y);
            return current == TileKind.Empty || current == TileKind.Track;
        }

        // Haritanın mevcut kopyasını alır (Slayt 15: 200 adım Undo testinde karşılaştırma için)
        public TileKind[] Snapshot()
        {
            TileKind[] copy = new TileKind[_tiles.Length];
            for (int i = 0; i < _tiles.Length; i++)
                copy[i] = _tiles[i];
            return copy;
        }

        /* ---------------------------------------------------------------------
           ISPATHCOMPLETE (Slayt 14 - BFS):
           Başlangıçtan Hedef Şehre kesintisiz ray hattı bağlandı mı kontrol eder.
           1. Aşamada kendi yazdığımız RingQueue kullanarak BFS taraması yapar!
           --------------------------------------------------------------------- */
        public bool IsPathComplete()
        {
            bool[] visited = new bool[_tiles.Length];
            var queue = new RingQueue<int>(Width * Height);

            int startIdx = StartY * Width + StartX;
            int goalIdx = GoalY * Width + GoalX;

            visited[startIdx] = true;
            queue.Enqueue(startIdx);

            // 4 yön: Sağ, Sol, Aşağı, Yukarı
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (queue.TryDequeue(out int currentIdx))
            {
                if (currentIdx == goalIdx) return true;

                int cx = currentIdx % Width;
                int cy = currentIdx / Width;

                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d];
                    int ny = cy + dy[d];
                    if (!IsInside(nx, ny)) continue;

                    int nextIdx = ny * Width + nx;
                    if (visited[nextIdx]) continue;

                    TileKind nextTile = _tiles[nextIdx];
                    if (nextTile == TileKind.Track || nextTile == TileKind.Goal)
                    {
                        visited[nextIdx] = true;
                        queue.Enqueue(nextIdx);
                    }
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Slayt 15: Ray koyma veya kaldırma işlemini kapsülleyen Komut fişi.
    /// </summary>
    public sealed class SetTrackCommand : IEditorCommand
    {
        private readonly TrackGrid _grid;
        private readonly int _x;
        private readonly int _y;
        private readonly TileKind _previousTile;
        private readonly TileKind _newTile;

        public SetTrackCommand(TrackGrid grid, int x, int y, TileKind newTile)
        {
            _grid = grid;
            _x = x;
            _y = y;
            _previousTile = grid.GetTile(x, y); // Geri alabilmek için eski halini hatırla!
            _newTile = newTile;
        }

        public void Execute()
        {
            _grid.SetTile(_x, _y, _newTile);
        }

        public void Undo()
        {
            _grid.SetTile(_x, _y, _previousTile);
        }
    }
}
