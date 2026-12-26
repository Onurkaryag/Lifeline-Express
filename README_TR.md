# Lifeline Express

Dil: [English (README.md)](README.md) | **Türkçe**

Yıllar önce büyük bir felaket sınır yollarını parçaladı; geride yiyeceksiz, demirsiz ve ticaretsiz yavaş yavaş sönen beş izole şehir bıraktı: **Millhaven, Ironrock, Saltplain, Silkkeep ve Coalpeak**. Eski demir raylarda hâlâ çalışan tek bir buharlı lokomotif kaldı: **Lifeline Express**. **Unity 6 (URP, C#)** ile geliştirilen bu 3D izometrik tren, ticaret ve hayatta kalma oyununda her temel mekanik sıfırdan yazılmış özel veri yapılarıyla çalışır; oyun mantığında hazır `Stack`, `Queue`, `LinkedList`, `PriorityQueue`, `List.Sort`, `Array.Sort` veya LINQ kullanılmaz.

- **Geliştirici:** Onur Karyağ (`23120954`)
- **Ders:** DGDE307 — Game Development I
- **Oyun Tasarım Dokümanı:** [GDD.md](GDD.md)

---

## Nasıl Çalıştırılır?
1. Projeyi **Unity 6** (`6000.6.5f1` veya üstü) ile açın.
2. `Assets/Scenes/SampleScene.unity` sahnesini açın.
3. **Play** butonuna basın ve **Millhaven** istasyonunda başlayan adım adım canlı rehberi takip edin.
4. *(İsteğe bağlı)* 5 şehirli dallanan ray ağını ve 3D Kenney modellerini sıfırdan yeniden kurmak için: `Tools → Iron Caravan → Setup Sprint 6 Scene`.
5. **42 EditMode birim testini** çalıştırmak için: `Window → General → Test Runner → EditMode → Run All`.

---

## Kontroller
| Tuş / Girdi | İşlev |
| :--- | :--- |
| **W / S** | İleri / geri sür (kopan vagonlara geri yanaşarak tekrar bağlan) |
| **1 / 2 / 3** | Kargo Vagonu (`80 Altın · 10t`) / Yolcu Vagonu (`50 Altın · 4 koltuk`) / Zırhlı Vagon (`120 Altın · +50 HP & Top`) satın al |
| **4 / 5** | Sondaki Kargo/Yolcu vagonunu sat / aradaki Zırhlı vagonu sök |
| **X** | Tuz Fırtınasında hafiflemek için arka vagonları manuel kopar (`SplitAfter`) |
| **C** | Vagonları diziye kopyalamadan yerinde otomatik sırala (`MergeSortLinkedList`) |
| **E / F** | Perona yolcu çağır / Yolcuları trene bindir ve şehirde indir (`+30 Altın`/kişi) |
| **Sol Tık** | Zırhlı Vagon topuyla Haydut at arabalarına nişan al ve ateş et (`Physics.RaycastNonAlloc`) |
| **Shift (Basılı Tut)** | Zaman Pusulası — son 10 saniyeyi geriye sar (`500` kayıtlık `RingBuffer`) |
| **M** | 5 Şehirli Görsel Rota Haritasını aç / kapat (`Dijkstra + MinHeap` & `BFS`) |
| **P** | 5 Şehirli Pazar, Görevler, Satışı Geri Al `[U]` ve Otomatik Yükleme `[G]` ekranını aç / kapat |
| **K** | Çift Kanyon Köprü Editörünü aç / kapat (`ArrayStack` Geri/İleri Al + `BFS`) |
| **H / Esc** | Kontrol Yardımı / Bir önceki menüye dön (`UIScreenStack.Back`) |
| **Q / T** | Demo ve test amaçlı Haydut Pususu / Tuz Fırtınası tetikle |

---

## Mimari ve Özel Veri Yapıları

| Paket / Klasör | Görev | Önemli Dosyalar |
| :--- | :--- | :--- |
| `Assets/_Project/Scripts/Collections/` | Saf C# özel veri yapıları ve sıralamalar (`noEngineReferences: true`) | `ArrayStack`, `RingQueue`, `DoublyLinkedList`, `ObjectPool`, `RingBuffer`, `MinHeap`, `CustomSorts` |
| `Assets/_Project/Scripts/Simulation/` | Saf C# oyun kuralları (`noEngineReferences: true`) | `TrainChain`, `PlatformQueue`, `TelegraphFeed`, `TrackGrid`, `TrackEditHistory`, `UIScreenStack`, `MarketBoard`, `RoutePlanner`, `EventScheduler` |
| `Assets/_Project/Scripts/Runtime/` | İnce Unity `MonoBehaviour` köprüleri ve `ScriptableObject` varlıkları | `LocomotiveController`, `StationController`, `BanditWaveController`, `TrackEditorController`, `SteppeTrackNetwork`, `WagonView`, `WagonDefinition`, `StationDefinition` |
| `Assets/_Project/Scripts/Editor/` | Tek tıkla 5 şehirli dünya ve Kenney 3D model sahne kurulumu | `SceneSetupHelper` |
| `Assets/_Project/Tests/EditMode/` | Yasaklı API denetimi (`BannedApiTests`) dahil **42 EditMode birim testi** | `ArrayStackTests`, `RingQueueTests`, `DoublyLinkedListTests`, `ObjectPoolTests`, `StationSimulationTests`, `TrackEditorTests`, `SortingAndMarketTests`, `Sprint6Tests`, `BannedApiTests` |

---

## Sprint İlerlemesi
| Sprint | Kilometre Taşı | Durum |
| :---: | :--- | :---: |
| 1 | Temel iskelet: `ArrayStack`, `RingQueue`, lokomotif hareketi | Tamamlandı |
| 2 | Tren zinciri: `DoublyLinkedList` (`AddLast`, `InsertAfter`, `Remove`, `SplitAfter`, `Concat`) | Tamamlandı |
| 3 | İstasyon ve havuzlama: `PlatformQueue` (iptal bayrağı), `ObjectPool`, `TelegraphFeed` (C# `event`) | Tamamlandı |
| 4 | Kanyon köprü editörü: `IEditorCommand`, çift yığınlı Undo/Redo, `UIScreenStack`, `BFS` doğrulama | Tamamlandı |
| 5 | 5 şehirli ticaret ekonomisi: `MarketBoard`, 4 özel sıralama (`Insertion`, `Merge`, `HybridQuick`, `MergeSortLinkedList`) | Tamamlandı |
| 6 | 5 şehirli dallanan dünya, Kenney 3D modeller, `RingBuffer` 10 sn Zaman Pusulası, `MinHeap` Dijkstra + EventScheduler, havuzlu Haydut çatışması, 42 birim testi | Tamamlandı |
