using System;

namespace IronCaravan.Collections
{
    /// <summary>
    /// Dizi tabanlı özel Yığın (Stack) veri yapısı.
    /// LIFO (Son Giren İlk Çıkar) prensibiyle çalışır.
    /// </summary>
    public sealed class ArrayStack<T>
    {
        private T[] _items;
        private int _count;

        public int Count => _count;
        public int Capacity => _items.Length;
        public bool IsEmpty => _count == 0;

        public ArrayStack(int initialCapacity = 16)
        {
            if (initialCapacity < 1)
                initialCapacity = 16;

            _items = new T[initialCapacity];
            _count = 0;
        }

        // O(1) - Yığının en üstüne yeni eleman ekler
        public void Push(T item)
        {
            // Eğer dizi tamamen dolduysa kapasiteyi 2 katına çıkar
            if (_count == _items.Length)
            {
                Grow();
            }

            _items[_count] = item;
            _count++;
        }

        // O(1) - En üstteki elemanı alır ve yığından siler
        public T Pop()
        {
            if (_count == 0)
                throw new InvalidOperationException("Yığın boş, eleman çekilemez!");

            _count--;
            T item = _items[_count];
            _items[_count] = default; // Bellek sızıntısını önlemek için boşalt
            return item;
        }

        // O(1) - Güvenli çekme: Boşsa hata fırlatmaz, false döner (Slayt 15'te istenen)
        public bool TryPop(out T item)
        {
            if (_count == 0)
            {
                item = default;
                return false;
            }

            _count--;
            item = _items[_count];
            _items[_count] = default;
            return true;
        }

        // O(1) - En üstteki elemana sadece bakar (yığından silmez)
        public T Peek()
        {
            if (_count == 0)
                throw new InvalidOperationException("Yığın boş!");

            return _items[_count - 1];
        }

        // Yığındaki tüm elemanları temizler
        public void Clear()
        {
            Array.Clear(_items, 0, _count);
            _count = 0;
        }

        // Dizi dolduğunda 2 katı büyüklükte yeni bir diziye geçer
        private void Grow()
        {
            int newCapacity = _items.Length * 2;
            T[] newArray = new T[newCapacity];
            Array.Copy(_items, newArray, _count);
            _items = newArray;
        }
    }
}
