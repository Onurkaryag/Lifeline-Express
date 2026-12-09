using NUnit.Framework;
using IronCaravan.Collections;

namespace IronCaravan.Collections.Tests
{
    public class ObjectPoolTests
    {
        private sealed class DummyItem
        {
            public bool IsActive;
        }

        // 1. Havuz boşsa fabrika metoduyla yeni nesne üretmeli
        [Test]
        public void Get_CreatesNewItem_WhenPoolIsEmpty()
        {
            int createdCount = 0;
            var pool = new ObjectPool<DummyItem>(() =>
            {
                createdCount++;
                return new DummyItem();
            });

            var item = pool.Get();

            Assert.IsNotNull(item);
            Assert.AreEqual(1, createdCount);
            Assert.AreEqual(0, pool.AvailableCount);
        }

        // 2. Slayt 12: İade edilen (Release) nesne tekrar kullanılmalı, yeni nesne üretilmemeli (Zero-GC)
        [Test]
        public void Release_ThenGet_ReusesSameInstance_WithoutCreatingNew()
        {
            int createdCount = 0;
            var pool = new ObjectPool<DummyItem>(() =>
            {
                createdCount++;
                return new DummyItem();
            });

            var first = pool.Get();
            pool.Release(first);

            Assert.AreEqual(1, pool.AvailableCount);

            var second = pool.Get();

            Assert.AreSame(first, second);   // Birebir aynı nesne geri dönmeli!
            Assert.AreEqual(1, createdCount); // Toplamda sadece 1 kez üretilmiş olmalı!
            Assert.AreEqual(0, pool.AvailableCount);
        }

        // 3. Havuzdan alırken ve bırakırken onGet / onRelease tetiklenmeli
        [Test]
        public void Pool_Invokes_OnGet_And_OnRelease()
        {
            var pool = new ObjectPool<DummyItem>(
                createFunc: () => new DummyItem(),
                onGet: x => x.IsActive = true,
                onRelease: x => x.IsActive = false
            );

            var item = pool.Get();
            Assert.IsTrue(item.IsActive);

            pool.Release(item);
            Assert.IsFalse(item.IsActive);
        }
    }
}
