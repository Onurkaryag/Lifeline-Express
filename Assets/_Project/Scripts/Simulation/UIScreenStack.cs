using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // ArrayStack tabanlı LIFO menü ekran yığını.
    // Oyun karşılığı: [M] Harita, [P] Pazar, [K] Köprü, [H] Yardım menüleri ve [Esc] ile bir önceki ekrana dönme.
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

        // Yeni ekranı yığının tepesine ekler — O(1)
        public void Open(string screenName)
        {
            if (string.IsNullOrEmpty(screenName)) return;
            _screens.Push(screenName);
        }

        // Mevcut ekranı kapatıp bir önceki ekrana döner — O(1)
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
