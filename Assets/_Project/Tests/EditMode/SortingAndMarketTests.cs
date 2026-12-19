using System;
using NUnit.Framework;
using IronCaravan.Collections;
using IronCaravan.Simulation;

namespace IronCaravan.Collections.Tests
{
    public class SortingAndMarketTests
    {
        // 1. Slayt 17: InsertionSort testi (neredeyse sıralı envanter)
        [Test]
        public void InsertionSort_SortsArrayCorrectly()
        {
            int[] data = { 10, 20, 30, 25, 40, 5 };
            CustomSorts.InsertionSort(data, data.Length, (a, b) => a.CompareTo(b));

            Assert.That(data, Is.EqualTo(new[] { 5, 10, 20, 25, 30, 40 }));
        }

        // 2. Slayt 17: MergeSort KARARLILIK (Stability) testi -> Eşit değerlerin önceki sırası korunmalı!
        [Test]
        public void MergeSort_IsStable_PreservesPreviousOrderOnTies()
        {
            var items = new[]
            {
                new MarketGood("Tuz",    GoodCategory.Gida,  20, 3, 2),
                new MarketGood("Kömür",  GoodCategory.Maden, 20, 4, 1),
                new MarketGood("Buğday", GoodCategory.Gida,  15, 4, 1),
                new MarketGood("Baharat",GoodCategory.Gida,  20, 2, 3)
            };

            // Fiyata göre sırala: 20 altınlık 3 ürünün sırası Tuz -> Kömür -> Baharat olarak KALMALI!
            CustomSorts.MergeSort(items, items.Length, (a, b) => a.Price.CompareTo(b.Price));

            Assert.AreEqual("Buğday",  items[0].Name);
            Assert.AreEqual("Tuz",     items[1].Name);
            Assert.AreEqual("Kömür",   items[2].Name);
            Assert.AreEqual("Baharat", items[3].Name);
        }

        // 3. Slayt 17: HybridQuickSort 10.000 satırlık liderlik tablosu testi
        [Test]
        public void HybridQuickSort_Sorts10000Rows_InPlace()
        {
            const int count = 10000;
            int[] scores = new int[count];
            var rng = new Random(42);
            for (int i = 0; i < count; i++)
                scores[i] = rng.Next(0, 100000);

            CustomSorts.HybridQuickSort(scores, count, (a, b) => a.CompareTo(b));

            for (int i = 1; i < count; i++)
            {
                Assert.LessOrEqual(scores[i - 1], scores[i]);
            }
        }

        // 4. Slayt 17: Linked List Merge Sort -> Kopyalamadan Prev/Next kancalarını sıralamalı!
        [Test]
        public void MergeSortLinkedList_RelinksNodes_AndPreservesPrevNextLinks()
        {
            var list = new DoublyLinkedList<int>();
            list.AddLast(50);
            list.AddLast(10);
            list.AddLast(40);
            list.AddLast(20);
            list.AddLast(30);

            CustomSorts.MergeSortLinkedList(list, (a, b) => a.CompareTo(b));

            Assert.AreEqual(5, list.Count);
            Assert.AreEqual(10, list.Head.Value);
            Assert.AreEqual(50, list.Tail.Value);
            Assert.IsNull(list.Head.Prev);
            Assert.IsNull(list.Tail.Next);

            int[] expected = { 10, 20, 30, 40, 50 };
            var curr = list.Head;
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], curr.Value);
                if (curr.Next != null)
                    Assert.AreSame(curr, curr.Next.Prev);
                curr = curr.Next;
            }
        }

        // 5. Slayt 17 & 21: TrainChain.AutoArrange (Lokomotif başta kalır, arkası Zırhlı -> Yolcu -> Kargo dizilir)
        [Test]
        public void TrainChain_AutoArrange_OrdersWagonsBehindLocomotive()
        {
            var train = new TrainChain(4f);
            train.AttachWagon("Kargo Vagonu");
            train.AttachWagon("Yolcu Vagonu");
            train.AttachWagon("Zırhlı Vagon");
            train.AttachWagon("Kargo Vagonu");

            train.AutoArrange();

            Assert.AreEqual("Black Devotion", train.Chain.Head.Value.Name);
            Assert.AreEqual("Zırhlı Vagon",   train.Chain.Head.Next.Value.Name);
            Assert.AreEqual("Yolcu Vagonu",   train.Chain.Head.Next.Next.Value.Name);
            Assert.AreEqual("Kargo Vagonu",   train.Chain.Head.Next.Next.Next.Value.Name);
            Assert.AreEqual("Kargo Vagonu",   train.Chain.Tail.Value.Name);
        }

        // 6. Slayt 17: İki şehir arası Sipariş Paketi Kabul + Teslim (+100 Bonus) ve Canlandırma testi
        [Test]
        public void MarketBoard_PackageOrders_AndRefund_RevivesBothCities()
        {
            var market = new MarketBoard(startingGold: 100);
            market.AcceptOrder(CityId.Demirkaya);
            market.AcceptOrder(CityId.Degirmenkoy);

            // 1) Değirmenköy'de Auto-Load -> Gıda Paketi (Buğday + Tuz + Baharat = 9 ton, 75 Altın)
            int boughtFood = market.AutoLoadGreedy(maxCargoWeight: 10, city: CityId.Degirmenkoy);
            Assert.AreEqual(3, boughtFood);
            Assert.AreEqual(25, market.Gold);
            Assert.AreEqual(9, market.TotalInventoryWeight);

            // 2) Demirkaya'da 2x fiyata sat (150 Altın + 100 Altın Görev Bonusu = 250 Altın!)
            int earnedAtDemirkaya = market.SellAllGoods(CityId.Demirkaya, out _);
            Assert.AreEqual(250, earnedAtDemirkaya);
            Assert.AreEqual(275, market.Gold);
            Assert.IsTrue(market.IsDemirkayaRevived);
            Assert.IsFalse(market.IsAllCitiesRevived);

            // 3) Demirkaya'da Auto-Load -> Maden Paketi (Kömür + Bakır + Demir = 9 ton, 100 Altın)
            int boughtOre = market.AutoLoadGreedy(maxCargoWeight: 10, city: CityId.Demirkaya);
            Assert.AreEqual(3, boughtOre);
            Assert.AreEqual(175, market.Gold);

            // 4) Değirmenköy'de 2x fiyata sat (200 Altın + 100 Altın Görev Bonusu = 300 Altın!)
            int earnedAtDegirmenkoy = market.SellAllGoods(CityId.Degirmenkoy, out _);
            Assert.AreEqual(300, earnedAtDegirmenkoy);
            Assert.IsTrue(market.IsDegirmenkoyRevived);
            Assert.AreEqual(2, market.RevivedCityCount);
        }

        // 10. 5 Şehrin tamamının kendi sipariş görevleriyle canlandırılabilmesi testi
        [Test]
        public void MarketBoard_AllFiveCities_CanBeRevivedForVictory()
        {
            var market = new MarketBoard(startingGold: 1000);
            for (int c = 0; c < MarketBoard.TotalCityCount; c++)
                market.AcceptOrder((CityId)c);

            // 0 & 1: Değirmenköy + Demirkaya
            market.AutoLoadGreedy(10, CityId.Degirmenkoy);
            market.SellAllGoods(CityId.Demirkaya, out _);
            market.AutoLoadGreedy(10, CityId.Demirkaya);
            market.SellAllGoods(CityId.Degirmenkoy, out _);

            // 2: Tuzovası (2 Buğday + 2 Demir = 12 Ton -> 2 Kargo Vagonu!)
            market.BuyGood(0, 20, CityId.Degirmenkoy); market.BuyGood(0, 20, CityId.Degirmenkoy);
            market.BuyGood(5, 20, CityId.Demirkaya);   market.BuyGood(5, 20, CityId.Demirkaya);
            market.SellAllGoods(CityId.Tuzovasi, out _);
            Assert.IsTrue(market.IsTuzovasiRevived);

            // 3: İpekhan (2 Tuz + 2 Kömür = 14 Ton -> 2 Kargo Vagonu!)
            market.BuyGood(1, 20, CityId.Tuzovasi); market.BuyGood(1, 20, CityId.Tuzovasi);
            market.BuyGood(3, 20, CityId.Tuzovasi); market.BuyGood(3, 20, CityId.Tuzovasi);
            market.SellAllGoods(CityId.Ipekhan, out _);
            Assert.IsTrue(market.IsIpekhanRevived);

            // 4: Kömürtepe (2 Baharat + 3 Bakır + 1 Demir = 15 Ton -> 2 Kargo Vagonu!)
            market.BuyGood(2, 20, CityId.Ipekhan); market.BuyGood(2, 20, CityId.Ipekhan);
            market.BuyGood(4, 20, CityId.Ipekhan); market.BuyGood(4, 20, CityId.Ipekhan); market.BuyGood(4, 20, CityId.Ipekhan);
            market.BuyGood(5, 20, CityId.Demirkaya);
            market.SellAllGoods(CityId.Komurtepe, out _);
            Assert.IsTrue(market.IsKomurtepeRevived);

            Assert.AreEqual(5, market.RevivedCityCount);
            Assert.IsTrue(market.IsAllCitiesRevived);
        }

        // 12. Aynı şehirde al-sat hilesi engeli: Mal başka şehirden taşınmadıysa siparişe sayılmaz!
        [Test]
        public void MarketBoard_SameCityPurchase_DoesNotCountTowardCityOrder()
        {
            var market = new MarketBoard(startingGold: 500);
            market.AcceptOrder(CityId.Tuzovasi);

            // Tuzovası içinde pahalıya Buğday (0) alıp hemen Tuzovası'nda satmaya çalış
            Assert.IsTrue(market.BuyGood(0, 10, CityId.Tuzovasi));
            market.SellOneGood("Buğday", CityId.Tuzovasi, out _, out _);

            // Aynı şehirden alındığı için Tuzovası görevine SAYILMAMALI!
            Assert.AreEqual(0, market.TuzovasiWheat);

            // Değirmenköy'den alıp Tuzovası'na götürünce SAYILMALI!
            Assert.IsTrue(market.BuyGood(0, 10, CityId.Degirmenkoy));
            market.SellOneGood("Buğday", CityId.Tuzovasi, out _, out _);
            Assert.AreEqual(1, market.TuzovasiWheat);
        }

        // 7. Yanlışlıkla alınan ürünü iptal etme (RefundLastGood - ArrayStack LIFO) testi
        [Test]
        public void MarketBoard_RefundLastGood_RestoresExactGoldAndWeight()
        {
            var market = new MarketBoard(startingGold: 100);
            Assert.IsTrue(market.BuyGood(0, maxCargoWeight: 10, city: CityId.Degirmenkoy)); // Buğday: 15 Altın
            Assert.AreEqual(85, market.Gold);

            Assert.IsTrue(market.RefundLastGood(out string name, out int goldBack));
            Assert.AreEqual("Buğday", name);
            Assert.AreEqual(15, goldBack);
            Assert.AreEqual(100, market.Gold);
            Assert.AreEqual(0, market.InventoryCount);
        }

        // 8. Dinamik Şehir Nadirliği testi: Demirkaya'da Demir üretildiği için en nadir OLAMAZ; Gıda daha nadirdir!
        [Test]
        public void MarketBoard_DynamicLocalRarity_DemirIsNotRarestAtDemirkaya()
        {
            var market = new MarketBoard(startingGold: 100);
            market.SortByRarityDescending(CityId.Demirkaya);

            // Demirkaya'da en nadir ürünler dışarıdan gelen Gıda (Tuz / Baharat) olmalı!
            Assert.AreEqual(GoodCategory.Gida, market.GetMarketItem(0).Category);
            Assert.AreEqual(GoodCategory.Gida, market.GetMarketItem(1).Category);
        }

        // 9. Tek tek satma (SellOneGood) testi: Oyuncu sadece istediği ürünü satıp diğerini elde tutabilir
        [Test]
        public void MarketBoard_SellOneGood_KeepsOtherGoodsInInventory()
        {
            var market = new MarketBoard(startingGold: 100);
            Assert.IsTrue(market.BuyGood(0, maxCargoWeight: 10, city: CityId.Degirmenkoy)); // Buğday (15)
            Assert.IsTrue(market.BuyGood(1, maxCargoWeight: 10, city: CityId.Degirmenkoy)); // Tuz (20)
            Assert.AreEqual(2, market.InventoryCount);

            // Demirkaya'da sadece Buğday'ı sat (30 Altın), Tuz çantada kalsın!
            Assert.IsTrue(market.SellOneGood("Buğday", CityId.Demirkaya, out int earned, out _));
            Assert.AreEqual(30, earned);
            Assert.AreEqual(1, market.InventoryCount);
            Assert.AreEqual(1, market.CountInInventory("Tuz"));
            Assert.AreEqual(0, market.CountInInventory("Buğday"));
        }

        // 11. Aşamalı Görev Açma Testi: Başlangıçta sadece en yakın 2 şehir açık, ilerledikçe komşular açılır!
        [Test]
        public void MarketBoard_ProgressiveUnlock_StartsWithTwoNearestAndUnlocksOnArrival()
        {
            var market = new MarketBoard(startingGold: 100);

            Assert.IsTrue(market.IsOrderUnlocked(CityId.Demirkaya));
            Assert.IsTrue(market.IsOrderUnlocked(CityId.Tuzovasi));
            Assert.IsFalse(market.IsOrderUnlocked(CityId.Ipekhan));
            Assert.IsFalse(market.IsOrderUnlocked(CityId.Komurtepe));

            int newlyUnlocked = market.UnlockNeighborsOf(CityId.Tuzovasi, out _);
            Assert.AreEqual(2, newlyUnlocked);
            Assert.IsTrue(market.IsOrderUnlocked(CityId.Ipekhan));
            Assert.IsTrue(market.IsOrderUnlocked(CityId.Degirmenkoy));
            Assert.IsFalse(market.IsOrderUnlocked(CityId.Komurtepe));

            Assert.AreEqual(1, market.UnlockNeighborsOf(CityId.Ipekhan, out CityId opened));
            Assert.AreEqual(CityId.Komurtepe, opened);
            Assert.IsTrue(market.IsOrderUnlocked(CityId.Komurtepe));
        }
    }
}
