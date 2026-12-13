using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /* =========================================================================
       4. AŞAMA (SPRINT 4) - RAY EDİTÖRÜ GEÇMİŞİ (TRACK EDIT HISTORY)
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 6 (Mapping Table) ve Slayt 15 (Track Editor).
       MANTIK: 1. Aşamada kendi yazdığımız ArrayStack<T> ile iki ayrı yığın tutar:
                 - _undo: Yapılan işlemler (Ctrl+Z buradan çeker)
                 - _redo: Geri alınan işlemler (Ctrl+Y buradan çeker)
       PERFORMANS: Do(), Undo() ve Redo() işlemleri O(1) sabit zamanda çalışır.
       ========================================================================= */
    public sealed class TrackEditHistory
    {
        // [HOCA DEĞİŞTİR DERSE]: Slayt 15'teki başlangıç yığın kapasitesi (64)
        private readonly ArrayStack<IEditorCommand> _undo = new ArrayStack<IEditorCommand>(64);
        private readonly ArrayStack<IEditorCommand> _redo = new ArrayStack<IEditorCommand>(64);

        public int UndoCount => _undo.Count;
        public int RedoCount => _redo.Count;

        /* ---------------------------------------------------------------------
           DO (O(1)): Yeni komutu uygular, _undo yığınına koyar.
           Yeni bir dal başladığı için _redo yığınını temizler (Slayt 15).
           --------------------------------------------------------------------- */
        public void Do(IEditorCommand cmd)
        {
            if (cmd == null) return;

            cmd.Execute();
            _undo.Push(cmd);
            _redo.Clear(); // Yeni bir hamle yapıldığı için ileri alma geçmişi sıfırlanır
        }

        /* ---------------------------------------------------------------------
           UNDO (Ctrl+Z - O(1)): En son yapılan işlemi geri alır ve _redo'ya atar.
           --------------------------------------------------------------------- */
        public bool Undo()
        {
            if (_undo.TryPop(out IEditorCommand c))
            {
                c.Undo();
                _redo.Push(c);
                return true;
            }
            return false;
        }

        /* ---------------------------------------------------------------------
           REDO (Ctrl+Y - O(1)): Geri alınan işlemi tekrar uygular ve _undo'ya atar.
           --------------------------------------------------------------------- */
        public bool Redo()
        {
            if (_redo.TryPop(out IEditorCommand c))
            {
                c.Execute();
                _undo.Push(c);
                return true;
            }
            return false;
        }

        public void Clear()
        {
            _undo.Clear();
            _redo.Clear();
        }
    }
}
