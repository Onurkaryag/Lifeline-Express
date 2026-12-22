using System;
using System.Collections.Generic;

namespace IronCaravan.Collections
{
    // Öncelik güncelleme (decrease-key) destekli ikili Min-Heap.
    // Oyunda kullanıldığı yerler: [M] Harita Dijkstra En Hızlı Rota (RoutePlanner),
    // Zamanlanmış Haydut/Fırtına Olayları ve VIP Yolcu Önceliği (EventScheduler).
    public sealed class MinHeap<TItem, TPriority> where TPriority : IComparable<TPriority>
    {
        private struct Entry
        {
            public TItem Item;
            public TPriority Priority;
            public long Sequence; // Eşit öncelikli iki öğede önce geleni öne alır (FIFO)
        }

        private Entry[] _heap;
        private int _count;
        private long _nextSequence;
        private readonly Dictionary<TItem, int> _indexMap; // Öğenin yığındaki yerini O(1) bulmak için

        public int Count => _count;
        public bool IsEmpty => _count == 0;

        public MinHeap(int initialCapacity = 32)
        {
            if (initialCapacity < 4) initialCapacity = 16;
            _heap = new Entry[initialCapacity];
            _indexMap = new Dictionary<TItem, int>(initialCapacity);
            _count = 0;
            _nextSequence = 0;
        }

        // Yeni şehir/olay/VIP yolcuyu önceliğiyle kuyruğa ekler — O(log n)
        public void Push(TItem item, TPriority priority)
        {
            if (_count == _heap.Length)
                Grow();

            int idx = _count++;
            _heap[idx] = new Entry
            {
                Item = item,
                Priority = priority,
                Sequence = _nextSequence++
            };
            _indexMap[item] = idx;
            SiftUp(idx);
        }

        // En küçük öncelikli (en yakın şehir / en erken olay / en yüksek VIP) öğeyi çeker — O(log n)
        public TItem Pop()
        {
            if (_count == 0)
                throw new InvalidOperationException("MinHeap is empty.");

            TItem minItem = _heap[0].Item;
            _indexMap.Remove(minItem);

            _count--;
            if (_count > 0)
            {
                _heap[0] = _heap[_count];
                _indexMap[_heap[0].Item] = 0;
                SiftDown(0);
            }
            _heap[_count] = default;

            return minItem;
        }

        public bool TryPeek(out TItem item, out TPriority priority)
        {
            if (_count == 0)
            {
                item = default;
                priority = default;
                return false;
            }
            item = _heap[0].Item;
            priority = _heap[0].Priority;
            return true;
        }

        // Dijkstra daha kısa yol bulduğunda şehrin mesafe önceliğini anında düşürür (decrease-key) — O(log n)
        public bool TryUpdatePriority(TItem item, TPriority newPriority)
        {
            if (!_indexMap.TryGetValue(item, out int idx))
                return false;

            TPriority oldPriority = _heap[idx].Priority;
            _heap[idx].Priority = newPriority;

            if (newPriority.CompareTo(oldPriority) < 0)
                SiftUp(idx);
            else
                SiftDown(idx);

            return true;
        }

        public void Clear()
        {
            Array.Clear(_heap, 0, _count);
            _indexMap.Clear();
            _count = 0;
            _nextSequence = 0;
        }

        private void SiftUp(int idx)
        {
            while (idx > 0)
            {
                int parent = (idx - 1) / 2;
                if (IsHigherPriority(_heap[idx], _heap[parent]))
                {
                    Swap(idx, parent);
                    idx = parent;
                }
                else break;
            }
        }

        private void SiftDown(int idx)
        {
            while (true)
            {
                int left = idx * 2 + 1;
                int right = left + 1;
                int smallest = idx;

                if (left < _count && IsHigherPriority(_heap[left], _heap[smallest]))
                    smallest = left;
                if (right < _count && IsHigherPriority(_heap[right], _heap[smallest]))
                    smallest = right;

                if (smallest == idx) break;
                Swap(idx, smallest);
                idx = smallest;
            }
        }

        private static bool IsHigherPriority(in Entry a, in Entry b)
        {
            int cmp = a.Priority.CompareTo(b.Priority);
            if (cmp != 0) return cmp < 0;
            return a.Sequence < b.Sequence;
        }

        private void Swap(int a, int b)
        {
            Entry temp = _heap[a];
            _heap[a] = _heap[b];
            _heap[b] = temp;
            _indexMap[_heap[a].Item] = a;
            _indexMap[_heap[b].Item] = b;
        }

        private void Grow()
        {
            Entry[] next = new Entry[_heap.Length * 2];
            Array.Copy(_heap, next, _count);
            _heap = next;
        }
    }
}
