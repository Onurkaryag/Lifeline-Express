using UnityEngine;

namespace IronCaravan.Runtime
{
    /* =========================================================================
       GENİŞ, DÖNMELİ VE DALLANAN 3D BOZKIR RAY AĞI (STEPPE TRACK NETWORK)
       -------------------------------------------------------------------------
       5 Şehir, 6 Dallanan ve Halka Oluşturan Kavisli 3D Ray Hattı:
         0: Değirmenköy (-65, -45) -> Tarım & Değirmen (Gıda)
         1: Demirkaya   (-50, +55) -> Maden & Dökümhane (Maden)
         2: Tuzovası    (+15, -55) -> Tuz Havuzları & Depolar (Tuz/Gıda)
         3: İpekhan     (+75,  -5) -> Altın Kubbeli Kervansaray (İpek/Ticaret)
         4: Kömürtepe   (+45, +65) -> Kömür Siloları & Kule (Kömür/Maden)
       Lokomotif ve tüm vagonlar seçilen Dijkstra rotasındaki virajlardan
       dönerek ilerler!
       ========================================================================= */
    public static class SteppeTrackNetwork
    {
        public static readonly string[] CityNames =
        {
            "Millhaven",
            "Ironrock",
            "Saltplain",
            "Silkkeep",
            "Coalpeak"
        };

        public static readonly string[] CitySubtitles =
        {
            "Food & Windmill",
            "Iron & Foundry",
            "Salt & Camp",
            "Silk Caravanserai",
            "Coal & Industry"
        };

        // 5 Şehrin 950m x 880m Geniş Bozkır Haritasındaki 3D Konumları (Şehirler arası 11-15 sn sürüş!)
        public static readonly Vector3[] CityPositions =
        {
            new Vector3(-240f, 0f, -165f), // 0: Değirmenköy (Sol-Alt)
            new Vector3(-185f, 0f,  205f), // 1: Demirkaya   (Sol-Üst)
            new Vector3(  55f, 0f, -205f), // 2: Tuzovası    (Orta-Alt)
            new Vector3( 280f, 0f,  -18f), // 3: İpekhan     (Sağ-Orta)
            new Vector3( 165f, 0f,  240f)  // 4: Kömürtepe   (Sağ-Üst)
        };

        // Haritada 5 şehri birbirine bağlayan 6 dallanan ray hattı (Her biri 290m - 470m = 11-15 sn!)
        public static readonly (int A, int B, float CurveOffset)[] TrackEdges =
        {
            (0, 1, -52f), // Değirmenköy <-> Demirkaya (Kanyon Köprüsü hattı ~380m)
            (0, 2, -45f), // Değirmenköy <-> Tuzovası  (Güney Fırtına hattı ~320m)
            (2, 1,  38f), // Tuzovası    <-> Demirkaya (Orta çapraz makas ~470m)
            (2, 3, -45f), // Tuzovası    <-> İpekhan   (Güneydoğu Fırtına hattı ~305m)
            (1, 4,  52f), // Demirkaya   <-> Kömürtepe (Kuzey dağ hattı ~365m)
            (3, 4,  45f)  // İpekhan     <-> Kömürtepe (Doğu dönüş hattı ~290m)
        };

        // Aktif seçili Dijkstra rotasının örneklenmiş 3D yol noktaları (Zero-GC sabit diziler)
        private static readonly Vector3[] _routePoints = new Vector3[256];
        private static readonly float[] _routeCumDist = new float[256];
        private static int _routePointCount = 0;

        public static float TotalRouteLength { get; private set; } = 100f;
        public static int[] ActiveCityPath { get; private set; } = { 0, 1 };
        public static bool ActiveRouteUsesCanyonBridge { get; private set; } = false;
        // 0 = Güney Kanyonu (Değirmenköy <-> Demirkaya), 1 = Kuzey Kanyonu (Demirkaya <-> Kömürtepe), -1 = Yok
        public static int ActiveRouteCanyonIndex { get; private set; } = -1;
        public static bool ActiveRouteHasSaltStormZone { get; private set; } = false;
        public static float CanyonStopDistanceOnRoute { get; private set; } = 9999f;

        static SteppeTrackNetwork()
        {
            ResetToDefaultRoute();
        }

        // Oyun her Play edildiğinde (Domain Reload kapalı olsa bile) Değirmenköy'den başlatır!
        public static void ResetToDefaultRoute()
        {
            SetActiveRoute(new[] { 0, 1 });
        }

        // İki şehir arasındaki kavisli (Bezier) rayın orta kontrol noktasını hesaplar
        public static Vector3 GetEdgeControlPoint(int a, int b)
        {
            float curveOffset = 0f;
            for (int i = 0; i < TrackEdges.Length; i++)
            {
                if (TrackEdges[i].A == a && TrackEdges[i].B == b) { curveOffset = TrackEdges[i].CurveOffset; break; }
                if (TrackEdges[i].A == b && TrackEdges[i].B == a) { curveOffset = -TrackEdges[i].CurveOffset; break; }
            }

            Vector3 p0 = CityPositions[a];
            Vector3 p2 = CityPositions[b];
            Vector3 mid = (p0 + p2) * 0.5f;
            Vector3 dir = (p2 - p0).normalized;
            Vector3 right = new Vector3(dir.z, 0f, -dir.x);
            return mid + right * curveOffset;
        }

        public static Vector3 EvalQuadraticBezier(Vector3 p0, Vector3 p1, Vector3 p2, float t)
        {
            float u = 1f - t;
            return (u * u * p0) + (2f * u * t * p1) + (t * t * p2);
        }

        /* ---------------------------------------------------------------------
           SETACTIVEROUTE: [M] Haritasından seçilen Dijkstra şehir dizisini
           kavisli 3D ray hattına çevirir. Tren anında bu yola kilitlenir!
           --------------------------------------------------------------------- */
        public static void SetActiveRoute(int[] cityPath)
        {
            if (cityPath == null || cityPath.Length < 2)
            {
                cityPath = new[] { 0, 1 };
            }

            ActiveCityPath = cityPath;
            ActiveRouteUsesCanyonBridge = false;
            ActiveRouteCanyonIndex = -1;
            ActiveRouteHasSaltStormZone = false;
            CanyonStopDistanceOnRoute = 9999f;
            _routePointCount = 0;

            const int samplesPerEdge = 48;
            float accumDist = 0f;

            for (int seg = 0; seg < cityPath.Length - 1; seg++)
            {
                int from = cityPath[seg];
                int to = cityPath[seg + 1];
                Vector3 p0 = CityPositions[from];
                Vector3 p1 = GetEdgeControlPoint(from, to);
                Vector3 p2 = CityPositions[to];

                // Köprü 0: Güney Kanyonu (0 <-> 1) | Köprü 1: Kuzey Dağ Kanyonu (1 <-> 4)
                bool isSouthCanyon = (from == 0 && to == 1) || (from == 1 && to == 0);
                bool isNorthCanyon = (from == 1 && to == 4) || (from == 4 && to == 1);
                if ((isSouthCanyon || isNorthCanyon) && !ActiveRouteUsesCanyonBridge)
                {
                    ActiveRouteUsesCanyonBridge = true;
                    ActiveRouteCanyonIndex = isSouthCanyon ? 0 : 1;
                    CanyonStopDistanceOnRoute = accumDist + (isSouthCanyon ? 135f : 128f);
                }

                // Güney Tuz Bozkırı hatları (Tuzovası bağlantıları) Tuz Fırtınası bölgesidir!
                bool isStormZoneEdge = (from == 0 && to == 2) || (from == 2 && to == 0) ||
                                       (from == 2 && to == 3) || (from == 3 && to == 2);
                if (isStormZoneEdge)
                {
                    ActiveRouteHasSaltStormZone = true;
                }

                int startStep = seg == 0 ? 0 : 1;
                for (int s = startStep; s <= samplesPerEdge; s++)
                {
                    if (_routePointCount >= _routePoints.Length) break;

                    float t = (float)s / samplesPerEdge;
                    Vector3 pt = EvalQuadraticBezier(p0, p1, p2, t);
                    pt.y = 0.5f;

                    if (_routePointCount > 0)
                        accumDist += Vector3.Distance(_routePoints[_routePointCount - 1], pt);

                    _routePoints[_routePointCount] = pt;
                    _routeCumDist[_routePointCount] = accumDist;
                    _routePointCount++;
                }
            }

            TotalRouteLength = accumDist;
        }

        /* ---------------------------------------------------------------------
           SAMPLEACTIVEROUTE (Zero-GC):
           Verilen mesafe (metre) için tren veya vagonun 3D pozisyonunu ve
           ray yönüne bakan dönüş açısını verir!
           --------------------------------------------------------------------- */
        public static void SampleActiveRoute(float distance, out Vector3 position, out Quaternion rotation)
        {
            if (_routePointCount < 2)
            {
                position = new Vector3(0f, 0.5f, distance);
                rotation = Quaternion.identity;
                return;
            }

            // Rota başından geriye taşan vagonları başlangıç doğrultusunda düz uzat
            if (distance <= 0f)
            {
                Vector3 dir = (_routePoints[1] - _routePoints[0]).normalized;
                position = _routePoints[0] + dir * distance;
                rotation = Quaternion.LookRotation(dir);
                return;
            }

            if (distance >= TotalRouteLength)
            {
                int last = _routePointCount - 1;
                Vector3 dir = (_routePoints[last] - _routePoints[last - 1]).normalized;
                position = _routePoints[last] + dir * (distance - TotalRouteLength);
                rotation = Quaternion.LookRotation(dir);
                return;
            }

            // İkili veya hızlı doğrusal arama ile doğru aralığı bul
            for (int i = 0; i < _routePointCount - 1; i++)
            {
                float d0 = _routeCumDist[i];
                float d1 = _routeCumDist[i + 1];
                if (distance >= d0 && distance <= d1)
                {
                    float segLen = d1 - d0;
                    float frac = segLen > 0.0001f ? (distance - d0) / segLen : 0f;
                    position = Vector3.Lerp(_routePoints[i], _routePoints[i + 1], frac);
                    Vector3 dir = (_routePoints[i + 1] - _routePoints[i]).normalized;
                    rotation = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir) : Quaternion.identity;
                    return;
                }
            }

            position = _routePoints[_routePointCount - 1];
            rotation = Quaternion.identity;
        }

        // Tren şu an 5 şehirden hangisinin peronunda? (Değilse -1)
        public static int GetNearestCity(Vector3 worldPos, float stopRadius = 15f)
        {
            float bestDistSq = stopRadius * stopRadius;
            int bestCity = -1;

            for (int i = 0; i < CityPositions.Length; i++)
            {
                float dx = worldPos.x - CityPositions[i].x;
                float dz = worldPos.z - CityPositions[i].z;
                float dSq = dx * dx + dz * dz;
                if (dSq <= bestDistSq)
                {
                    bestDistSq = dSq;
                    bestCity = i;
                }
            }

            return bestCity;
        }

        // Her şehrin ray kenarına tam yanaşmış ama hiçbir ray/manevra hattıyla çakışmayan peron merkezi!
        public static readonly Vector3[] CityPlatformOffsets =
        {
            new Vector3(-3.6f, 0f,  4.2f), // 0: Değirmenköy (ray dibinde, 0 çakışma)
            new Vector3(-5.0f, 0f, -3.4f), // 1: Demirkaya   (ray dibinde, 0 çakışma)
            new Vector3(-5.0f, 0f, -1.4f), // 2: Tuzovası    (ray dibinde, 0 çakışma)
            new Vector3(-3.8f, 0f,  3.2f), // 3: İpekhan     (ray dibinde, 0 çakışma)
            new Vector3( 1.3f, 0f,  4.4f)  // 4: Kömürtepe   (ray dibinde, 0 çakışma)
        };

        // Her şehrin açık taş yolcu peronundaki bekleme sırası pozisyonu
        public static Vector3 GetCityPlatformPassengerPos(int cityId, int slotIndex)
        {
            if (cityId < 0 || cityId >= CityPositions.Length) cityId = 0;
            Vector3 plat = CityPositions[cityId] + CityPlatformOffsets[cityId];
            return new Vector3(plat.x + 0.35f, 0.55f, plat.z - 2.0f + (slotIndex * 1.05f));
        }
    }
}
