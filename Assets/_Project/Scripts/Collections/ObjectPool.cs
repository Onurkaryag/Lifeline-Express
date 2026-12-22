using System;

namespace IronCaravan.Collections
{
    // ArrayStack tabanlı nesne havuzu (Zero-GC: Instantiate/Destroy yerine nesneleri tekrar kullanır).
    // Oyunda kullanıldığı yerler: Perondaki 3D Yolcu Modelleri (StationController) ve Haydut At Arabaları (BanditWaveController).
    public sealed class ObjectPool<T> where T : class
    {
        private readonly ArrayStack<T> _pool;
        private readonly Func<T> _createFunc;
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;

        // Havuzda tekrar kullanılmayı bekleyen hazır nesne sayısı
        public int AvailableCount => _pool.Count;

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

        // Havuzdan hazır 3D yolcu/haydut çeker; boşsa fabrika metoduyla yeni üretir — O(1)
        public T Get()
        {
            T item = _pool.TryPop(out T pooledItem) ? pooledItem : _createFunc();
            _onGet?.Invoke(item);
            return item;
        }

        // İşi biten yolcu/haydut objesini silmez (Destroy yok), gizleyip havuza geri koyar — O(1)
        public void Release(T item)
        {
            if (item == null) return;

            _onRelease?.Invoke(item);
            _pool.Push(item);
        }

        public void Clear()
        {
            _pool.Clear();
        }
    }
}
