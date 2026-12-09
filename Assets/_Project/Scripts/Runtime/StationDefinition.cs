using UnityEngine;

namespace IronCaravan.Runtime
{
    /* =========================================================================
       3. AŞAMA (SPRINT 3) - İSTASYON VERİ KARTI (SCRIPTABLE OBJECT)
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 7 (Data lives in assets) ve Slayt 11.
       MANTIK: İstasyonun adı, konumu ve yolcu sabır süresi kodun içine
               gömülmez; Unity'de veri dosyası (asset) olarak saklanır.
       ========================================================================= */
    [CreateAssetMenu(menuName = "Iron Caravan/Station", fileName = "SO_Station")]
    public sealed class StationDefinition : ScriptableObject
    {
        // [HOCA DEĞİŞTİR DERSE]: İstasyon ayarlarını buradan veya Unity Inspector'dan değiştirebilirsin
        [SerializeField] private string stationName = "Bozkır İstasyonu";
        [SerializeField] private float platformDistance = 20f;   // Tam 20. metrede
        [SerializeField] private float stopRadius = 6f;          // 14m - 26m arası biniş bölgesi
        [SerializeField, Min(1)] private float passengerPatience = 20f; // Tam 20 saniye sabır
        [SerializeField] private GameObject passengerPrefab;

        public string StationName => stationName;
        public float PlatformDistance => platformDistance;
        public float StopRadius => stopRadius;
        public float PassengerPatience => passengerPatience;
        public GameObject PassengerPrefab => passengerPrefab;
    }
}
