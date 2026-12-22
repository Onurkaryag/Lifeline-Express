using System;

namespace IronCaravan.Collections
{
    // ArrayStack tabanlı nesne havuzu (Zero-GC tekrar kullanım). Get ve Release O(1).
    public sealed class ObjectPool<T> where T : class
    {
        private readonly ArrayStack<T> _pool;
        private readonly Func<T> _createFunc;
        private readonly Action<T> _onGet;
        private readonly Action<T> _onRelease;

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

        // Havuzda hazır nesne varsa onu verir, yoksa yenisini üretir — O(1)
        public T Get()
        {
            T item = _pool.TryPop(out T pooledItem) ? pooledItem : _createFunc();
            _onGet?.Invoke(item);
            return item;
        }

        // Nesneyi yok etmek yerine havuza geri koyar — O(1)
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
