using System;

namespace IronCaravan.Collections
{
    // Dinamik dizi tabanlı LIFO (son giren ilk çıkar) yığın.
    // Oyunda kullanıldığı yerler: Kanyon Editörü Geri/İleri Al (TrackEditHistory), Menü Geçmişi (UIScreenStack),
    // Nesne Havuzu (ObjectPool) ve Pazar Alım/Satım İptali (MarketBoard).
    public sealed class ArrayStack<T>
    {
        private T[] _items;
        private int _count;

        public int Count => _count;
        public int Capacity => _items.Length;
        public bool IsEmpty => _count == 0;

        // Başlangıç kapasitesi (varsayılan 16); dolunca Grow() ile 2 katına çıkar
        public ArrayStack(int initialCapacity = 16)
        {
            if (initialCapacity < 1)
                initialCapacity = 16;

            _items = new T[initialCapacity];
            _count = 0;
        }

        // Yığının tepesine yeni eleman koyar — O(1) amortize
        public void Push(T item)
        {
            if (_count == _items.Length)
                Grow();

            _items[_count] = item;
            _count++;
        }

        // Yığının tepesindeki en son elemanı çıkarıp döndürür — O(1)
        public T Pop()
        {
            if (_count == 0)
                throw new InvalidOperationException("Stack is empty.");

            _count--;
            T item = _items[_count];
            _items[_count] = default; // Referansı temizleyip bellek sızıntısını önler
            return item;
        }

        // Güvenli çekme: yığın boşsa hata fırlatmaz, false döner — O(1)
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

        // En üstteki elemana silmeden bakar (ör. UIScreenStack'te aktif menüyü okurken) — O(1)
        public T Peek()
        {
            if (_count == 0)
                throw new InvalidOperationException("Stack is empty.");

            return _items[_count - 1];
        }

        public void Clear()
        {
            Array.Clear(_items, 0, _count);
            _count = 0;
        }

        // Kapasite dolunca diziyi 2 kat büyütür (büyüme çarpanı * 2 buradan değiştirilebilir)
        private void Grow()
        {
            int newCapacity = _items.Length * 2;
            T[] newArray = new T[newCapacity];
            Array.Copy(_items, newArray, _count);
            _items = newArray;
        }
    }
}
