# Iron Caravan 🚂

1887 bozkırında geçen, 3D izometrik bir tren sürme, ticaret ve hayatta kalma oyunu.
**Unity 6 (URP) · C#**

📄 **Oyun Tasarım Dokümanı:** [GDD.md](GDD.md)
(High Concept · Core Loops · MVP · Win/Lose · Visual & Auditory Style · Out of Box)

---

## Nasıl Çalıştırılır?
1. Projeyi Unity Hub ile **Unity 6** sürümünde açın.
2. `Assets/Scenes/SampleScene` sahnesini açın.
3. **Play (▶)** butonuna basın.

## Kontroller
| Tuş | Ne yapar? |
| :--- | :--- |
| **W / S** | İleri / geri sür |
| **E** | Sona kargo vagonu ekle |
| **I** | Kargo vagonlarının ortasına zırhlı vagon sok |
| **X** | Sondaki vagonu sil |
| **Z** | Aradaki zırhlı vagonu sök |
| **K** | Haydut saldırısı: treni ikiye böl |
| **S ile geri yanaş** | Kopan vagonlara tekrar bağlan |

## Kodlar Nerede?
| Klasör | İçerik |
| :--- | :--- |
| `Assets/_Project/Scripts/Collections/` | Elle yazılan veri yapıları: `ArrayStack`, `RingQueue`, `DoublyLinkedList` |
| `Assets/_Project/Scripts/Simulation/` | Saf C# oyun mantığı: `TrainChain`, `WagonState` |
| `Assets/_Project/Scripts/Runtime/` | Unity köprüsü: `LocomotiveController`, `WagonView`, `WagonDefinition` |
| `Assets/_Project/Tests/EditMode/` | Birim testleri (Window → General → Test Runner → EditMode → Run All) |

## İlerleme
| Sprint | Konu | Durum |
| :--- | :--- | :--- |
| 1 | İskelet: `ArrayStack`, `RingQueue`, lokomotif rayda | ✅ |
| 2 | Vagon zinciri: `DoublyLinkedList`, ekleme / araya sokma / kopma / bağlanma | ✅ |
| 3 | İstasyon ve yolcu kuyruğu | ⏳ |
| 4 | Ray editörü ve geri al (Undo/Redo) | ⏳ |
| 5 | Pazar ve sıralama algoritmaları | ⏳ |
| 6 | Zaman Pusulası, VIP yolcular, rota bulma, haydutlar | ⏳ |
