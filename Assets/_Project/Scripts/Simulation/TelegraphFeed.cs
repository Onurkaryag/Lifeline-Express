using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /* =========================================================================
       3. AŞAMA (SPRINT 3) - TELGRAF AKIŞI (TELEGRAPH FEED)
       -------------------------------------------------------------------------
       SLAYT REFERANSI:
         - Slayt 9:  Abonelik Unity tarafında OnEnable / OnDisable çiftinde açılıp kapanır.
         - Slayt 12: SendMessage / string event YASAK; doğrudan C# event kullanılır.
         - Slayt 14: Mesajlar kendi yazdığımız RingQueue<string> kuyruğuna sırayla girer.
       PERFORMANS: Send() ve DeliverNext() işlemleri O(1) sabit zamanda çalışır.
       ========================================================================= */
    public sealed class TelegraphFeed
    {
        // 1. Aşamada kendi yazdığımız dairesel kuyruk
        private readonly RingQueue<string> _messages;

        // Slayt 12 kuralı: SendMessage yerine doğrudan C# event
        public event Action<string> OnMessageDelivered;

        // Sırada teslim edilmeyi bekleyen telgraf sayısı
        public int PendingCount => _messages.Count;
        public bool HasPending => !_messages.IsEmpty;

        // [HOCA DEĞİŞTİR DERSE]: Telgraf kuyruğu başlangıç kapasitesi (varsayılan 16)
        public TelegraphFeed(int initialCapacity = 16)
        {
            _messages = new RingQueue<string>(initialCapacity);
        }

        /* ---------------------------------------------------------------------
           SEND (O(1)): Yeni telgraf mesajını kuyruğun sonuna ekler.
           --------------------------------------------------------------------- */
        public void Send(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            _messages.Enqueue(message);
        }

        /* ---------------------------------------------------------------------
           DELIVERNEXT (O(1)): Sıradaki ilk telgrafı kuyruktan çıkarır ve
           abone olan (OnEnable ile bağlanmış) dinleyicilere haber verir.
           --------------------------------------------------------------------- */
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
