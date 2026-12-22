using UnityEngine;

namespace IronCaravan.Runtime
{
    public enum WagonKind
    {
        Locomotive,
        Cargo,
        Armored,
        Passenger
    }

    // Vagon özelliklerini kod yerine Unity varlığı (asset) olarak tutan ScriptableObject.
    [CreateAssetMenu(menuName = "Iron Caravan/Wagon", fileName = "Wagon_Definition")]
    public sealed class WagonDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Cargo Wagon";
        [SerializeField] private WagonKind kind = WagonKind.Cargo;
        [SerializeField, Min(1)] private float mass = 12f;
        [SerializeField] private int capacity = 20;
        [SerializeField] private GameObject prefab;

        public string DisplayName => displayName;
        public WagonKind Kind => kind;
        public float Mass => mass;
        public int Capacity => capacity;
        public GameObject Prefab => prefab;
    }
}
