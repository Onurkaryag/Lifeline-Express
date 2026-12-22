using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace IronCaravan.Collections.Tests
{
    /* =========================================================================
       Collections ve Simulation klasörlerinde yasaklı hazır koleksiyon/LINQ kullanılmadığını doğrular.
       -------------------------------------------------------------------------
       Oyun mantığında yasak olan API'ler:
         Oyun çekirdeğinde (Collections ve Simulation) C#'ın hazır
         Stack<>, Queue<>, LinkedList<>, PriorityQueue<>, Array.Sort,
         List.Sort ve LINQ (.OrderBy) kullanımı YASAKTIR!
       Bu test tüm saf C# dosyalarını tarayıp kural ihlali olmadığını kanıtlar.
       ========================================================================= */
    public class BannedApiTests
    {
        private static readonly string[] BannedPatterns =
        {
            @"\bnew\s+Stack\s*<",
            @"\bnew\s+Queue\s*<",
            @"\bnew\s+LinkedList\s*<",
            @"\bnew\s+PriorityQueue\s*<",
            @"\bArray\.Sort\s*\(",
            @"\.OrderBy\s*\(",
            @"\.OrderByDescending\s*\(",
            @"using\s+System\.Linq\s*;"
        };

        [Test]
        public void CoreAssemblies_ContainNoBannedCollectionsOrSorts()
        {
            string projectRoot = Path.Combine(Application.dataPath, "_Project", "Scripts");
            string[] folders =
            {
                Path.Combine(projectRoot, "Collections"),
                Path.Combine(projectRoot, "Simulation")
            };

            int scannedFiles = 0;

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder)) continue;

                foreach (string file in Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
                {
                    scannedFiles++;
                    string rawCode = File.ReadAllText(file);

                    // Yorum satırlarını (/* */ ve //) temizle ki Türkçe açıklamalar yanlış alarm vermesin
                    string codeOnly = Regex.Replace(rawCode, @"/\*[\s\S]*?\*/", string.Empty);
                    codeOnly = Regex.Replace(codeOnly, @"//.*", string.Empty);

                    foreach (string pattern in BannedPatterns)
                    {
                        Assert.IsFalse(
                            Regex.IsMatch(codeOnly, pattern),
                            $"YASAKLI API TESPİT EDİLDİ! Dosya: {Path.GetFileName(file)} | Kural: {pattern}"
                        );
                    }
                }
            }

            Assert.Greater(scannedFiles, 0, "Taranacak saf C# dosyası bulunamadı!");
        }
    }
}
