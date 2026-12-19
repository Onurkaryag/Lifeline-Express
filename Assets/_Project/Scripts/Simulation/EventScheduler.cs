using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /* =========================================================================
       6. AŞAMA (SPRINT 6) - OLAY ZAMANLAYICI VE VIP KUYRUĞU (EVENT SCHEDULER)
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 6 (EventScheduler) ve Slayt 18 (VIP & World Events).
       MANTIK: Kendi yazdığımız MinHeap<TItem, TPriority> ile çalışır.
         - Dünya Olayları: Zamanı en yakın olan olay (Tuz Fırtınası, Haydut Dalgası)
           en önce tetiklenir.
         - VIP Yolcular: Vali (Öncelik 1) normal yolcuların (Öncelik 10) önüne geçer!
       ========================================================================= */

    public enum WorldEventKind
    {
        SaltStorm,  // Tuz Fırtınası (hattı yavaşlatır)
        BanditWave, // Bozkır Haydut Dalgası
        VipArrival  // Vali / VIP Yolcu perona gelir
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

    public sealed class EventScheduler
    {
        private readonly MinHeap<ScheduledWorldEvent, float> _events = new MinHeap<ScheduledWorldEvent, float>(16);
        private readonly MinHeap<string, int> _vipQueue = new MinHeap<string, int>(16);
        private int _nextId = 1;

        public int ScheduledEventCount => _events.Count;
        public int VipQueueCount => _vipQueue.Count;

        // Yeni bir dünya olayını (fırtına / haydut dalgası) belirli saniyeye zamanlar (O(log n))
        public void ScheduleEvent(WorldEventKind kind, string description, float triggerTime)
        {
            var evt = new ScheduledWorldEvent(_nextId++, kind, description, triggerTime);
            _events.Push(evt, triggerTime);
        }

        // Zamanı gelmiş olan en yakın olayı çeker (zamanı gelmediyse false döner)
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

        // Slayt 18: VIP Yolcu (örn. Vali -> priority 1) normal yolcunun (priority 10) önüne geçer!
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
