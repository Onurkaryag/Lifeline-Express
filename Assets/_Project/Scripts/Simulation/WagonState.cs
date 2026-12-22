namespace IronCaravan.Simulation
{
    // Lightweight value type representing a wagon's runtime state (zero-GC).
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
