using System;

namespace IronCaravan.Collections
{
    // Fixed-capacity circular buffer (deque) used for zero-GC rewind snapshots.
    // Overwrites the oldest entry when full; PushBack and TryPopBack run in O(1).
    public sealed class RingBuffer<T>
    {
        private readonly T[] _items;
        private int _start;
        private int _end;
        private int _count;

        public int Count => _count;
        public int Capacity => _items.Length;
        public bool IsEmpty => _count == 0;

        // Default 500 slots = 10 seconds at 50 Hz FixedUpdate
        public RingBuffer(int capacity = 500)
        {
            if (capacity < 1) capacity = 500;
            _items = new T[capacity];
            _start = 0;
            _end = 0;
            _count = 0;
        }

        // O(1), zero-GC; overwrites oldest slot when at capacity
        public void PushBack(in T item)
        {
            _items[_end] = item;
            _end = (_end + 1) % _items.Length;

            if (_count == _items.Length)
                _start = (_start + 1) % _items.Length;
            else
                _count++;
        }

        // O(1), zero-GC; pops the most recent snapshot for rewind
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
