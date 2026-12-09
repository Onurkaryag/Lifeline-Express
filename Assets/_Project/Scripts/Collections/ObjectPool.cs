using System;

namespace IronCaravan.Collections
{
    /* =========================================================================
       3. AŞAMA (SPRINT 3) - YIĞIN TABANLI NESNE HAVUZU (OBJECT POOL)
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 12 (Performance) ve Slayt 15 (Stack).
       MANTIK: Restoranda her müşteri için yeni tabak alıp çöpe atmak yerine
               (Instantiate / Destroy), kullanılan tabağı yıkayıp rafa koymak
               ve sıradaki müşteride tekrar kullanmaktır.
       VERİ YAPISI: 1. Aşamada kendi yazdığımız ArrayStack<T> kullanır.
       PERFORMANS:  Get() ve Release() işlemleri O(1) sabit zamanda çalışır (Zero-GC).
       ========================================================================= */
    public sealed class ObjectPool<T> where T : class
    {
        // Kullanılmayan (boşta bekleyen) nesneleri kendi yazdığımız Stack'te tutarız
        private readonly ArrayStack<T> _pool;

        // Havuz boşsa yeni nesne üreten fabrika metodu
        private readonly Func<T> _createFunc;

        // Nesne havuzdan alınırken ve havuza iade edilirken çalışacak opsiyonel işlemler
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;

        // Havuzda şu an hazır bekleyen nesne sayısı
        public int AvailableCount => _pool.Count;

        // [HOCA DEĞİŞTİR DERSE]: Başlangıç havuz kapasitesini buradan değiştirebilirsin (varsayılan 16)
        public ObjectPool(
            Func<T> createFunc,
            Action<T> onGet = null,
            Action<T> onRelease = null,
            int initialCapacity = 16)
        {
            _createFunc = createFunc ?? throw new ArgumentNullException(nameof(createFunc));
            _onGet = onGet;
            _onRelease = onRelease;
            _pool = new ArrayStack<T>(initialCapacity);
        }

        /* ---------------------------------------------------------------------
           GET (O(1)): Havuzda hazır bekleyen nesne varsa onu verir.
           Yoksa fabrika metoduyla yeni bir tane üretir.
           --------------------------------------------------------------------- */
        public T Get()
        {
            T item;

            if (_pool.TryPop(out T pooledItem))
            {
                item = pooledItem; // Raftan hazır olanı aldık (Yeni bellek harcanmadı!)
            }
            else
            {
                item = _createFunc(); // Rafta kalmadıysa yeni bir tane üret
            }

            _onGet?.Invoke(item);
            return item;
        }

        /* ---------------------------------------------------------------------
           RELEASE (O(1)): İşi biten nesneyi yok etmez (Destroy yapmaz),
           tekrar kullanılmak üzere havuz yığınının tepesine geri koyar.
           --------------------------------------------------------------------- */
        public void Release(T item)
        {
            if (item == null) return;

            _onRelease?.Invoke(item);
            _pool.Push(item);
        }

        /* ---------------------------------------------------------------------
           CLEAR: Havuzdaki tüm referansları temizler.
           --------------------------------------------------------------------- */
        public void Clear()
        {
            _pool.Clear();
        }
    }
}
