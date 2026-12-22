using System;

namespace IronCaravan.Collections
{
    // Tren zincirindeki tek bir vagon halkası (önündeki ve arkasındaki vagona kancalı).
    public sealed class DLNode<T>
    {
        public T Value;
        public DLNode<T> Prev; // Ön kanca (öndeki vagon)
        public DLNode<T> Next; // Arka kanca (arkadaki vagon)

        public DLNode(T value)
        {
            Value = value;
            Prev = null;
            Next = null;
        }
    }

    // Çift yönlü bağlı liste.
    // Oyunda kullanıldığı yer: Tren ve Vagon Zinciri (TrainChain) — ekleme, araya sokma, kopma ve tekrar bağlama.
    public sealed class DoublyLinkedList<T>
    {
        public DLNode<T> Head; // Trenin en başı (Lokomotif)
        public DLNode<T> Tail; // Trenin en arkası (Son vagon)
        public int Count;

        public bool IsEmpty => Count == 0;

        // [1] Kargo veya [2] Yolcu vagonunu trenin en arkasına bağlar — O(1)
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

        // [3] Zırhlı vagonu trenin ortasındaki bir vagonun hemen arkasına sokar — O(1)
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

        // [4] Sondaki vagonu veya [5] aradaki Zırhlı vagonu kaydırma yapmadan zincirden söker — O(1)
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

        // [X] Fırtınada yük bırakma veya haydut saldırısında treni n vagonundan ikiye böler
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

        // [S] ile geri yanaşınca kopan vagon zincirini tek seferde tekrar bağlar — O(1)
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

        // Döner tablada vagon sırasını yerinde ters çevirir — O(n)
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
