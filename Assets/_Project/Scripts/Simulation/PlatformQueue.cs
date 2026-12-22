using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public sealed class Passenger
    {
        public string Name;
        public float ArrivalTime;
        public float Patience;
        public bool IsCancelled;

        public Passenger(string name, float arrivalTime = 0f, float patience = 15f)
        {
            Name = name;
            ArrivalTime = arrivalTime;
            Patience = patience;
            IsCancelled = false;
        }

        public bool IsExpired(float currentTime)
        {
            return (currentTime - ArrivalTime) >= Patience;
        }

        // İptal bayrağı (lazy deletion) sayesinde kuyruğun ortasından O(n) silme yapılmaz
        public void Cancel()
        {
            IsCancelled = true;
        }
    }

    // İptal bayraklı FIFO yolcu peronu kuyruğu (RingQueue tabanlı).
    // Oyun karşılığı: İstasyon peronunda [E] ile çağrılan ve [F] ile trene binen yolcu sırası.
    public sealed class PlatformQueue
    {
        private readonly RingQueue<Passenger> _queue;

        public int RawCount => _queue.Count;
        public bool IsEmpty => _queue.IsEmpty;

        public PlatformQueue(int initialCapacity = 16)
        {
            _queue = new RingQueue<Passenger>(initialCapacity);
        }

        // [E] tuşuyla perona yeni yolcu geldiğinde sıranın sonuna ekler — O(1) amortize
        public Passenger JoinPlatform(string passengerName, float currentTime = 0f, float patience = 15f)
        {
            var passenger = new Passenger(passengerName, currentTime, patience);
            _queue.Enqueue(passenger);
            return passenger;
        }

        // [F] tuşuyla trene binişte sabrı dolan veya iptal edilen yolcuları atlayıp ilk geçerli yolcuyu bindirir — O(1) amortize
        public bool TryBoardNext(float currentTime, out Passenger boardedPassenger)
        {
            while (_queue.TryDequeue(out Passenger next))
            {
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
