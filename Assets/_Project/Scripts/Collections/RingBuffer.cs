using System;

namespace IronCaravan.Collections
{
    /* =========================================================================
       6. AŞAMA (SPRINT 6) - SABİT KAPASİTELİ HALKA TAMPON (RING BUFFER / DEQUE)
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 16 ("Rewind: a fixed-capacity ring buffer").
       MANTIK:
         - Kayıt yaparken en eski kaydın üstüne yazar (Queue gibi -> PushBack).
         - Geri sararken en yeni kayıttan geriye doğru çeker (Stack gibi -> TryPopBack).
         - İkisi bir arada: Deque (Çift uçlu sabit boyutlu tampon).
       HEDEF (SLAYT 16): 50 Hz x 10 saniye = 500 kayıt, struct, Zero-GC, < 4 MB!
       PERFORMANS: PushBack ve TryPopBack işlemleri O(1) sabit zamanda çalışır.
       ========================================================================= */
    public sealed class RingBuffer<T>
    {
        private readonly T[] _items;
        private int _start; // En eski kaydın indeksi
        private int _end;   // Yeni kaydın yazılacağı indeks
        private int _count;

        public int Count => _count;
        public int Capacity => _items.Length;
        public bool IsEmpty => _count == 0;

        // [HOCA DEĞİŞTİR DERSE]: 50 Hz x 10 saniye = 500 kayıt (Slayt 16)
        public RingBuffer(int capacity = 500)
        {
            if (capacity < 1) capacity = 500;
            _items = new T[capacity];
            _start = 0;
            _end = 0;
            _count = 0;
        }

        /* ---------------------------------------------------------------------
           PUSHBACK (Slayt 16 - O(1), Zero-GC):
           Yeni anlık kaydı sona ekler. Kapasite dolduysa en eskinin üstüne yazar!
           --------------------------------------------------------------------- */
        public void PushBack(in T item)
        {
            _items[_end] = item;
            _end = (_end + 1) % _items.Length;

            if (_count == _items.Length)
                _start = (_start + 1) % _items.Length; // En eski kaydı düşür
            else
                _count++;
        }

        /* ---------------------------------------------------------------------
           TRYPOPBACK (Slayt 16 - O(1), Zero-GC):
           Geri sarma sırasında en yeni kaydı çeker. Boşsa false döner.
           --------------------------------------------------------------------- */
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
