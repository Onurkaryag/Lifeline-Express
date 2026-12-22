namespace IronCaravan.Simulation
{
    // Tek bir vagonun hafif çalışma anı durumu (Zero-GC için struct).
    public struct WagonState
    {
        public string Name;
        public float Distance;
        public float Load;

        public WagonState(string name, float distance = 0f, float load = 0f)
        {
            Name = name;
            Distance = distance;
            Load = load;
        }
    }
}
