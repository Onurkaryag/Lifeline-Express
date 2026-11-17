using System;

namespace IronCaravan.Collections
{
    /* =========================================================================
       1. AŞAMA (SPRINT 1) - ÖZEL YIĞIN (ARRAY STACK)
       -------------------------------------------------------------------------
       MANTIK: Üst üste dizilmiş yemek tabakları gibidir.
       KURAL:  Son giren ilk çıkar (LIFO - Last In First Out).
       NEREDE KULLANILACAK: Slayt 15 - Ray döşerken Ctrl+Z ile geri alma (Undo).
       ========================================================================= */
    public sealed class ArrayStack<T>
    {
        // Tabaklarımızı içine koyduğumuz çekmeceli dolap (Dizi)
        private T[] _items;

        // Dolapta şu an kaç tane tabak olduğunu sayan sayaç
        private int _count;

        // Dışarıdan tabak sayısını öğrenmek için
        public int Count => _count;

        // Dolabın toplam kaç tabaklık yeri olduğunu gösterir
        public int Capacity => _items.Length;

        // Yığın tamamen boş mu? (Tabak yoksa true verir)
        public bool IsEmpty => _count == 0;

        // [HOCA DEĞİŞTİR DERSE]: Başlangıç dolap boyutunu buradan değiştir (varsayılan 16)
        public ArrayStack(int initialCapacity = 16)
        {
            if (initialCapacity < 1)
                initialCapacity = 16;

            _items = new T[initialCapacity];
            _count = 0; // İlk başta dolap bomboş
        }

        /* ---------------------------------------------------------------------
           PUSH: En üste yeni bir tabak koyar (O(1) Hızında çalışır)
           --------------------------------------------------------------------- */
        public void Push(T item)
        {
            // Eğer çekmeceler tamamen dolduysa, dolabı 2 katına büyüt
            if (_count == _items.Length)
            {
                Grow();
            }

            // Yeni tabağı sıradaki boş çekmeceye koy ve sayacı 1 artır
            _items[_count] = item;
            _count++;
        }

        /* ---------------------------------------------------------------------
           POP: En üstteki tabağı alır ve yığından siler (O(1) Hızında çalışır)
           --------------------------------------------------------------------- */
        public T Pop()
        {
            if (_count == 0)
                throw new InvalidOperationException("Yığın boş, tabak çekilemez!");

            _count--; // Sayacı 1 azalt
            T item = _items[_count];
            _items[_count] = default; // Çekmeceyi temizle (bellek sızıntısını önler)
            return item;
        }

        /* ---------------------------------------------------------------------
           TRYPOP (Slayt 15): Güvenli çekme.
           Yığın boşsa oyun çökmez, 'false' döner. Doluysa tabağı verir.
           --------------------------------------------------------------------- */
        public bool TryPop(out T item)
        {
            if (_count == 0)
            {
                item = default;
                return false; // Boş olduğu için işlem yapılamadı
            }

            _count--;
            item = _items[_count];
            _items[_count] = default;
            return true; // Başarıyla çekildi
        }

        /* ---------------------------------------------------------------------
           PEEK: En üstteki tabağa sadece göz ucuyla bakar (yığından silmez)
           --------------------------------------------------------------------- */
        public T Peek()
        {
            if (_count == 0)
                throw new InvalidOperationException("Yığın boş!");

            return _items[_count - 1]; // En son çekmecedeki elemanı göster
        }

        /* ---------------------------------------------------------------------
           CLEAR: Dolaptaki tüm tabakları boşaltır, sıfırlar
           --------------------------------------------------------------------- */
        public void Clear()
        {
            Array.Clear(_items, 0, _count);
            _count = 0;
        }

        /* ---------------------------------------------------------------------
           GROW: Dolap dolduğunda yer açmak için kapasiteyi 2 katına çıkarır
           --------------------------------------------------------------------- */
        private void Grow()
        {
            // [HOCA DEĞİŞTİR DERSE]: Büyüme oranını buradan değiştirebilirsin (* 2 yerine * 3 vb.)
            int newCapacity = _items.Length * 2;
            T[] newArray = new T[newCapacity];
            Array.Copy(_items, newArray, _count); // Eskileri yeni geniş dolaba taşı
            _items = newArray;
        }
    }
}
