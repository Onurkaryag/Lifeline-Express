using UnityEngine;

namespace IronCaravan.Runtime
{
    // İstasyon verilerini kod yerine Unity varlığı (asset) olarak tutan ScriptableObject.
    [CreateAssetMenu(menuName = "Iron Caravan/Station", fileName = "SO_Station")]
    public sealed class StationDefinition : ScriptableObject
    {
        [SerializeField] private string stationName = "Steppe Station"; // İstasyon adı
        [SerializeField] private float platformDistance = 20f;          // Peron başlangıç mesafesi
        [SerializeField] private float stopRadius = 6f;                 // Trenin yolcu alabileceği durma yarıçapı (m)
        [SerializeField, Min(1)] private float passengerPatience = 20f; // Perondaki yolcunun sabır süresi (saniye)
        [SerializeField] private GameObject passengerPrefab;            // Havuzlanan 3D yolcu prefab'ı

        public string StationName => stationName;
        public float PlatformDistance => platformDistance;
        public float StopRadius => stopRadius;
        public float PassengerPatience => passengerPatience;
        public GameObject PassengerPrefab => passengerPrefab;
    }
}
