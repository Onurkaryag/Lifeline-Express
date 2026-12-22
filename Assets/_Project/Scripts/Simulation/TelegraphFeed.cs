using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // RingQueue ve doğrudan C# event kullanan FIFO telgraf mesaj akışı.
    // Oyun karşılığı: Sol alttaki telgraf bildirim bandı (StationController OnEnable'da abone olur, OnDisable'da kapatır).
    public sealed class TelegraphFeed
    {
        private readonly RingQueue<string> _messages;

        public event Action<string> OnMessageDelivered;

        public int PendingCount => _messages.Count;
        public bool HasPending => !_messages.IsEmpty;

        public TelegraphFeed(int initialCapacity = 16)
        {
            _messages = new RingQueue<string>(initialCapacity);
        }

        // Mesajı kuyruğun sonuna ekler — O(1) amortize
        public void Send(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            _messages.Enqueue(message);
        }

        // Sıradaki mesajı çıkarıp abonelere bildirir — O(1)
        public bool DeliverNext(out string deliveredMessage)
        {
            if (_messages.TryDequeue(out deliveredMessage))
            {
                OnMessageDelivered?.Invoke(deliveredMessage);
                return true;
            }

            deliveredMessage = null;
            return false;
        }

        public void Clear()
        {
            _messages.Clear();
        }
    }
}
