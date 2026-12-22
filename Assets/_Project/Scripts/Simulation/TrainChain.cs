using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // DoublyLinkedList kullanarak vagon sırasını ve takip mesafelerini yöneten saf C# tren simülasyonu.
    // Oyun karşılığı: [1] Kargo, [2] Yolcu, [3] Zırhlı ekleme, [4/5] sökme, [X] koparma, [S] bağlanma, [C] dizme.
    public sealed class TrainChain
    {
        private readonly DoublyLinkedList<WagonState> _chain;
        private readonly float _spacing; // Vagonlar arası takip mesafesi (metre; varsayılan 4m)

        public DoublyLinkedList<WagonState> Chain => _chain;
        public int WagonCount => _chain.Count;
        public float Spacing => _spacing;

        public TrainChain(float spacing = 4.0f)
        {
            _chain = new DoublyLinkedList<WagonState>();
            _spacing = spacing;
            _chain.AddLast(new WagonState("Black Devotion", 0f, 0f));
        }

        // [1] Kargo veya [2] Yolcu vagonunu trenin en arkasına ekler — O(1)
        public DLNode<WagonState> AttachWagon(string wagonName)
        {
            float lastDistance = _chain.Tail != null ? _chain.Tail.Value.Distance - _spacing : 0f;
            return _chain.AddLast(new WagonState(wagonName, lastDistance));
        }

        // [3] Zırhlı vagonu kargo/yolcu vagonlarının tam ortasına InsertAfter ile sokar — O(1) ekleme
        public (DLNode<WagonState> Node, int InsertIndex) InsertArmoredInMiddle(string wagonName = "Zırhlı Vagon")
        {
            if (_chain.Head == null) return (null, -1);

            int wagonCountBehindHead = _chain.Count - 1;
            if (wagonCountBehindHead <= 1)
            {
                var n = AttachWagon(wagonName);
                return (n, _chain.Count - 2);
            }

            int targetWagonIndex = wagonCountBehindHead / 2;
            var current = _chain.Head;
            for (int i = 0; i < targetWagonIndex && current.Next != null; i++)
                current = current.Next;

            var newNode = _chain.InsertAfter(current, new WagonState(wagonName, current.Value.Distance - _spacing));
            return (newNode, targetWagonIndex);
        }

        // Vagonu zincirden çıkarır (lokomotif silinemez) — O(1)
        public bool RemoveWagon(DLNode<WagonState> node)
        {
            if (node == null || node == _chain.Head) return false;

            _chain.Remove(node);
            return true;
        }

        // Arka vagonları SplitAfter ile ayırıp yeni bir liste olarak döndürür
        public DoublyLinkedList<WagonState> SplitCaravan()
        {
            if (_chain.Count <= 1) return null;

            int splitIndex = _chain.Count > 3 ? _chain.Count / 2 : 1;
            var current = _chain.Head;
            for (int i = 0; i < splitIndex && current.Next != null; i++)
                current = current.Next;

            return _chain.SplitAfter(current);
        }

        // Kopan vagon zincirini sona tekrar kenetler — O(1)
        public void Recouple(DoublyLinkedList<WagonState> detachedChain)
        {
            if (detachedChain == null || detachedChain.IsEmpty) return;
            _chain.Concat(detachedChain);
        }

        // Vagonları diziye kopyalamadan bağlı liste MergeSort ile dizer (Zırhlı -> Yolcu -> Kargo)
        public void AutoArrange()
        {
            if (_chain.Count <= 2 || _chain.Head == null) return;

            var wagonsOnly = _chain.SplitAfter(_chain.Head);
            CustomSorts.MergeSortLinkedList(wagonsOnly, CompareWagonType);
            _chain.Concat(wagonsOnly);
        }

        private static int CompareWagonType(WagonState a, WagonState b)
        {
            return GetWagonOrderRank(a.Name).CompareTo(GetWagonOrderRank(b.Name));
        }

        // [C] Auto-Arrange sıralama önceliği (1: en önde, 3: en arkada; sıra buradan değiştirilebilir)
        private static int GetWagonOrderRank(string name)
        {
            if (name != null && name.Contains("Zırhlı")) return 1;
            if (name != null && name.Contains("Yolcu"))  return 2;
            return 3;
        }

        // Her vagonun mesafesini önündeki vagondan spacing (4m) geride olacak şekilde günceller
        public void UpdateDistances(float locomotiveDistance)
        {
            if (_chain.Head == null) return;

            var headVal = _chain.Head.Value;
            headVal.Distance = locomotiveDistance;
            _chain.Head.Value = headVal;

            for (var n = _chain.Head.Next; n != null; n = n.Next)
            {
                var val = n.Value;
                val.Distance = n.Prev.Value.Distance - _spacing;
                n.Value = val;
            }
        }
    }
}
