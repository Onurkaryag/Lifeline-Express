namespace IronCaravan.Simulation
{
    /* =========================================================================
       4. AŞAMA (SPRINT 4) - KOMUT ARAYÜZÜ (IEditorCommand)
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 15 (Undo: two stacks and a Command).
       MANTIK: Yapılan her düzenleme (ray koyma / silme) bir "işlem fişi" gibidir.
               Her fişin üstünde iki talimat bulunur:
                 1) Execute() -> İşlemi uygula
                 2) Undo()    -> İşlemi tam tersine çevirip geri al
       ========================================================================= */
    public interface IEditorCommand
    {
        void Execute(); // Hamleyi uygular
        void Undo();    // Hamleyi geri alır
    }
}
