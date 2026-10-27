using NUnit.Framework;
using IronCaravan.Collections;

namespace IronCaravan.Collections.Tests
{
    public class ArrayStackTests
    {
        // 1. Temel LIFO (Son Giren İlk Çıkar) testi
        [Test]
        public void Push_And_Pop_Maintains_LIFO_Order()
        {
            var stack = new ArrayStack<string>(initialCapacity: 4);
            stack.Push("Vagon A");
            stack.Push("Vagon B");
            stack.Push("Vagon C");

            Assert.AreEqual(3, stack.Count);
            Assert.AreEqual("Vagon C", stack.Pop());
            Assert.AreEqual("Vagon B", stack.Pop());
            Assert.AreEqual("Vagon A", stack.Pop());
            Assert.IsTrue(stack.IsEmpty);
        }

        // 2. TryPop testi (Yığın boşsa hata vermemeli, false dönmeli)
        [Test]
        public void TryPop_Returns_False_When_Empty()
        {
            var stack = new ArrayStack<int>(initialCapacity: 2);
            bool success = stack.TryPop(out int value);

            Assert.IsFalse(success);
            Assert.AreEqual(0, value);
        }

        // 3. Kapasite taşma ve büyüme (Grow) testi
        [Test]
        public void Grow_Expands_Capacity_When_Full()
        {
            var stack = new ArrayStack<int>(initialCapacity: 2);
            stack.Push(10);
            stack.Push(20);
            stack.Push(30); // 2'lik sınırı aşıp 4'e büyüyecek

            Assert.AreEqual(3, stack.Count);
            Assert.AreEqual(30, stack.Pop());
            Assert.AreEqual(20, stack.Pop());
            Assert.AreEqual(10, stack.Pop());
        }
    }
}
