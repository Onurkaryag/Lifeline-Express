using System;

namespace IronCaravan.Collections
{
    /* =========================================================================
       5. AŞAMA (SPRINT 5) - 4 ÖZEL SIRALAMA ALGORİTMASI (CUSTOM SORTS)
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 7 (List.Sort, Array.Sort, OrderBy YASAK)
                        ve Slayt 17 ("The right algorithm for every sort").
       İÇERİK (4 ALGORİTMA):
         1) InsertionSort        -> Envantere tek tek mal eklerken O(n)
         2) MergeSort            -> Pazar tablosu için Kararlı (Stable) O(n log n)
         3) HybridQuickSort      -> 10.000+ satırlık liderlik tablosu için O(n log n)
         4) MergeSortLinkedList  -> Vagon Auto-Arrange: kopyalama yok, kancaları bağlar!
       ========================================================================= */
    public static class CustomSorts
    {
        // [HOCA DEĞİŞTİR DERSE]: HybridQuickSort'un InsertionSort'a geçtiği eşik boyutu (varsayılan 16)
        private const int QuickSortInsertionThreshold = 16;

        /* ---------------------------------------------------------------------
           1. INSERTION SORT (Eklemeli Sıralama) - Slayt 17
           NEREDE: Envantere tek tek eşya eklerken.
           NEDEN:  Zaten neredeyse sıralı dizide O(n) hızında çalışır!
           --------------------------------------------------------------------- */
        public static void InsertionSort<T>(T[] array, int count, Comparison<T> compare)
        {
            InsertionSortRange(array, 0, count - 1, compare);
        }

        private static void InsertionSortRange<T>(T[] array, int left, int right, Comparison<T> compare)
        {
            for (int i = left + 1; i <= right; i++)
            {
                T key = array[i];
                int j = i - 1;

                // key'den büyük olan elemanları bir sağa kaydır
                while (j >= left && compare(array[j], key) > 0)
                {
                    array[j + 1] = array[j];
                    j--;
                }

                array[j + 1] = key;
            }
        }

        /* ---------------------------------------------------------------------
           2. MERGE SORT (Birleştirmeli Sıralama - KARARLI / STABLE) - Slayt 17
           NEREDE: Çok sütunlu Pazar Tablosu (Fiyat, Ağırlık, Nadirlik).
           NEDEN:  "Stable" olduğu için eşit değerli satırların önceki sırasını korur!
           HIZ:    Her durumda garantili O(n log n).
           --------------------------------------------------------------------- */
        public static void MergeSort<T>(T[] array, int count, Comparison<T> compare)
        {
            if (count <= 1) return;

            T[] buffer = new T[count];
            MergeSortRecursive(array, buffer, 0, count - 1, compare);
        }

        private static void MergeSortRecursive<T>(T[] array, T[] buffer, int left, int right, Comparison<T> compare)
        {
            if (left >= right) return;

            int mid = left + (right - left) / 2;
            MergeSortRecursive(array, buffer, left, mid, compare);
            MergeSortRecursive(array, buffer, mid + 1, right, compare);
            Merge(array, buffer, left, mid, right, compare);
        }

        private static void Merge<T>(T[] array, T[] buffer, int left, int mid, int right, Comparison<T> compare)
        {
            int i = left;
            int j = mid + 1;
            int k = left;

            while (i <= mid && j <= right)
            {
                // "<= 0" olması Kararlılık (Stability) garantisidir: eşitse soldaki önce gelir!
                if (compare(array[i], array[j]) <= 0)
                    buffer[k++] = array[i++];
                else
                    buffer[k++] = array[j++];
            }

            while (i <= mid) buffer[k++] = array[i++];
            while (j <= right) buffer[k++] = array[j++];

            for (int idx = left; idx <= right; idx++)
                array[idx] = buffer[idx];
        }

        /* ---------------------------------------------------------------------
           3. HYBRID QUICK SORT (Melez Hızlı Sıralama) - Slayt 17
           NEREDE: 10.000+ satırlık liderlik tablosu ve Auto-Load sıralaması.
           NEDEN:  Yerinde (in-place) çalışır, ekstra dizi harcamaz, ortalama O(n log n).
                   Küçük parçalarda (<= 16) InsertionSort'a geçerek daha da hızlanır.
           --------------------------------------------------------------------- */
        public static void HybridQuickSort<T>(T[] array, int count, Comparison<T> compare)
        {
            if (count <= 1) return;
            QuickSortRecursive(array, 0, count - 1, compare);
        }

        private static void QuickSortRecursive<T>(T[] array, int left, int right, Comparison<T> compare)
        {
            while (right - left + 1 > QuickSortInsertionThreshold)
            {
                int pivotIndex = Partition(array, left, right, compare);

                // Küçük parçayı özyinelemeli çağır, büyük parçada döngüyle devam et (Stack taşmasını önler)
                if (pivotIndex - left < right - pivotIndex)
                {
                    QuickSortRecursive(array, left, pivotIndex - 1, compare);
                    left = pivotIndex + 1;
                }
                else
                {
                    QuickSortRecursive(array, pivotIndex + 1, right, compare);
                    right = pivotIndex - 1;
                }
            }

            // Kalan küçük parçayı InsertionSort ile temizle
            if (left < right)
            {
                InsertionSortRange(array, left, right, compare);
            }
        }

        private static int Partition<T>(T[] array, int left, int right, Comparison<T> compare)
        {
            // Üçün ortancası (Median-of-three) pivot seçimi: sıralı dizide bile O(n^2) olmasını önler
            int mid = left + (right - left) / 2;
            if (compare(array[mid], array[left]) < 0) Swap(array, left, mid);
            if (compare(array[right], array[left]) < 0) Swap(array, left, right);
            if (compare(array[mid], array[right]) < 0) Swap(array, mid, right);

            T pivot = array[right];
            int i = left - 1;

            for (int j = left; j < right; j++)
            {
                if (compare(array[j], pivot) <= 0)
                {
                    i++;
                    Swap(array, i, j);
                }
            }

            Swap(array, i + 1, right);
            return i + 1;
        }

        private static void Swap<T>(T[] array, int a, int b)
        {
            T temp = array[a];
            array[a] = array[b];
            array[b] = temp;
        }

        /* ---------------------------------------------------------------------
           4. LINKED LIST MERGE SORT (Bağlı Liste Üzerinde Merge Sort) - Slayt 17
           NEREDE: Manevra Garı "Auto-Arrange" (Vagonları otomatik dizme).
           NEDEN:  Diziye kopyalama YAPMAZ; doğrudan Prev ve Next kancalarını
                   yeniden bağlayarak O(n log n) hızında sıralar!
           --------------------------------------------------------------------- */
        public static void MergeSortLinkedList<T>(DoublyLinkedList<T> list, Comparison<T> compare)
        {
            if (list == null || list.Count <= 1) return;

            list.Head = SortNodes(list.Head, compare);

            // Tail işaretçisini ve Head.Prev bağlantısını yeniden kur
            list.Head.Prev = null;
            var curr = list.Head;
            while (curr.Next != null)
            {
                curr = curr.Next;
            }
            list.Tail = curr;
        }

        private static DLNode<T> SortNodes<T>(DLNode<T> head, Comparison<T> compare)
        {
            if (head == null || head.Next == null) return head;

            // Listeyi ortadan ikiye böl (Tavşan-Kaplumbağa yöntemi)
            DLNode<T> secondHalf = SplitMiddle(head);

            DLNode<T> left = SortNodes(head, compare);
            DLNode<T> right = SortNodes(secondHalf, compare);

            return MergeNodes(left, right, compare);
        }

        private static DLNode<T> SplitMiddle<T>(DLNode<T> head)
        {
            DLNode<T> slow = head;
            DLNode<T> fast = head;

            while (fast.Next != null && fast.Next.Next != null)
            {
                slow = slow.Next;
                fast = fast.Next.Next;
            }

            DLNode<T> middle = slow.Next;
            slow.Next = null;
            if (middle != null) middle.Prev = null;
            return middle;
        }

        private static DLNode<T> MergeNodes<T>(DLNode<T> a, DLNode<T> b, Comparison<T> compare)
        {
            if (a == null) return b;
            if (b == null) return a;

            DLNode<T> resultHead;

            if (compare(a.Value, b.Value) <= 0)
            {
                resultHead = a;
                a = a.Next;
            }
            else
            {
                resultHead = b;
                b = b.Next;
            }

            resultHead.Prev = null;
            DLNode<T> tail = resultHead;

            while (a != null && b != null)
            {
                if (compare(a.Value, b.Value) <= 0)
                {
                    tail.Next = a;
                    a.Prev = tail;
                    tail = a;
                    a = a.Next;
                }
                else
                {
                    tail.Next = b;
                    b.Prev = tail;
                    tail = b;
                    b = b.Next;
                }
            }

            DLNode<T> remaining = a ?? b;
            tail.Next = remaining;
            if (remaining != null) remaining.Prev = tail;

            return resultHead;
        }
    }
}
