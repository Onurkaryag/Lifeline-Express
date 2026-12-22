using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    // Dual-stack Undo/Redo command history for the canyon track editor.
    // Do, Undo, and Redo all run in O(1).
    public sealed class TrackEditHistory
    {
        private readonly ArrayStack<IEditorCommand> _undo = new ArrayStack<IEditorCommand>(64);
        private readonly ArrayStack<IEditorCommand> _redo = new ArrayStack<IEditorCommand>(64);

        public int UndoCount => _undo.Count;
        public int RedoCount => _redo.Count;

        // O(1); clears redo branch when a new command is executed
        public void Do(IEditorCommand cmd)
        {
            if (cmd == null) return;

            cmd.Execute();
            _undo.Push(cmd);
            _redo.Clear();
        }

        // O(1)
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

        // O(1)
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
