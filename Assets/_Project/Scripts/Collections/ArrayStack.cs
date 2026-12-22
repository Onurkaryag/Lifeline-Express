using System;

namespace IronCaravan.Collections
{
    // Dynamic array-backed LIFO stack. Push/Pop/Peek run in O(1) amortized time.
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

        // O(1) amortized
        public void Push(T item)
        {
            if (_count == _items.Length)
                Grow();

            _items[_count] = item;
            _count++;
        }

        // O(1)
        public T Pop()
        {
            if (_count == 0)
                throw new InvalidOperationException("Stack is empty.");

            _count--;
            T item = _items[_count];
            _items[_count] = default; // Clear reference for GC
            return item;
        }

        // O(1) non-throwing pop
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

        // O(1)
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

        private void Grow()
        {
            int newCapacity = _items.Length * 2;
            T[] newArray = new T[newCapacity];
            Array.Copy(_items, newArray, _count);
            _items = newArray;
        }
    }
}
