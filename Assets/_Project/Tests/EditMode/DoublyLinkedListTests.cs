using NUnit.Framework;
using IronCaravan.Collections;

namespace IronCaravan.Collections.Tests
{
    public class DoublyLinkedListTests
    {
        // 1. Sona vagon ekleme testi (O(1) AddLast)
        [Test]
        public void AddLast_IncrementsCount_And_MaintainsOrder()
        {
            var train = new DoublyLinkedList<string>();
            train.AddLast("Lokomotif");
            train.AddLast("Kargo Vagonu");
            train.AddLast("Yolcu Vagonu");

            Assert.AreEqual(3, train.Count);
            Assert.AreEqual("Lokomotif", train.Head.Value);
            Assert.AreEqual("Yolcu Vagonu", train.Tail.Value);

            // Kancaların (Prev / Next) doğru bağlandığını doğrula
            Assert.AreEqual("Kargo Vagonu", train.Head.Next.Value);
            Assert.AreEqual("Lokomotif", train.Head.Next.Prev.Value);
        }

        // 2. Araya zırhlı vagon sokma testi (Slayt 13: InsertAfter)
        [Test]
        public void InsertAfter_SlotsWagon_MidChain()
        {
            var train = new DoublyLinkedList<string>();
            var loco = train.AddLast("Lokomotif");
            var cargo = train.AddLast("Kargo Vagonu");

            // Lokomotif ile Kargo arasına "Zırhlı Vagon" ekle
            var armored = train.InsertAfter(loco, "Zırhlı Vagon");

            Assert.AreEqual(3, train.Count);
            Assert.AreEqual("Zırhlı Vagon", train.Head.Next.Value);
            Assert.AreEqual("Kargo Vagonu", armored.Next.Value);
            Assert.AreEqual(armored, cargo.Prev);
        }

        // 3. Vagon sökme testi (O(1) Remove)
        [Test]
        public void Remove_RemovesWagon_And_RehooksNeighbors()
        {
            var train = new DoublyLinkedList<string>();
            var loco = train.AddLast("Lokomotif");
            var mid = train.AddLast("Eski Vagon");
            var tail = train.AddLast("Kömür Vagonu");

            train.Remove(mid);

            Assert.AreEqual(2, train.Count);
            Assert.AreEqual(tail, loco.Next);
            Assert.AreEqual(loco, tail.Prev);
        }

        // 4. Haydutların kancayı kesmesi / Trenin ikiye bölünmesi (Slayt 13: SplitAfter)
        [Test]
        public void SplitAfter_BanditsCutCoupling_SplitsCaravanInTwo()
        {
            var train = new DoublyLinkedList<string>();
            var v1 = train.AddLast("Lokomotif");
            var v2 = train.AddLast("Vagon 1");
            var v3 = train.AddLast("Vagon 2");
            var v4 = train.AddLast("Vagon 3");

            // Vagon 1'den sonrasını kes (v2'den sonrası kopuyor)
            var brokenWagons = train.SplitAfter(v2);

            // İlk parçada Lokomotif ve Vagon 1 kalmalı (Count: 2)
            Assert.AreEqual(2, train.Count);
            Assert.AreEqual(v2, train.Tail);
            Assert.IsNull(v2.Next);

            // Kopan parçada Vagon 2 ve Vagon 3 olmalı (Count: 2)
            Assert.AreEqual(2, brokenWagons.Count);
            Assert.AreEqual("Vagon 2", brokenWagons.Head.Value);
            Assert.AreEqual("Vagon 3", brokenWagons.Tail.Value);
        }

        // 5. Kopan vagonların geri geri gelip tekrar bağlanması (Slayt 13: Concat)
        [Test]
        public void Concat_Recouples_TwoCaravans()
        {
            var frontTrain = new DoublyLinkedList<string>();
            frontTrain.AddLast("Lokomotif");
            frontTrain.AddLast("Vagon 1");

            var rearTrain = new DoublyLinkedList<string>();
            rearTrain.AddLast("Vagon 2");
            rearTrain.AddLast("Vagon 3");

            frontTrain.Concat(rearTrain);

            Assert.AreEqual(4, frontTrain.Count);
            Assert.AreEqual(0, rearTrain.Count);
            Assert.AreEqual("Vagon 3", frontTrain.Tail.Value);
            Assert.AreEqual("Vagon 2", frontTrain.Head.Next.Next.Value);
        }

        // 6. Treni döner tabloda ters çevirme (Slayt 13: Reverse)
        [Test]
        public void Reverse_Turntable_InvertsWagonOrder()
        {
            var train = new DoublyLinkedList<int>();
            train.AddLast(1);
            train.AddLast(2);
            train.AddLast(3);

            train.Reverse();

            Assert.AreEqual(3, train.Head.Value);
            Assert.AreEqual(2, train.Head.Next.Value);
            Assert.AreEqual(1, train.Tail.Value);
        }
    }
}
