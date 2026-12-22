using System;

namespace IronCaravan.Collections
{
    // Sabit kapasiteli dairesel tampon (Deque); zamanı geri sarma (Zero-GC) için kullanılır.
    // Dolunca en eski kaydın üstüne yazar; PushBack ve TryPopBack O(1) çalışır.
    public sealed class RingBuffer<T>
    {
        private readonly T[] _items;
        private int _start; // En eski kaydın indeksi
        private int _end;   // Yeni kaydın yazılacağı indeks
        private int _count;

        public int Count => _count;
        public int Capacity => _items.Length;
        public bool IsEmpty => _count == 0;

        // Varsayılan 500 kayıt = 50 Hz FixedUpdate ile tam 10 saniye
        public RingBuffer(int capacity = 500)
        {
            if (capacity < 1) capacity = 500;
            _items = new T[capacity];
            _start = 0;
            _end = 0;
            _count = 0;
        }

        // Sona yeni kayıt ekler, dolduysa en eskinin üstüne yazar — O(1), Zero-GC
        public void PushBack(in T item)
        {
            _items[_end] = item;
            _end = (_end + 1) % _items.Length;

            if (_count == _items.Length)
                _start = (_start + 1) % _items.Length;
            else
                _count++;
        }

        // Geri sararken en son kaydı çeker — O(1), Zero-GC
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
