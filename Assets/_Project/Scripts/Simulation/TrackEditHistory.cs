using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // Kanyon ray editörü için çift ArrayStack tabanlı Geri Al / İleri Al geçmişi.
    // Oyun karşılığı: [K] Köprü Editöründe ray koyarken [Z] / [Ctrl+Z] Geri Al ve [Y] / [Ctrl+Y] İleri Al.
    // Do, Undo ve Redo işlemlerinin tamamı O(1) çalışır.
    public sealed class TrackEditHistory
    {
        private readonly ArrayStack<IEditorCommand> _undo = new ArrayStack<IEditorCommand>(64);
        private readonly ArrayStack<IEditorCommand> _redo = new ArrayStack<IEditorCommand>(64);

        public int UndoCount => _undo.Count;
        public int RedoCount => _redo.Count;

        // Yeni komutu çalıştırır; yeni dal başladığı için redo yığınını temizler — O(1)
        public void Do(IEditorCommand cmd)
        {
            if (cmd == null) return;

            cmd.Execute();
            _undo.Push(cmd);
            _redo.Clear();
        }

        // Son hamleyi geri alır ve redo yığınına taşır — O(1)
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

        // Geri alınan hamleyi tekrar uygular ve undo yığınına taşır — O(1)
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
