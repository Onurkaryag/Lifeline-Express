using System;

namespace IronCaravan.Collections
{
    // Çift yönlü bağlı listenin tek bir düğümü (önceki ve sonraki işaretçili)
    public sealed class DLNode<T>
    {
        public T Value;
        public DLNode<T> Prev;
        public DLNode<T> Next;

        public DLNode(T value)
        {
            Value = value;
            Prev = null;
            Next = null;
        }
    }

    // Çift yönlü bağlı liste. AddLast, InsertAfter, Remove ve Concat O(1) çalışır.
    public sealed class DoublyLinkedList<T>
    {
        public DLNode<T> Head; // Listenin başı (Lokomotif)
        public DLNode<T> Tail; // Listenin sonu (Son vagon)
        public int Count;

        public bool IsEmpty => Count == 0;

        // Sona yeni düğüm ekler — O(1)
        public DLNode<T> AddLast(T v)
        {
            var node = new DLNode<T>(v);

            if (IsEmpty)
            {
                Head = node;
                Tail = node;
            }
            else
            {
                Tail.Next = node;
                node.Prev = Tail;
                Tail = node;
            }

            Count++;
            return node;
        }

        // Verilen n düğümünün hemen arkasına yeni düğüm sokar — O(1)
        public DLNode<T> InsertAfter(DLNode<T> n, T v)
        {
            if (n == null)
                throw new ArgumentNullException(nameof(n));

            if (n == Tail)
                return AddLast(v);

            var newNode = new DLNode<T>(v);
            var nextNode = n.Next;

            n.Next = newNode;
            newNode.Prev = n;
            newNode.Next = nextNode;
            if (nextNode != null)
                nextNode.Prev = newNode;

            Count++;
            return newNode;
        }

        // Düğümü komşu bağlarını güncelleyerek kaydırmadan siler — O(1)
        public void Remove(DLNode<T> n)
        {
            if (n == null) return;

            if (n.Prev != null)
                n.Prev.Next = n.Next;
            else
                Head = n.Next;

            if (n.Next != null)
                n.Next.Prev = n.Prev;
            else
                Tail = n.Prev;

            n.Prev = null;
            n.Next = null;
            Count--;
        }

        // Listeyi n düğümünden sonrasıyla ikiye böler ve kopan parçayı döndürür
        public DoublyLinkedList<T> SplitAfter(DLNode<T> n)
        {
            if (n == null || n == Tail)
                return new DoublyLinkedList<T>();

            var secondList = new DoublyLinkedList<T>();
            var newHeadForSecond = n.Next;

            secondList.Head = newHeadForSecond;
            secondList.Tail = this.Tail;
            newHeadForSecond.Prev = null;

            int secondCount = 0;
            for (var curr = newHeadForSecond; curr != null; curr = curr.Next)
                secondCount++;

            secondList.Count = secondCount;

            n.Next = null;
            this.Tail = n;
            this.Count -= secondCount;

            return secondList;
        }

        // Başka bir listeyi bu listenin sonuna tek seferde bağlar — O(1)
        public void Concat(DoublyLinkedList<T> other)
        {
            if (other == null || other.IsEmpty) return;

            if (this.IsEmpty)
            {
                this.Head = other.Head;
                this.Tail = other.Tail;
                this.Count = other.Count;
            }
            else
            {
                this.Tail.Next = other.Head;
                other.Head.Prev = this.Tail;
                this.Tail = other.Tail;
                this.Count += other.Count;
            }

            other.Head = null;
            other.Tail = null;
            other.Count = 0;
        }

        // Tüm Prev/Next bağlarını takas ederek listeyi yerinde ters çevirir — O(n)
        public void Reverse()
        {
            if (Count <= 1) return;

            var current = Head;
            DLNode<T> temp = null;

            while (current != null)
            {
                temp = current.Prev;
                current.Prev = current.Next;
                current.Next = temp;
                current = current.Prev;
            }

            temp = Head;
            Head = Tail;
            Tail = temp;
        }

        public void Clear()
        {
            Head = null;
            Tail = null;
            Count = 0;
        }
    }
}
