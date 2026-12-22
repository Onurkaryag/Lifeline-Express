using System;

namespace IronCaravan.Collections
{
    // Hazır List.Sort / Array.Sort / LINQ yerine sıfırdan yazılan 4 özel sıralama algoritması.
    // Oyunda kullanıldığı yerler: [P] Pazar Tablosu (MergeSort), Envanter Ekleme (InsertionSort),
    // [G] Otomatik Yükleme & Liderlik Tablosu (HybridQuickSort) ve [C] Vagon Dizme (MergeSortLinkedList).
    public static class CustomSorts
    {
        // HybridQuickSort'un küçük parçalarda InsertionSort'a geçtiği eşik boyutu (varsayılan 16)
        private const int QuickSortInsertionThreshold = 16;

        // 1) Insertion Sort: [P] Pazarda yeni mal alınca neredeyse sıralı olan envanteri O(n) hızda sıralar.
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

                while (j >= left && compare(array[j], key) > 0)
                {
                    array[j + 1] = array[j];
                    j--;
                }

                array[j + 1] = key;
            }
        }

        // 2) Stable Merge Sort: [P] Pazar ekranında Fiyat / Ağırlık / Nadirlik butonları bunu çağırır.
        // Kararlı (stable) olduğu için eşit fiyatlı malların önceki sırası bozulmaz — her durumda O(n log n).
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
                // <= 0 şartı eşit değerlerde soldakini öne alarak kararlılığı (stability) sağlar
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

        // 3) Hybrid Quick Sort: [G] Auto-Load (kâr/ton sıralaması) ve 10.000+ satırlık büyük listeler için.
        // Yerinde (in-place) çalışır, küçük parçalarda (<= 16) InsertionSort'a geçer — ortalama O(n log n).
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

                // Küçük parçayı özyinelemeli çağırarak çağrı yığını derinliğini O(log n) tutar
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

            if (left < right)
                InsertionSortRange(array, left, right, compare);
        }

        private static int Partition<T>(T[] array, int left, int right, Comparison<T> compare)
        {
            // Üçün ortancası (median-of-three) pivot seçimi sıralı dizide O(n^2) olmasını önler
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

        // 4) Bağlı Liste Merge Sort: [C] tuşuyla vagonları (TrainChain.AutoArrange) otomatik dizer.
        // Diziye kopyalama yapmaz; doğrudan vagonların Prev/Next kancalarını yeniden bağlar — O(n log n).
        public static void MergeSortLinkedList<T>(DoublyLinkedList<T> list, Comparison<T> compare)
        {
            if (list == null || list.Count <= 1) return;

            list.Head = SortNodes(list.Head, compare);

            list.Head.Prev = null;
            var curr = list.Head;
            while (curr.Next != null)
                curr = curr.Next;
            list.Tail = curr;
        }

        private static DLNode<T> SortNodes<T>(DLNode<T> head, Comparison<T> compare)
        {
            if (head == null || head.Next == null) return head;

            DLNode<T> secondHalf = SplitMiddle(head);
            DLNode<T> left = SortNodes(head, compare);
            DLNode<T> right = SortNodes(secondHalf, compare);

            return MergeNodes(left, right, compare);
        }

        // Yavaş/hızlı iki işaretçiyle listeyi tam ortadan ikiye böler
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
