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

    /// <summary>
    /// Slayt 11: Numbers live in assets, not in code (ScriptableObject).
    /// Tasarımcıların kod açmadan vagon özelliklerini düzenlemesini sağlar.
    /// </summary>
    [CreateAssetMenu(menuName = "Iron Caravan/Wagon", fileName = "Wagon_Definition")]
    public sealed class WagonDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Kargo Vagonu";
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
