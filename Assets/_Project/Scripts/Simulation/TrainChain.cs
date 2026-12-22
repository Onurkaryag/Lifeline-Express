using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // Pure C# train simulation managing wagon order and following distances via DoublyLinkedList.
    public sealed class TrainChain
    {
        private readonly DoublyLinkedList<WagonState> _chain;
        private readonly float _spacing;

        public DoublyLinkedList<WagonState> Chain => _chain;
        public int WagonCount => _chain.Count;
        public float Spacing => _spacing;

        public TrainChain(float spacing = 4.0f)
        {
            _chain = new DoublyLinkedList<WagonState>();
            _spacing = spacing;
            _chain.AddLast(new WagonState("Black Devotion", 0f, 0f));
        }

        // O(1) append to tail
        public DLNode<WagonState> AttachWagon(string wagonName)
        {
            float lastDistance = _chain.Tail != null ? _chain.Tail.Value.Distance - _spacing : 0f;
            return _chain.AddLast(new WagonState(wagonName, lastDistance));
        }

        // Inserts an armored wagon into the middle of the caravan using O(1) InsertAfter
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

        // O(1) removal; locomotive (Head) cannot be removed
        public bool RemoveWagon(DLNode<WagonState> node)
        {
            if (node == null || node == _chain.Head) return false;

            _chain.Remove(node);
            return true;
        }

        // Detaches the rear half of the train and returns it as a separate list
        public DoublyLinkedList<WagonState> SplitCaravan()
        {
            if (_chain.Count <= 1) return null;

            int splitIndex = _chain.Count > 3 ? _chain.Count / 2 : 1;
            var current = _chain.Head;
            for (int i = 0; i < splitIndex && current.Next != null; i++)
                current = current.Next;

            return _chain.SplitAfter(current);
        }

        // O(1) recoupling of a detached chain onto the rear
        public void Recouple(DoublyLinkedList<WagonState> detachedChain)
        {
            if (detachedChain == null || detachedChain.IsEmpty) return;
            _chain.Concat(detachedChain);
        }

        // Sorts wagons in-place (Armored -> Passenger -> Cargo) by relinking nodes without copying to an array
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

        private static int GetWagonOrderRank(string name)
        {
            if (name != null && name.Contains("Zırhlı")) return 1;
            if (name != null && name.Contains("Yolcu"))  return 2;
            return 3;
        }

        // Updates each wagon's track distance relative to the wagon ahead of it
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
