using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /* =========================================================================
       3. AŞAMA (SPRINT 3) - PERON YOLCU KUYRUĞU (PLATFORM QUEUE)
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 6 (Mapping Table) ve Slayt 14 (Circular-Buffer Queue).
       MANTIK: İstasyonda bekleyen yolcular ilk gelen ilk biner (FIFO) kuralıyla
               trene biner.
       ÖZEL KURAL (SLAYT 14):
               "A passenger who runs out of patience gets a cancel flag;
                Dequeue skips them."
               Sabrı tükenen yolcu diziden kaydırılarak silinmez (O(n) olmasın diye).
               Sadece IsCancelled = true bayrağı alır; trene binişte otomatik atlanır!
       ========================================================================= */

    /// <summary>
    /// Peronda bekleyen tek bir yolcunun saf C# bilgisi.
    /// </summary>
    public sealed class Passenger
    {
        public string Name;
        public float ArrivalTime;   // Perona geldiği saniye
        public float Patience;      // Kaç saniye sabredebileceği (Tam sayı: örn. 15 sn)
        public bool IsCancelled;    // Sabrı tükendiyse true olur ve Dequeue onu atlar

        public Passenger(string name, float arrivalTime = 0f, float patience = 15f)
        {
            Name = name;
            ArrivalTime = arrivalTime;
            Patience = patience;
            IsCancelled = false;
        }

        // Yolcunun sabrı doldu mu kontrolü
        public bool IsExpired(float currentTime)
        {
            return (currentTime - ArrivalTime) >= Patience;
        }

        // Slayt 14: Sabrı biten yolcuya iptal bayrağı takar (kuyruğu kaydırmaz!)
        public void Cancel()
        {
            IsCancelled = true;
        }
    }

    /// <summary>
    /// Slayt 6 & 14: İstasyon peronundaki yolcu sırasını RingQueue ile yönetir.
    /// </summary>
    public sealed class PlatformQueue
    {
        // 1. Aşamada kendi yazdığımız dairesel kuyruk
        private readonly RingQueue<Passenger> _queue;

        // Kuyruktaki toplam (iptal olanlar dahil ham) kayıt sayısı
        public int RawCount => _queue.Count;
        public bool IsEmpty => _queue.IsEmpty;

        // [HOCA DEĞİŞTİR DERSE]: Peron kuyruğunun başlangıç kapasitesi (varsayılan 16)
        public PlatformQueue(int initialCapacity = 16)
        {
            _queue = new RingQueue<Passenger>(initialCapacity);
        }

        /* ---------------------------------------------------------------------
           JOINPLATFORM (O(1)): Yeni yolcuyu peron sırasının en arkasına ekler.
           --------------------------------------------------------------------- */
        public Passenger JoinPlatform(string passengerName, float currentTime = 0f, float patience = 15f)
        {
            var passenger = new Passenger(passengerName, currentTime, patience);
            _queue.Enqueue(passenger);
            return passenger;
        }

        /* ---------------------------------------------------------------------
           TRYBOARDNEXT (Slayt 14 - O(1) amortize):
           Sıradaki sabrı tükenmemiş ilk yolcuyu trene bindirir.
           İptal bayrağı (IsCancelled) olan veya süresi dolmuş yolcuları ATLAR!
           --------------------------------------------------------------------- */
        public bool TryBoardNext(float currentTime, out Passenger boardedPassenger)
        {
            while (_queue.TryDequeue(out Passenger next))
            {
                // Eğer yolcu önceden iptal edildiyse veya sabır süresi dolduysa onu atla
                if (next.IsCancelled || next.IsExpired(currentTime))
                {
                    next.Cancel();
                    continue;
                }

                boardedPassenger = next;
                return true;
            }

            boardedPassenger = null;
            return false;
        }

        public void Clear()
        {
            _queue.Clear();
        }
    }
}
