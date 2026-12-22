using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // LIFO screen navigation stack backed by ArrayStack. Open and Back run in O(1).
    public sealed class UIScreenStack
    {
        private readonly ArrayStack<string> _screens;

        public int Depth => _screens.Count;
        public bool IsOpen => !_screens.IsEmpty;
        public string CurrentScreen => _screens.IsEmpty ? null : _screens.Peek();

        public UIScreenStack(int initialCapacity = 8)
        {
            _screens = new ArrayStack<string>(initialCapacity);
        }

        // O(1)
        public void Open(string screenName)
        {
            if (string.IsNullOrEmpty(screenName)) return;
            _screens.Push(screenName);
        }

        // O(1)
        public string Back()
        {
            _screens.TryPop(out _);
            return CurrentScreen;
        }

        public void CloseAll()
        {
            _screens.Clear();
        }
    }
}
