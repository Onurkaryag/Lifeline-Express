using System;

namespace IronCaravan.Collections
{
    // Dairesel dizi tabanlı FIFO (ilk giren ilk çıkar) kuyruk.
    // Oyunda kullanıldığı yerler: Perondaki Yolcu Sırası (PlatformQueue), Telgraf Akışı (TelegraphFeed),
    // Kanyon Köprüsü BFS Yol Kontrolü (TrackGrid) ve En Az Aktarmalı Rota (RoutePlanner.FindFewestHopsBFS).
    public sealed class RingQueue<T>
    {
        private T[] _buffer;
        private int _head; // Sıranın başı (ilk çıkacak yolcu/mesaj indeksi)
        private int _tail; // Sıranın sonu (yeni eklenecek yolcu/mesaj indeksi)
        private int _count;

        public int Count => _count;
        public int Capacity => _buffer.Length;
        public bool IsEmpty => _count == 0;

        // Başlangıç kuyruk kapasitesi (varsayılan 16); dolunca 2 kat büyür
        public RingQueue(int capacity = 16)
        {
            if (capacity < 1)
                capacity = 16;

            _buffer = new T[capacity];
            _head = 0;
            _tail = 0;
            _count = 0;
        }

        // Sıranın sonuna yeni eleman ekler (ör. [E] ile perona gelen yolcu) — O(1) amortize
        public void Enqueue(T item)
        {
            if (_count == _buffer.Length)
                Grow();

            _buffer[_tail] = item;
            _tail = (_tail + 1) % _buffer.Length; // Mod (%) sayesinde dizi sonuna gelince 0'a sarar
            _count++;
        }

        // Sıranın en başındaki elemanı çıkarır (ör. [F] ile ilk bekleyen yolcuyu trene bindirir) — O(1)
        public T Dequeue()
        {
            if (_count == 0)
                throw new InvalidOperationException("Queue is empty.");

            T item = _buffer[_head];
            _buffer[_head] = default;
            _head = (_head + 1) % _buffer.Length; // Kaydırma yapmadan sadece baş işaretçisi ilerler
            _count--;
            return item;
        }

        // Güvenli çekme: kuyruk boşsa hata fırlatmaz, false döner — O(1)
        public bool TryDequeue(out T item)
        {
            if (_count == 0)
            {
                item = default;
                return false;
            }

            item = Dequeue();
            return true;
        }

        // Sıradaki ilk elemana çıkarmadan bakar — O(1)
        public T Peek()
        {
            if (_count == 0)
                throw new InvalidOperationException("Queue is empty.");

            return _buffer[_head];
        }

        public void Clear()
        {
            Array.Clear(_buffer, 0, _buffer.Length);
            _head = 0;
            _tail = 0;
            _count = 0;
        }

        // Kapasite dolunca 2 katı dizi açar ve dairesel sırayı 0'dan başlayacak şekilde düzeltir
        private void Grow()
        {
            int newCapacity = _buffer.Length * 2;
            T[] newBuffer = new T[newCapacity];

            for (int i = 0; i < _count; i++)
                newBuffer[i] = _buffer[(_head + i) % _buffer.Length];

            _buffer = newBuffer;
            _head = 0;
            _tail = _count;
        }
    }
}
