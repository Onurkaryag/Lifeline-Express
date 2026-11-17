using System;

namespace IronCaravan.Collections
{
    /* =========================================================================
       2. AŞAMA (SPRINT 2) - İKİ YÖNLÜ BAĞLI LİSTE (DOUBLY LINKED LIST)
       -------------------------------------------------------------------------
       MANTIK: El ele tutuşmuş çocuklar veya kancayla bağlı tren vagonları.
       HER HALKA (NODE): Önündeki vagona (Prev) ve arkasındaki vagona (Next) bağlıdır.
       NEDEN ARRAY DEĞİL? Araya vagon sokmak veya aradan vagon sökmek O(1) anında biter!
       NEREDE KULLANILACAK: Slayt 13 - Tren vagon zinciri, araya sokma ve kopma.
       ========================================================================= */

    /// <summary>
    /// Bağlı Listenin her bir halkası (Düğüm / Node). Bir vagonu temsil eder.
    /// </summary>
    public sealed class DLNode<T>
    {
        public T Value;        // Vagonun kendi bilgisi (Adı, mesafesi vb.)
        public DLNode<T> Prev; // Ön kanca: Kendinden ÖNCEKİ vagonu gösterir
        public DLNode<T> Next; // Arka kanca: Kendinden SONRAKİ vagonu gösterir

        public DLNode(T value)
        {
            Value = value;
            Prev = null;
            Next = null;
        }
    }

    /// <summary>
    /// Slayt 13: İki Yönlü Bağlı Liste Ana Sınıfı.
    /// </summary>
    public sealed class DoublyLinkedList<T>
    {
        public DLNode<T> Head; // Trenin EN BAŞI (Lokomotif)
        public DLNode<T> Tail; // Trenin EN SONU (Son Vagon)
        public int Count;      // Tren zincirindeki toplam parça sayısı

        public bool IsEmpty => Count == 0;

        /* ---------------------------------------------------------------------
           ADDLAST (Slayt 13): Trenin en arkasına yeni bir vagon bağlar (O(1))
           --------------------------------------------------------------------- */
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
                Tail.Next = node; // Eski son vagon arkasına yeniyi bağlar
                node.Prev = Tail; // Yeni vagon da önüne eski son vagonu bağlar
                Tail = node;      // Artık en son vagon bu yeni vagon olur
            }

            Count++;
            return node;
        }

        /* ---------------------------------------------------------------------
           INSERTAFTER (Slayt 13): Belirli bir 'n' vagonunun arkasına yenisini sokar.
           [HOCA SORARSA]: "An armoured wagon slots in mid-train" burada çalışır.
           --------------------------------------------------------------------- */
        public DLNode<T> InsertAfter(DLNode<T> n, T v)
        {
            if (n == null)
                throw new ArgumentNullException(nameof(n));

            // Zaten en sondaki vagonun arkasına ekleniyorsa AddLast ile aynıdır
            if (n == Tail)
                return AddLast(v);

            var newNode = new DLNode<T>(v);
            var nextNode = n.Next;

            // Kancaları araya bağla: n <==> newNode <==> nextNode
            n.Next = newNode;
            newNode.Prev = n;

            newNode.Next = nextNode;
            if (nextNode != null)
                nextNode.Prev = newNode;

            Count++;
            return newNode;
        }

        /* ---------------------------------------------------------------------
           REMOVE (Slayt 13): Belirtilen bir vagonu zincirden söker / siler (O(1))
           [HOCA SORARSA]: Ortadaki vagonu çıkarırken diziler gibi kaydırma yapmaz!
           --------------------------------------------------------------------- */
        public void Remove(DLNode<T> n)
        {
            if (n == null) return;

            // Ön kancayı çöz ve bir sonrakine bağla
            if (n.Prev != null)
                n.Prev.Next = n.Next;
            else
                Head = n.Next; // En baştaki çıktıysa yeni baş sonraki olur

            // Arka kancayı çöz ve bir öncekine bağla
            if (n.Next != null)
                n.Next.Prev = n.Prev;
            else
                Tail = n.Prev; // En sondaki çıktıysa yeni son önceki olur

            n.Prev = null;
            n.Next = null;
            Count--;
        }

        /* ---------------------------------------------------------------------
           SPLITAFTER (Slayt 13): Haydut saldırısı / Trenin ikiye bölünmesi (Breakaway)
           'n' vagonundan sonrasını keser, kopan parçayı yeni bir liste olarak verir.
           --------------------------------------------------------------------- */
        public DoublyLinkedList<T> SplitAfter(DLNode<T> n)
        {
            if (n == null || n == Tail)
                return new DoublyLinkedList<T>(); // Kopacak bir şey yok

            var secondList = new DoublyLinkedList<T>();
            var newHeadForSecond = n.Next;

            // Kopan parçanın başı ve sonunu ayarla
            secondList.Head = newHeadForSecond;
            secondList.Tail = this.Tail;
            newHeadForSecond.Prev = null;

            // Kopan parçadaki vagonları say
            int secondCount = 0;
            for (var curr = newHeadForSecond; curr != null; curr = curr.Next)
                secondCount++;

            secondList.Count = secondCount;

            // Ana treni 'n' vagonunda bitir
            n.Next = null;
            this.Tail = n;
            this.Count -= secondCount;

            return secondList;
        }

        /* ---------------------------------------------------------------------
           CONCAT (Slayt 13): Kopan vagonlara geri yanaşınca tekrar bağlanma (Recoupling)
           İki ayrı bağlı listeyi uç uca birbirine kenetler.
           --------------------------------------------------------------------- */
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

            // Bağlanan diğer listeyi sıfırla
            other.Head = null;
            other.Tail = null;
            other.Count = 0;
        }

        /* ---------------------------------------------------------------------
           REVERSE (Slayt 13): Treni döner tabloda ters çevirme (Turntable)
           Tüm vagonların ön ve arka kancalarını birbiriyle takas eder.
           --------------------------------------------------------------------- */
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
