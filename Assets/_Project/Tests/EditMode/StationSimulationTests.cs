using NUnit.Framework;
using IronCaravan.Simulation;

namespace IronCaravan.Collections.Tests
{
    public class StationSimulationTests
    {
        // 1. Slayt 14: İlk gelen yolcu ilk biner (FIFO)
        [Test]
        public void PlatformQueue_BoardsPassengers_InFIFO_Order()
        {
            var platform = new PlatformQueue();
            platform.JoinPlatform("Ali", currentTime: 0f, patience: 15f);
            platform.JoinPlatform("Ayşe", currentTime: 1f, patience: 15f);
            platform.JoinPlatform("Mehmet", currentTime: 2f, patience: 15f);

            Assert.IsTrue(platform.TryBoardNext(currentTime: 5f, out var p1));
            Assert.AreEqual("Ali", p1.Name);

            Assert.IsTrue(platform.TryBoardNext(currentTime: 5f, out var p2));
            Assert.AreEqual("Ayşe", p2.Name);

            Assert.IsTrue(platform.TryBoardNext(currentTime: 5f, out var p3));
            Assert.AreEqual("Mehmet", p3.Name);

            Assert.IsFalse(platform.TryBoardNext(currentTime: 5f, out _));
        }

        // 2. Slayt 14: İptal bayrağı (IsCancelled) alan yolcu Dequeue sırasında atlanmalı
        [Test]
        public void PlatformQueue_Skips_CancelledPassenger()
        {
            var platform = new PlatformQueue();
            platform.JoinPlatform("Yolcu 1", currentTime: 0f, patience: 20f);
            var cancelled = platform.JoinPlatform("Sabırsız Yolcu", currentTime: 0f, patience: 20f);
            platform.JoinPlatform("Yolcu 3", currentTime: 0f, patience: 20f);

            // Ortadaki yolcu iptal bayrağı aldı
            cancelled.Cancel();

            Assert.IsTrue(platform.TryBoardNext(currentTime: 5f, out var first));
            Assert.AreEqual("Yolcu 1", first.Name);

            // Sabırsız Yolcu atlanıp doğrudan Yolcu 3 binmeli!
            Assert.IsTrue(platform.TryBoardNext(currentTime: 5f, out var second));
            Assert.AreEqual("Yolcu 3", second.Name);
        }

        // 3. Slayt 14: Sabır süresi dolan yolcu binişte otomatik atlanmalı
        [Test]
        public void PlatformQueue_Skips_ExpiredPatiencePassenger()
        {
            var platform = new PlatformQueue();
            platform.JoinPlatform("Kısa Sabırlı", currentTime: 0f, patience: 10f);
            platform.JoinPlatform("Uzun Sabırlı", currentTime: 0f, patience: 30f);

            // Zaman 15. saniyede: 10 sn sabırlı olanın süresi doldu, 30 sn olan biner!
            Assert.IsTrue(platform.TryBoardNext(currentTime: 15f, out var boarded));
            Assert.AreEqual("Uzun Sabırlı", boarded.Name);
        }

        // 4. Slayt 12 & 14: Telgraf mesajları sırayla (FIFO) gelmeli ve C# event tetiklenmeli
        [Test]
        public void TelegraphFeed_DeliversInOrder_And_FiresEvent()
        {
            var feed = new TelegraphFeed();
            string lastReceived = null;
            feed.OnMessageDelivered += msg => lastReceived = msg;

            feed.Send("İstasyona yaklaşıldı.");
            feed.Send("Yolcular peronda bekliyor.");

            Assert.AreEqual(2, feed.PendingCount);

            Assert.IsTrue(feed.DeliverNext(out var msg1));
            Assert.AreEqual("İstasyona yaklaşıldı.", msg1);
            Assert.AreEqual("İstasyona yaklaşıldı.", lastReceived);

            Assert.IsTrue(feed.DeliverNext(out var msg2));
            Assert.AreEqual("Yolcular peronda bekliyor.", msg2);
            Assert.AreEqual("Yolcular peronda bekliyor.", lastReceived);

            Assert.IsFalse(feed.DeliverNext(out _));
        }
    }
}
