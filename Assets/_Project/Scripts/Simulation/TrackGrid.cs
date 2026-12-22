using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public enum TileKind
    {
        Empty,
        Rock,
        Track,
        Start,
        Goal
    }

    // RingQueue tabanlı BFS ile yol doğrulaması yapan saf C# kanyon ray ızgarası.
    // Oyun karşılığı: [K] Kanyon Köprü Editörü (8x5 karelik ızgara; Start'tan Goal'a ray bağlanınca 3D köprü açılır).
    public sealed class TrackGrid
    {
        private readonly TileKind[] _tiles;

        // Kanyon ızgarasının sütun (Width=8) ve satır (Height=5) boyutları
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

            StartX = 0;
            StartY = Height / 2;
            GoalX = Width - 1;
            GoalY = Height / 2;

            SetTile(StartX, StartY, TileKind.Start);
            SetTile(GoalX, GoalY, TileKind.Goal);

            if (Width >= 8 && Height >= 5)
            {
                SetTile(3, 1, TileKind.Rock);
                SetTile(3, 2, TileKind.Rock);
                SetTile(4, 2, TileKind.Rock);
                SetTile(4, 3, TileKind.Rock);
            }
        }

        // Kuzey dağ geçidi için daha yoğun kayalı ikinci kanyon düzeni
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

        public bool CanEdit(int x, int y)
        {
            if (!IsInside(x, y)) return false;
            TileKind current = GetTile(x, y);
            return current == TileKind.Empty || current == TileKind.Track;
        }

        public TileKind[] Snapshot()
        {
            TileKind[] copy = new TileKind[_tiles.Length];
            for (int i = 0; i < _tiles.Length; i++)
                copy[i] = _tiles[i];
            return copy;
        }

        // Başlangıçtan hedefe kesintisiz ray hattı olup olmadığını RingQueue BFS ile kontrol eder — O(V + E)
        public bool IsPathComplete()
        {
            bool[] visited = new bool[_tiles.Length];
            var queue = new RingQueue<int>(Width * Height);

            int startIdx = StartY * Width + StartX;
            int goalIdx = GoalY * Width + GoalX;

            visited[startIdx] = true;
            queue.Enqueue(startIdx);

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

    // Tek bir geri alınabilir ray koyma/silme hamlesini temsil eden komut sınıfı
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
            _previousTile = grid.GetTile(x, y);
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
