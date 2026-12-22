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

        // Lazy deletion flag avoids O(n) removal from the middle of the queue
        public void Cancel()
        {
            IsCancelled = true;
        }
    }

    // FIFO station passenger queue backed by RingQueue with lazy cancellation.
    public sealed class PlatformQueue
    {
        private readonly RingQueue<Passenger> _queue;

        public int RawCount => _queue.Count;
        public bool IsEmpty => _queue.IsEmpty;

        public PlatformQueue(int initialCapacity = 16)
        {
            _queue = new RingQueue<Passenger>(initialCapacity);
        }

        // O(1) amortized
        public Passenger JoinPlatform(string passengerName, float currentTime = 0f, float patience = 15f)
        {
            var passenger = new Passenger(passengerName, currentTime, patience);
            _queue.Enqueue(passenger);
            return passenger;
        }

        // O(1) amortized; skips cancelled or expired passengers on dequeue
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
