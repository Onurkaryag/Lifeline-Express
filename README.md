# Iron Caravan 🚂

1887 bozkırında geçen, 3D izometrik bir tren sürme, ticaret ve hayatta kalma oyunu.
**Unity 6 (URP) · C#**

📄 **Oyun Tasarım Dokümanı:** [GDD.md](GDD.md)
(High Concept · Core Loops · MVP · Win/Lose · Visual & Auditory Style · Out of Box)

---

## Nasıl Çalıştırılır?
1. Projeyi Unity Hub ile **Unity 6** sürümünde açın.
2. `Assets/Scenes/SampleScene` sahnesini açın.
3. **Play (▶)** butonuna basın ve üst ortadaki canlı rehber çubuğunu takip edin.

## Kontroller (Tek El — Fare Gerektirmez)
| Tuş | Ne yapar? |
| :--- | :--- |
| **W / S** | İleri / geri sür (kopan vagonlara geri yanaşarak bağlan) |
| **1 / 2 / 3** | Kargo (-1 Hız) / Yolcu (+4 Koltuk, -1 Hız) / Ortaya Zırhlı (-2 Hız) ekle |
| **4 / 5** | Sondaki vagonu (Kargo/Yolcu) / Aradaki Zırhlıyı sil |
| **Q** | Haydut saldırısı: treni ikiye böl |
| **E / F** | Perona yolcu çağır / İstasyondayken sıradaki yolcuyu trene al |
| **A / D** | Otomatik gelen telgraf geçmişinde önceki / sonraki gez |
| **Tab** | Ana Menü ve Kanyon Ray Editörünü aç / kapat |
| **Esc / Backspace** | Menüde bir önceki ekrana dön (`UIScreenStack.Back`) |
| **Space / Ctrl+Z / Ctrl+Y** | Kanyon Editöründe ray koy-sil / Geri Al / İleri Al |

## Kodlar Nerede?
| Klasör | İçerik |
| :--- | :--- |
| `Assets/_Project/Scripts/Collections/` | Elle yazılan saf C# veri yapıları: `ArrayStack`, `RingQueue`, `DoublyLinkedList`, `ObjectPool` |
| `Assets/_Project/Scripts/Simulation/` | Saf C# oyun mantığı: `TrainChain`, `WagonState`, `PlatformQueue`, `TelegraphFeed`, `IEditorCommand`, `TrackEditHistory`, `TrackGrid`, `UIScreenStack` |
| `Assets/_Project/Scripts/Runtime/` | Unity köprüsü: `LocomotiveController`, `WagonView`, `WagonDefinition`, `StationController`, `StationDefinition`, `TrackEditorController` |
| `Assets/_Project/Tests/EditMode/` | 23 adet EditMode birim testi (Window → General → Test Runner → EditMode → Run All) |

## İlerleme
| Sprint | Konu | Durum |
| :--- | :--- | :---: |
| 1 | İskelet: `ArrayStack`, `RingQueue`, lokomotif rayda | ✅ |
| 2 | Vagon zinciri: `DoublyLinkedList`, ekleme / araya sokma / kopma / bağlanma | ✅ |
| 3 | İstasyon: `PlatformQueue`, `ObjectPool`, `TelegraphFeed`, Yolcu Vagonu | ✅ |
| 4 | Ray editörü: `TrackEditHistory`, `IEditorCommand`, `UIScreenStack`, 3D Kanyon Köprüsü & 23 test | ✅ |
| 5 | Pazar ve sıralama algoritmaları | ⏳ |
| 6 | Zaman Pusulası, VIP yolcular, rota bulma, haydutlar | ⏳ |
