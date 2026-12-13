using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /* =========================================================================
       4. AŞAMA (SPRINT 4) - MENÜ EKRAN YIĞINI (UI SCREEN STACK)
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 15 ("In menus, Back always returns to the previous
                        screen. The same stack also powers UIScreenStack.")
                        ve Slayt 21 (Builds: Command, screen stack).
       MANTIK: 1. Aşamada kendi yazdığımız ArrayStack<string> ile çalışır.
               Son açılan menü ekranı, Geri (Back) tuşuna basınca ilk kapanır (LIFO).
       PERFORMANS: Open() ve Back() işlemleri O(1) sabit zamanda çalışır.
       ========================================================================= */
    public sealed class UIScreenStack
    {
        private readonly ArrayStack<string> _screens;

        public int Depth => _screens.Count;
        public bool IsOpen => !_screens.IsEmpty;

        // Şu an ekranda açık olan en üstteki menünün adı (kapalıysa null)
        public string CurrentScreen => _screens.IsEmpty ? null : _screens.Peek();

        public UIScreenStack(int initialCapacity = 8)
        {
            _screens = new ArrayStack<string>(initialCapacity);
        }

        /* ---------------------------------------------------------------------
           OPEN (O(1)): Yeni bir menü ekranı açar ve yığının tepesine koyar.
           --------------------------------------------------------------------- */
        public void Open(string screenName)
        {
            if (string.IsNullOrEmpty(screenName)) return;
            _screens.Push(screenName);
        }

        /* ---------------------------------------------------------------------
           BACK (O(1)): Mevcut ekranı kapatır ve bir önceki ekrana geri döner.
           --------------------------------------------------------------------- */
        public string Back()
        {
            _screens.TryPop(out _);
            return CurrentScreen;
        }

        /* ---------------------------------------------------------------------
           CLOSEALL: Tüm menüleri tek seferde kapatır.
           --------------------------------------------------------------------- */
        public void CloseAll()
        {
            _screens.Clear();
        }
    }
}
