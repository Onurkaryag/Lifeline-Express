using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public enum WorldEventKind
    {
        SaltStorm,
        BanditWave,
        VipArrival
    }

    public sealed class ScheduledWorldEvent
    {
        public int Id;
        public WorldEventKind Kind;
        public string Description;
        public float TriggerTime;

        public ScheduledWorldEvent(int id, WorldEventKind kind, string description, float triggerTime)
        {
            Id = id;
            Kind = kind;
            Description = description;
            TriggerTime = triggerTime;
        }
    }

    // MinHeap tabanlı zamanlanmış dünya olayları ve VIP öncelik kuyruğu.
    // Oyun karşılığı: Güzergah ortasında zamanı gelince tetiklenen Haydut Pusuları (BanditWaveController) ve VIP yolcu önceliği.
    public sealed class EventScheduler
    {
        private readonly MinHeap<ScheduledWorldEvent, float> _events = new MinHeap<ScheduledWorldEvent, float>(16);
        private readonly MinHeap<string, int> _vipQueue = new MinHeap<string, int>(16);
        private int _nextId = 1;

        public int ScheduledEventCount => _events.Count;
        public int VipQueueCount => _vipQueue.Count;

        // Yeni bir dünya olayını belirli zamana planlar — O(log n)
        public void ScheduleEvent(WorldEventKind kind, string description, float triggerTime)
        {
            var evt = new ScheduledWorldEvent(_nextId++, kind, description, triggerTime);
            _events.Push(evt, triggerTime);
        }

        // Zamanı gelen en yakın olayı kuyruktan çeker — O(log n)
        public bool TryPopDueEvent(float currentTime, out ScheduledWorldEvent dueEvent)
        {
            if (_events.TryPeek(out ScheduledWorldEvent next, out float nextTime) && nextTime <= currentTime)
            {
                dueEvent = _events.Pop();
                return true;
            }

            dueEvent = null;
            return false;
        }

        // Yolcuyu öncelik değerine göre kuyruğa ekler (küçük sayı = yüksek öncelik)
        public void EnqueuePassenger(string name, int priority)
        {
            _vipQueue.Push(name, priority);
        }

        public bool TryBoardHighestPriority(out string passengerName)
        {
            if (_vipQueue.Count == 0)
            {
                passengerName = null;
                return false;
            }

            passengerName = _vipQueue.Pop();
            return true;
        }
    }
}
