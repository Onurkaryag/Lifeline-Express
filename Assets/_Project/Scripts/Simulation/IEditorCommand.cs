namespace IronCaravan.Simulation
{
    // Ray editöründe geri alınabilir işlemler için Command deseni arayüzü.
    public interface IEditorCommand
    {
        void Execute();
        void Undo();
    }
}
