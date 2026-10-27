using System;

namespace IronCaravan.Collections
{
    /// <summary>
    /// Dairesel Dizi Tabanlı Kuyruk (Circular Buffer Queue) veri yapısı.
    /// FIFO (İlk Giren İlk Çıkar) prensibiyle çalışır.
    /// </summary>
    public sealed class RingQueue<T>
    {
        private T[] _buffer;
        private int _head;   // Sıranın başındaki elemanın indeksi
        private int _tail;   // Yeni gelecek elemanın ekleneceği indeks
        private int _count;  // Kuyrukta şu an kaç eleman olduğu

        public int Count => _count;
        public int Capacity => _buffer.Length;
        public bool IsEmpty => _count == 0;

        public RingQueue(int capacity = 16)
        {
            if (capacity < 1)
                capacity = 16;

            _buffer = new T[capacity];
            _head = 0;
            _tail = 0;
            _count = 0;
        }

        // O(1) - Slayt 14: Kuyruğun sonuna yeni eleman ekler
        public void Enqueue(T item)
        {
            // Eğer dizi tamamen dolduysa kapasiteyi 2 katına çıkar
            if (_count == _buffer.Length)
            {
                Grow();
            }

            _buffer[_tail] = item;
            _tail = (_tail + 1) % _buffer.Length; // Dizi sonuna gelirse başa dön (wrap)
            _count++;
        }

        // O(1) - Slayt 14: Kuyruğun başındaki elemanı alır ve sıradan çıkarır
        public T Dequeue()
        {
            if (_count == 0)
                throw new InvalidOperationException("Kuyruk boş, eleman çekilemez!");

            T item = _buffer[_head];
            _buffer[_head] = default; // Bellek sızıntısını önlemek için boşalt
            _head = (_head + 1) % _buffer.Length; // Baş işaretçisini bir ileri sar
            _count--;
            return item;
        }

        // O(1) - Güvenli çıkarma: Boşsa hata vermez, false döner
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

        // O(1) - Sıranın en önündekine bakar ama sıradan çıkarmaz
        public T Peek()
        {
            if (_count == 0)
                throw new InvalidOperationException("Kuyruk boş!");

            return _buffer[_head];
        }

        // Kuyruğu tamamen boşaltır
        public void Clear()
        {
            Array.Clear(_buffer, 0, _buffer.Length);
            _head = 0;
            _tail = 0;
            _count = 0;
        }

        // Kapasite dolduğunda 2 katı büyüklükte yeni dizi açar ve sırayı düzene sokar
        private void Grow()
        {
            int newCapacity = _buffer.Length * 2;
            T[] newBuffer = new T[newCapacity];

            // Dairesel sırayı yeni diziye baştan sona düzgünce kopyala
            for (int i = 0; i < _count; i++)
            {
                newBuffer[i] = _buffer[(_head + i) % _buffer.Length];
            }

            _buffer = newBuffer;
            _head = 0;
            _tail = _count;
        }
    }
}
