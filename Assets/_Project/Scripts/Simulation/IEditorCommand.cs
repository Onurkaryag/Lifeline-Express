namespace IronCaravan.Simulation
{
    // Command pattern contract for reversible track editor actions.
    public interface IEditorCommand
    {
        void Execute();
        void Undo();
    }
}
