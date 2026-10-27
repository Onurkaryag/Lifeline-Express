using NUnit.Framework;
using IronCaravan.Collections;

namespace IronCaravan.Collections.Tests
{
    public class RingQueueTests
    {
        // 1. Temel FIFO (İlk Giren İlk Çıkar) testi
        [Test]
        public void Enqueue_And_Dequeue_Maintains_FIFO_Order()
        {
            var queue = new RingQueue<int>(capacity: 4);
            queue.Enqueue(10);
            queue.Enqueue(20);
            queue.Enqueue(30);

            Assert.AreEqual(10, queue.Dequeue());
            Assert.AreEqual(20, queue.Dequeue());
            Assert.AreEqual(30, queue.Dequeue());
            Assert.IsTrue(queue.IsEmpty);
        }

        // 2. Slayt 19'daki hocanın BİREBİR istediği dairesel taşma ve büyüme testi!
        [Test]
        public void Enqueue_AfterWrap_GrowKeepsOrder()
        {
            var q = new RingQueue<int>(capacity: 4);
            q.Enqueue(1);
            q.Enqueue(2);
            q.Enqueue(3);

            q.Dequeue(); // 1 çıktı
            q.Dequeue(); // 2 çıktı (baş işaretçisi ileri kaydı)

            for (int i = 4; i <= 7; i++)
                q.Enqueue(i); // Dairesel başa saracak ve büyüyecek (wrap + grow)

            Assert.That(Drain(q), Is.EqualTo(new[] { 3, 4, 5, 6, 7 }));
        }

        // Slayt 19'daki kuyruğu diziye döken yardımcı metot
        private int[] Drain(RingQueue<int> q)
        {
            int[] result = new int[q.Count];
            int i = 0;
            while (q.Count > 0)
            {
                result[i++] = q.Dequeue();
            }
            return result;
        }
    }
}
