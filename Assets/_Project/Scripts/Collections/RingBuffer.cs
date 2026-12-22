using System;

namespace IronCaravan.Collections
{
    // Sabit kapasiteli dairesel tampon (Deque).
    // Oyunda kullanıldığı yer: [Shift] Zaman Pusulası (LocomotiveController — tren konumu, hızı ve canını 10 sn geri sarar).
    // Kapasite dolunca yeni bellek ayırmaz, en eski kaydın üstüne yazar (Zero-GC).
    public sealed class RingBuffer<T>
    {
        private readonly T[] _items;
        private int _start; // En eski kaydın indeksi
        private int _end;   // Yeni kaydın yazılacağı indeks
        private int _count;

        public int Count => _count;
        public int Capacity => _items.Length;
        public bool IsEmpty => _count == 0;

        // 50 Hz FixedUpdate x 10 saniye = 500 kare kayıt (süreyi değiştirmek için kapasite değiştirilir)
        public RingBuffer(int capacity = 500)
        {
            if (capacity < 1) capacity = 500;
            _items = new T[capacity];
            _start = 0;
            _end = 0;
            _count = 0;
        }

        // Her FixedUpdate karesinde trenin anlık durumunu sona kaydeder; dolduysa en eskiyi ezer — O(1)
        public void PushBack(in T item)
        {
            _items[_end] = item;
            _end = (_end + 1) % _items.Length;

            if (_count == _items.Length)
                _start = (_start + 1) % _items.Length;
            else
                _count++;
        }

        // [Shift] basılıyken en yeni kayıttan geriye doğru kare çeker — O(1)
        public bool TryPopBack(out T item)
        {
            if (_count == 0)
            {
                item = default;
                return false;
            }

            _end = (_end - 1 + _items.Length) % _items.Length;
            item = _items[_end];
            _items[_end] = default;
            _count--;
            return true;
        }

        public void Clear()
        {
            Array.Clear(_items, 0, _items.Length);
            _start = 0;
            _end = 0;
            _count = 0;
        }
    }
}
