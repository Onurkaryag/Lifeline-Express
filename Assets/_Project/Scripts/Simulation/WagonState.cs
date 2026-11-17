namespace IronCaravan.Simulation
{
    /// <summary>
    /// Slayt 11: Vagonun çalışma anındaki hafif saf C# durumu.
    /// Zero-GC hedefi için struct (değer tipi) olarak tanımlanmıştır.
    /// </summary>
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
