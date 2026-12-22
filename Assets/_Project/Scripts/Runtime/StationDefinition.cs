using UnityEngine;

namespace IronCaravan.Runtime
{
    // İstasyon verilerini kod yerine Unity varlığı (asset) olarak tutan ScriptableObject.
    [CreateAssetMenu(menuName = "Iron Caravan/Station", fileName = "SO_Station")]
    public sealed class StationDefinition : ScriptableObject
    {
        [SerializeField] private string stationName = "Steppe Station";
        [SerializeField] private float platformDistance = 20f;
        [SerializeField] private float stopRadius = 6f;
        [SerializeField, Min(1)] private float passengerPatience = 20f;
        [SerializeField] private GameObject passengerPrefab;

        public string StationName => stationName;
        public float PlatformDistance => platformDistance;
        public float StopRadius => stopRadius;
        public float PassengerPatience => passengerPatience;
        public GameObject PassengerPrefab => passengerPrefab;
    }
}
