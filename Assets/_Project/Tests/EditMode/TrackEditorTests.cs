using NUnit.Framework;
using IronCaravan.Simulation;

namespace IronCaravan.Collections.Tests
{
    public class TrackEditorTests
    {
        // 1. Slayt 15: Temel Do -> Undo -> Redo döngüsü
        [Test]
        public void TrackEditHistory_Do_Undo_Redo_WorksCorrectly()
        {
            var grid = new TrackGrid(8, 5);
            var history = new TrackEditHistory();

            Assert.AreEqual(TileKind.Empty, grid.GetTile(1, 2));

            // Ray koy
            history.Do(new SetTrackCommand(grid, 1, 2, TileKind.Track));
            Assert.AreEqual(TileKind.Track, grid.GetTile(1, 2));
            Assert.AreEqual(1, history.UndoCount);
            Assert.AreEqual(0, history.RedoCount);

            // Ctrl+Z: Geri al
            Assert.IsTrue(history.Undo());
            Assert.AreEqual(TileKind.Empty, grid.GetTile(1, 2));
            Assert.AreEqual(0, history.UndoCount);
            Assert.AreEqual(1, history.RedoCount);

            // Ctrl+Y: İleri al
            Assert.IsTrue(history.Redo());
            Assert.AreEqual(TileKind.Track, grid.GetTile(1, 2));
            Assert.AreEqual(1, history.UndoCount);
            Assert.AreEqual(0, history.RedoCount);
        }

        // 2. Slayt 15: Undo sonrası yeni bir hamle yapılırsa Redo yığını temizlenmeli ("a new branch began")
        [Test]
        public void TrackEditHistory_NewCommand_ClearsRedoStack()
        {
            var grid = new TrackGrid(8, 5);
            var history = new TrackEditHistory();

            history.Do(new SetTrackCommand(grid, 1, 2, TileKind.Track));
            history.Undo();
            Assert.AreEqual(1, history.RedoCount);

            // Yeni bir dal başlat
            history.Do(new SetTrackCommand(grid, 2, 2, TileKind.Track));
            Assert.AreEqual(0, history.RedoCount);
            Assert.IsFalse(history.Redo());
        }

        // 3. SLAYT 15'İN ÖZEL ŞARTI: "200 steps undone must restore the map exactly to its initial state"
        [Test]
        public void TrackEditHistory_200Steps_Undone_RestoresExactInitialMap()
        {
            var grid = new TrackGrid(8, 5);
            var history = new TrackEditHistory();
            TileKind[] initialSnapshot = grid.Snapshot();

            // 200 adım boyunca kanyondaki düzenlenebilir karelerde ray koyup sil
            int stepCount = 0;
            for (int step = 0; step < 200; step++)
            {
                int x = (step % 6) + 1; // 1..6 arası sütunlar
                int y = (step / 6) % 5; // 0..4 arası satırlar

                if (!grid.CanEdit(x, y))
                {
                    // Kaya varsa güvenli bir boş kareye uygula (ör. (1, 0))
                    x = 1;
                    y = 0;
                }

                TileKind next = grid.GetTile(x, y) == TileKind.Empty ? TileKind.Track : TileKind.Empty;
                history.Do(new SetTrackCommand(grid, x, y, next));
                stepCount++;
            }

            Assert.AreEqual(200, stepCount);
            Assert.AreEqual(200, history.UndoCount);

            // 200 adımın tamamını geri al (Undo)
            for (int i = 0; i < 200; i++)
            {
                Assert.IsTrue(history.Undo());
            }

            Assert.AreEqual(0, history.UndoCount);
            Assert.AreEqual(200, history.RedoCount);

            // Harita BİREBİR başlangıç haline dönmüş olmalı!
            Assert.That(grid.Snapshot(), Is.EqualTo(initialSnapshot));
        }

        // 4. Kanyon bulmacasında raylar başlangıçtan hedefe bağlanınca BFS true dönmeli
        [Test]
        public void TrackGrid_IsPathComplete_DetectsConnectedTrack()
        {
            var grid = new TrackGrid(8, 5);
            Assert.IsFalse(grid.IsPathComplete());

            // (0,2) Start -> üst yoldan kayaların etrafından dolaşıp (7,2) Goal'a bağla
            grid.SetTile(1, 2, TileKind.Track);
            grid.SetTile(2, 2, TileKind.Track);
            grid.SetTile(2, 1, TileKind.Track);
            grid.SetTile(2, 0, TileKind.Track);
            grid.SetTile(3, 0, TileKind.Track);
            grid.SetTile(4, 0, TileKind.Track);
            grid.SetTile(5, 0, TileKind.Track);
            grid.SetTile(5, 1, TileKind.Track);
            grid.SetTile(5, 2, TileKind.Track);
            grid.SetTile(6, 2, TileKind.Track);

            Assert.IsTrue(grid.IsPathComplete());
        }

        // 5. Slayt 15: UIScreenStack - Menüde Geri (Back) her zaman bir önceki ekrana döner
        [Test]
        public void UIScreenStack_Back_AlwaysReturnsToPreviousScreen()
        {
            var screens = new UIScreenStack();
            Assert.IsFalse(screens.IsOpen);

            screens.Open("Ana Menü");
            screens.Open("Kanyon Ray Editörü");
            screens.Open("Kontroller");

            Assert.AreEqual(3, screens.Depth);
            Assert.AreEqual("Kontroller", screens.CurrentScreen);

            Assert.AreEqual("Kanyon Ray Editörü", screens.Back());
            Assert.AreEqual("Ana Menü", screens.Back());
            Assert.IsNull(screens.Back());
            Assert.IsFalse(screens.IsOpen);
        }
    }
}
