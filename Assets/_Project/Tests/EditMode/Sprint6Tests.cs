using System;
using System.Diagnostics;
using NUnit.Framework;
using IronCaravan.Collections;
using IronCaravan.Simulation;

namespace IronCaravan.Collections.Tests
{
    public class Sprint6Tests
    {
        // 1. Slayt 16: RingBuffer (500 kayıt) taşma sonrası en eskiyi düşürür, TryPopBack en yeniyi geri verir!
        [Test]
        public void RingBuffer_OverwritesOldest_AndRewindsNewestFirst()
        {
            var rb = new RingBuffer<int>(capacity: 500);

            // 600 kare kaydet -> ilk 100 kare düşmeli, 100..599 arası kalmalı
            for (int i = 0; i < 600; i++)
                rb.PushBack(i);

            Assert.AreEqual(500, rb.Count);

            // Geri sararken en yenilerden (599, 598, 597...) gelmeli
            Assert.IsTrue(rb.TryPopBack(out int last));
            Assert.AreEqual(599, last);

            Assert.IsTrue(rb.TryPopBack(out int prev));
            Assert.AreEqual(598, prev);
        }

        // 2. Slayt 18: MinHeap öncelik sırası + eşit öncelikte geliş sırası (secondary key) + TryUpdatePriority
        [Test]
        public void MinHeap_RespectsPriority_TieBreakArrivalOrder_AndDecreaseKey()
        {
            var heap = new MinHeap<string, int>(8);
            heap.Push("Yolcu A", 10);
            heap.Push("Yolcu B", 10); // Aynı öncelik, A'dan sonra geldi
            heap.Push("Vali (VIP)", 1);
            heap.Push("Yolcu C", 20);

            // Yolcu C'nin önceliğini 2'ye düşür (Decrease-Key!)
            Assert.IsTrue(heap.TryUpdatePriority("Yolcu C", 2));

            Assert.AreEqual("Vali (VIP)", heap.Pop()); // Öncelik 1
            Assert.AreEqual("Yolcu C",    heap.Pop()); // Öncelik 2 (güncellendi)
            Assert.AreEqual("Yolcu A",    heap.Pop()); // Öncelik 10 (ilk gelen)
            Assert.AreEqual("Yolcu B",    heap.Pop()); // Öncelik 10 (ikinci gelen)
        }

        // 3. Slayt 18: EventScheduler VIP Vali sırası + zamanlanmış dünya olayları
        [Test]
        public void EventScheduler_TriggersDueEvents_AndBoardsVipFirst()
        {
            var scheduler = new EventScheduler();
            scheduler.ScheduleEvent(WorldEventKind.SaltStorm, "Tuz Fırtınası!", triggerTime: 10f);
            scheduler.ScheduleEvent(WorldEventKind.BanditWave, "Haydutlar!", triggerTime: 5f);

            // 4. saniyede henüz olay yok
            Assert.IsFalse(scheduler.TryPopDueEvent(4f, out _));

            // 6. saniyede önce 5. saniyedeki Haydutlar tetiklenmeli
            Assert.IsTrue(scheduler.TryPopDueEvent(6f, out var e1));
            Assert.AreEqual(WorldEventKind.BanditWave, e1.Kind);

            // VIP sırası testi
            scheduler.EnqueuePassenger("Normal Yolcu", priority: 10);
            scheduler.EnqueuePassenger("Vali", priority: 1);
            Assert.IsTrue(scheduler.TryBoardHighestPriority(out string first));
            Assert.AreEqual("Vali", first);
        }

        // 4. Slayt 18: Dijkstra fırtınalı hattın etrafından dolaşan en hızlı rotayı bulmalı!
        [Test]
        public void RoutePlanner_Dijkstra_AvoidsStormyLine()
        {
            var map = RoutePlanner.CreateSteppeDemoMap();

            // Fırtına yokken: Değirmenköy (0) -> Demirkaya (1) doğrudan 90m
            var clearRoute = RoutePlanner.FindFastestRouteDijkstra(map, 0, 1);
            Assert.IsTrue(clearRoute.Found);
            Assert.AreEqual(90f, clearRoute.TotalCost);
            Assert.That(clearRoute.Path, Is.EqualTo(new[] { 0, 1 }));

            // Doğrudan hatta Tuz Fırtınası çıkar (90 * 3 = 270m)!
            // Artık Tuzovası üzerinden (50 + 60 = 110m) dolaşmalı!
            map.SetStormOnLine(0, 1, hasStorm: true);
            var stormRoute = RoutePlanner.FindFastestRouteDijkstra(map, 0, 1);
            Assert.IsTrue(stormRoute.Found);
            Assert.AreEqual(110f, stormRoute.TotalCost);
            Assert.That(stormRoute.Path, Is.EqualTo(new[] { 0, 2, 1 }));
        }

        // 5. Slayt 6 & 14: BFS en az aktarmalı rotayı kendi RingQueue'muzla bulmalı
        [Test]
        public void RoutePlanner_BFS_FindsFewestHops()
        {
            var map = RoutePlanner.CreateSteppeDemoMap();
            var bfs = RoutePlanner.FindFewestHopsBFS(map, 0, 4); // Değirmenköy -> Kömürtepe

            Assert.IsTrue(bfs.Found);
            Assert.AreEqual(2f, bfs.TotalCost); // 0 -> 1 -> 4 (2 aktarma)
            Assert.That(bfs.Path, Is.EqualTo(new[] { 0, 1, 4 }));
        }

        // 6. SLAYT 18 PERFORMANS HEDEFİ: 200 istasyon, 600 hat haritada Dijkstra çok hızlı çalışmalı!
        [Test]
        public void RoutePlanner_Dijkstra_200Stations_600Lines_RunsFast()
        {
            const int stations = 200;
            var graph = new RailGraph(stations);
            var rng = new Random(123);

            // 600 çift yönlü hat oluştur (önce bağlı zincir, sonra rastgele kestirmeler)
            for (int i = 0; i < stations - 1; i++)
                graph.AddBidirectionalLine(i, i + 1, rng.Next(10, 50));

            for (int e = stations - 1; e < 600; e++)
            {
                int a = rng.Next(0, stations);
                int b = rng.Next(0, stations);
                if (a != b) graph.AddBidirectionalLine(a, b, rng.Next(10, 100));
            }

            // JIT ısınması için 1 kez çalıştır, sonra ölç
            RoutePlanner.FindFastestRouteDijkstra(graph, 0, stations - 1);

            var sw = Stopwatch.StartNew();
            var result = RoutePlanner.FindFastestRouteDijkstra(graph, 0, stations - 1);
            sw.Stop();

            Assert.IsTrue(result.Found);
            Assert.Less(sw.Elapsed.TotalMilliseconds, 10.0, $"Dijkstra beklenenden yavaş: {sw.Elapsed.TotalMilliseconds:F2} ms");
        }
    }
}
