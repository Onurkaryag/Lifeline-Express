# Iron Caravan — Oyun Tasarım Dokümanı (GDD)

**Motor:** Unity 6 (URP) · **Dil:** C# · **Tür:** 3D izometrik tren sürme, ticaret ve hayatta kalma

---

## 1. High Concept

**Iron Caravan**, 1887 yılında büyük bir deprem sonrası birbirinden kopmuş bozkır şehirlerini bir buharlı trenle birbirine bağladığın 3D izometrik bir tren oyunudur. Oyuncu vagon zincirini yönetir, istasyonlarda yolcu ve yük alır, yolda haydutlara karşı kervanını korur, kanyonlara ray döşer ve pazarda ticaret yaparak büyür.

> Oyunun her mekaniği, bizim sıfırdan yazdığımız bir veri yapısıyla çalışır (vagon zinciri = Doubly Linked List, peron & telgraf & BFS = RingQueue, nesne havuzu & geri alma & menü yığını = ArrayStack ...).

---

## 2. Core Loops (Temel Oyun Döngüsü)

```
İSTASYON  →  YOLCULUK  →  PAZAR  →  GELİŞTİRME  →  (tekrar İSTASYON)
```

| Adım | Oyuncu ne yapar? | Arkadaki veri yapısı |
| :--- | :--- | :--- |
| **İstasyon** | Peronda sıradaki yolcular trene biner, telgraf haberleri akar, yeni vagon alınır. | `RingQueue` (`PlatformQueue`, `TelegraphFeed`), `ObjectPool` (`ArrayStack`) |
| **Yolculuk** | Tren rayda ilerler. Haydutlar kancayı keser, tren ikiye bölünür, oyuncu geri gelip vagonları kurtarır. | `DoublyLinkedList` (`SplitAfter`, `Concat`) |
| **Pazar** | Taşınan yük satılır, ürünler fiyata/ağırlığa göre sıralanır. | Insertion / Merge / Quick Sort |
| **Geliştirme** | Kanyona ray döşenip yeni şehir bağlanır, hatalı hamle Ctrl+Z ile geri alınır. | `ArrayStack` + `IEditorCommand` (`TrackEditHistory`, `UIScreenStack`) |

---

## 3. MVP (Kontroller ve Temel Mekanik)

### Şu an çalışan mekanikler (Sprint 1 + Sprint 2 + Sprint 3 + Sprint 4)

| Tuş | Ne yapar? | Kod tarafı |
| :--- | :--- | :--- |
| **W / S** | Treni ray üstünde ileri / geri sürer | `LocomotiveController` |
| **1** | Trenin sonuna Kargo Vagonu ekler (-1 Hız) | `AddLast` |
| **2** | Trenin sonuna Yolcu Vagonu ekler (+4 Koltuk, -1 Hız) | `AddLast` + `PassengerCapacity` |
| **3** | Kargo vagonlarının tam ortasına Zırhlı Vagon sokar (-2 Hız) | `InsertAfter` |
| **4** | Sondaki vagonu siler (Kargo / Yolcu) | `Remove` (sondan, O(1)) |
| **5** | Aradaki Zırhlı Vagonu söker (+2 Hız) | `Remove` (ortadan, O(1)) |
| **Q** | Haydut saldırısı: kanca kopar, tren ikiye bölünür | `SplitAfter` |
| **S ile geri yanaşma** | Kopan vagonlara değince tekrar bağlanır | `Concat` |
| **E** | İstasyon peronuna yeni yolcu gelir | `PlatformQueue.JoinPlatform` + `ObjectPool.Get` |
| **F** | İstasyondayken sıradaki yolcu trene biner | `PlatformQueue.TryBoardNext` + `ObjectPool.Release` |
| **A / D** | Otomatik gelen telgraf geçmişinde önceki / sonraki gezer | `TelegraphFeed` (`RingQueue` + C# `event`) |
| **Tab** | Ana Menü ve Kanyon Ray Editörünü açar / kapatır | `UIScreenStack` (`ArrayStack`) |
| **Esc / Backspace** | Menüde her zaman bir önceki ekrana döner | `UIScreenStack.Back` |
| **Space** *(Editörde)* | Kanyon karesine ray döşer / kaldırır | `SetTrackCommand` (`IEditorCommand`) |
| **Ctrl+Z / Ctrl+Y** *(Editörde)* | Ray hamlesini Geri Al / İleri Al | `TrackEditHistory` (`_undo` / `_redo`) |

**Temel kurallar:**
- Lokomotif tek başına **15 m/s** hızla gider; Kargo/Yolcu vagonu **-1**, Zırhlı vagon **-2** hız düşürür (min 5 m/s).
- Vagonlar arası mesafe **4 metre**; her vagon önündeki vagonu takip eder.
- Her Yolcu Vagonu **4 koltuk** kapasitesi açar; peronda **20 saniye** bekleyen yolcu `IsCancelled = true` bayrağı alır ve atlanır.
- Yolcu 3D modelleri yok edilmez (`Destroy` yok); `ArrayStack` tabanlı `ObjectPool` havuzunda tekrar kullanılır.
- 60m–100m arasında 3D Kanyon Geçidi vardır; Kanyon Ray Editöründe kesintisiz ray tamamlandığında (`RingQueue` BFS) 3D Demir Köprü kurulur ve **Kanyon Şehrine (110m)** ulaşılır.

### MVP'yi tamamlamak için kalanlar (Sprint 5–6)
- Pazar ekranı, altın ekonomisi ve 4 sıralama algoritması (Sprint 5)
- Zaman Pusulası (son 10 sn geri sarma — Ring Buffer), VIP yolcular (Min-Heap), rota bulma (BFS + Dijkstra) ve haydut saldırıları (Sprint 6)

---

## 4. Win / Lose Conditions (Kazanma / Kaybetme)

> ⚠️ Not: Bu koşullar slaytlarda açıkça tanımlanmadığı için ekibimizin tasarım kararıdır. Sprint 6'da oyuna eklenecektir.

**Kazanma:**
- Haritadaki son şehre (hedef istasyon) ulaşmak **ve**
- Pazarda hedef altın miktarına (ör. 1000 altın) ulaşmak.

**Kaybetme:**
- Haydutlar kopan vagonlardaki tüm yükü yağmalar, trende hiç kargo kalmaz **ve**
- Yeni vagon alacak kadar altın kalmaz (oyuna devam edilemez).

---

## 5. Visual and Auditory Style (Görsel ve İşitsel Stil)

**Görsel:**
- 3D izometrik kamera, Unity URP.
- Hazır, sade **low-poly** modeller (sıfırdan modelleme yapılmaz).
- 1887 bozkırı: toprak, kahverengi ve bej tonlar.
- Lokomotif "Black Devotion": siyah gövde, turuncu kabin.
- Kargo vagonu: petrol mavisi · Yolcu vagonu: yeşil (sarı pencereli) · Zırhlı vagon: koyu demir grisi.
- Bozkır İstasyonu (20m), Kanyon Geçidi & Demir Köprü (60m–100m) ve Kanyon Şehri (110m).

**İşitsel (planlanan):**
- Buhar düdüğü, tekerlek tıkırtısı, kanca kenetlenme sesi.
- Telgraf bip sesi, haydut saldırısında silah sesleri.
- Sesler ücretsiz hazır ses paketlerinden alınacaktır.

---

## 6. Out of Box (Kapsam Dışı Olanlar)

Bu projede **yapılmayacak** olanlar:
- Çok oyunculu (multiplayer) / online mod
- Sıfırdan 3D modelleme ve karakter animasyonu
- Gerçekçi fizik (raydan çıkma, devrilme simülasyonu)
- Hikâye ara sahneleri ve seslendirme
- Mobil / konsol sürümü
- Prosedürel (sonsuz) harita üretimi
- Uygulama içi satın alma

**Teknik kısıt (kapsam dışı değil, kural):** Oyun kodunda C#'ın hazır `Stack`, `Queue`, `LinkedList`, `PriorityQueue`, `List.Sort()` ve LINQ `OrderBy` kullanılmaz; hepsi elle yazılır ve birim testleriyle doğrulanır.
