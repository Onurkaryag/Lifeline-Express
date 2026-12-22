using System;

namespace IronCaravan.Collections
{
    // Circular array-backed FIFO queue. Enqueue and Dequeue run in O(1) amortized time.
    public sealed class RingQueue<T>
    {
        private T[] _buffer;
        private int _head;
        private int _tail;
        private int _count;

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

        // O(1) amortized
        public void Enqueue(T item)
        {
            if (_count == _buffer.Length)
                Grow();

            _buffer[_tail] = item;
            _tail = (_tail + 1) % _buffer.Length;
            _count++;
        }

        // O(1)
        public T Dequeue()
        {
            if (_count == 0)
                throw new InvalidOperationException("Queue is empty.");

            T item = _buffer[_head];
            _buffer[_head] = default;
            _head = (_head + 1) % _buffer.Length;
            _count--;
            return item;
        }

        // O(1) non-throwing dequeue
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

        // O(1)
        public T Peek()
        {
            if (_count == 0)
                throw new InvalidOperationException("Queue is empty.");

            return _buffer[_head];
        }

        public void Clear()
        {
            Array.Clear(_buffer, 0, _buffer.Length);
            _head = 0;
            _tail = 0;
            _count = 0;
        }

        private void Grow()
        {
            int newCapacity = _buffer.Length * 2;
            T[] newBuffer = new T[newCapacity];

            for (int i = 0; i < _count; i++)
                newBuffer[i] = _buffer[(_head + i) % _buffer.Length];

            _buffer = newBuffer;
            _head = 0;
            _tail = _count;
        }
    }
}
