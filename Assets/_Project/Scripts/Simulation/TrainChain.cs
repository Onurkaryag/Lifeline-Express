using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /* =========================================================================
       2. AŞAMA (SPRINT 2) - TREN ZİNCİRİ SİMÜLASYONU (TRAIN CHAIN)
       -------------------------------------------------------------------------
       MANTIK: Saf C# sınıfıdır (Unity kütüphanelerine bağımlı değildir).
       GÖREVİ: DoublyLinkedList veri yapısını tren kervanı kurallarıyla yönetir.
       NEREDE KULLANILACAK: Slayt 6 & Slayt 13 - Lokomotif ve vagon takibi.
       ========================================================================= */
    public sealed class TrainChain
    {
        private readonly DoublyLinkedList<WagonState> _chain; // Bağlı listemiz
        private readonly float _spacing;                      // Vagonlar arası boşluk mesafesi (metre)

        public DoublyLinkedList<WagonState> Chain => _chain;
        public int WagonCount => _chain.Count;
        public float Spacing => _spacing;

        // [HOCA DEĞİŞTİR DERSE]: Vagonlar arası mesafeyi buradan değiştirebilirsin (varsayılan 4 metre)
        public TrainChain(float spacing = 4.0f)
        {
            _chain = new DoublyLinkedList<WagonState>();
            _spacing = spacing;

            // Lokomotif trenin EN BAŞIDIR (Head)
            _chain.AddLast(new WagonState("Black Devotion", 0f, 0f));
        }

        /* ---------------------------------------------------------------------
           ATTACHWAGON: Trenin en arkasına yeni kargo vagonu takar (AddLast)
           --------------------------------------------------------------------- */
        public DLNode<WagonState> AttachWagon(string wagonName)
        {
            float lastDistance = _chain.Tail != null ? _chain.Tail.Value.Distance - _spacing : 0f;
            return _chain.AddLast(new WagonState(wagonName, lastDistance));
        }

        /* ---------------------------------------------------------------------
           INSERTARMOREDINMIDDLE (Slayt 13):
           Zırhlı vagonu kargo vagonlarının TAM ORTASINA sokar (InsertAfter).
           --------------------------------------------------------------------- */
        public (DLNode<WagonState> Node, int InsertIndex) InsertArmoredInMiddle(string wagonName = "Zırhlı Vagon")
        {
            if (_chain.Head == null) return (null, -1);

            int wagonCountBehindHead = _chain.Count - 1; // Lokomotif hariç vagon sayısı

            // Arkada 0 veya 1 vagon varsa doğrudan arkasına tak
            if (wagonCountBehindHead <= 1)
            {
                var n = AttachWagon(wagonName);
                return (n, _chain.Count - 2);
            }

            // Kargo vagonlarının tam ortasını bul (Örn: 4 vagon varsa 2.'nin arkasına)
            int targetWagonIndex = wagonCountBehindHead / 2;
            var current = _chain.Head;
            for (int i = 0; i < targetWagonIndex && current.Next != null; i++)
            {
                current = current.Next;
            }

            // Tam iki kargo vagonunun kancasını açıp araya zırhlıyı bağla
            var newNode = _chain.InsertAfter(current, new WagonState(wagonName, current.Value.Distance - _spacing));
            return (newNode, targetWagonIndex);
        }

        /* ---------------------------------------------------------------------
           REMOVEWAGON (Slayt 13): Belirtilen bir vagonu zincirden söker / siler
           --------------------------------------------------------------------- */
        public bool RemoveWagon(DLNode<WagonState> node)
        {
            // Lokomotif (Head) silinemez!
            if (node == null || node == _chain.Head) return false;

            _chain.Remove(node);
            return true;
        }

        /* ---------------------------------------------------------------------
           SPLITCARAVAN (Slayt 13): Haydut saldırısı - Treni ikiye böler (SplitAfter)
           --------------------------------------------------------------------- */
        public DoublyLinkedList<WagonState> SplitCaravan()
        {
            if (_chain.Count <= 1) return null;

            int splitIndex = _chain.Count > 3 ? _chain.Count / 2 : 1;
            var current = _chain.Head;
            for (int i = 0; i < splitIndex && current.Next != null; i++)
            {
                current = current.Next;
            }

            return _chain.SplitAfter(current);
        }

        /* ---------------------------------------------------------------------
           RECOUPLE (Slayt 13): Geri manevrayla kopan vagonlara tekrar kenetlenme (Concat)
           --------------------------------------------------------------------- */
        public void Recouple(DoublyLinkedList<WagonState> detachedChain)
        {
            if (detachedChain == null || detachedChain.IsEmpty) return;
            _chain.Concat(detachedChain);
        }

        /* ---------------------------------------------------------------------
           AUTOARRANGE (Slayt 17 & 21 - Manevra Garı Otomatik Düzenleme):
           Kendi DoublyLinkedList'imiz üzerinde KOPYALAMA YAPMADAN doğrudan
           kancaları yeniden bağlayarak (MergeSortLinkedList) vagonları dizer!
           Sıralama düzeni: 1) Zırhlı Vagon -> 2) Yolcu Vagonu -> 3) Kargo Vagonu
           --------------------------------------------------------------------- */
        public void AutoArrange()
        {
            // Sadece lokomotif veya tek vagon varsa düzenlemeye gerek yok
            if (_chain.Count <= 2 || _chain.Head == null) return;

            // Lokomotifi (Head) sabit tut, arkasındaki vagonları geçici olarak ayır
            var wagonsOnly = _chain.SplitAfter(_chain.Head);

            // Slayt 17: Diziye kopyalamadan bağlı liste üzerinde MergeSort!
            CustomSorts.MergeSortLinkedList(wagonsOnly, CompareWagonType);

            // Düzenlenen vagonları lokomotifin arkasına tekrar kenetle
            _chain.Concat(wagonsOnly);
        }

        private static int CompareWagonType(WagonState a, WagonState b)
        {
            return GetWagonOrderRank(a.Name).CompareTo(GetWagonOrderRank(b.Name));
        }

        // [HOCA DEĞİŞTİR DERSE]: Auto-Arrange vagon öncelik sırasını buradan değiştirebilirsin
        private static int GetWagonOrderRank(string name)
        {
            if (name != null && name.Contains("Zırhlı")) return 1;
            if (name != null && name.Contains("Yolcu"))  return 2;
            return 3; // Kargo vagonları
        }

        /* ---------------------------------------------------------------------
           UPDATEDISTANCES (Slayt 13 Takip Döngüsü):
           Her vagonun önündeki vagonu aradaki mesafeyi koruyarak takip etmesini sağlar.
           --------------------------------------------------------------------- */
        public void UpdateDistances(float locomotiveDistance)
        {
            if (_chain.Head == null) return;

            // Lokomotifin mesafesini güncelle
            var headVal = _chain.Head.Value;
            headVal.Distance = locomotiveDistance;
            _chain.Head.Value = headVal;

            // [HOCA SORARSA]: Slayt 13'teki birebir takip döngüsü:
            // "n.Value.Distance = n.Prev.Value.Distance - spacing;"
            for (var n = _chain.Head.Next; n != null; n = n.Next)
            {
                var val = n.Value;
                val.Distance = n.Prev.Value.Distance - _spacing; // Önündekinden 4 metre geride dur
                n.Value = val;
            }
        }
    }
}
