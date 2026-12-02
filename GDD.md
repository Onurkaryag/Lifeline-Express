# Iron Caravan — Oyun Tasarım Dokümanı (GDD)

**Motor:** Unity 6 (URP) · **Dil:** C# · **Tür:** 3D izometrik tren sürme, ticaret ve hayatta kalma

---

## 1. High Concept

**Iron Caravan**, 1887 yılında büyük bir deprem sonrası birbirinden kopmuş bozkır şehirlerini bir buharlı trenle birbirine bağladığın 3D izometrik bir tren oyunudur. Oyuncu vagon zincirini yönetir, istasyonlarda yolcu ve yük alır, yolda haydutlara karşı kervanını korur ve pazarda ticaret yaparak büyür.

> Oyunun her mekaniği, bizim sıfırdan yazdığımız bir veri yapısıyla çalışır (vagon zinciri = Doubly Linked List, peron sırası = Queue, geri alma = Stack ...).

---

## 2. Core Loops (Temel Oyun Döngüsü)

```
İSTASYON  →  YOLCULUK  →  PAZAR  →  GELİŞTİRME  →  (tekrar İSTASYON)
```

| Adım | Oyuncu ne yapar? | Arkadaki veri yapısı |
| :--- | :--- | :--- |
| **İstasyon** | Peronda sıradaki yolcular trene biner, yeni vagon alınır. | `RingQueue` (FIFO kuyruk) |
| **Yolculuk** | Tren rayda ilerler. Haydutlar kancayı keser, tren ikiye bölünür, oyuncu geri gelip vagonları kurtarır. | `DoublyLinkedList` (`SplitAfter`, `Concat`) |
| **Pazar** | Taşınan yük satılır, ürünler fiyata/ağırlığa göre sıralanır. | Insertion / Merge / Quick Sort |
| **Geliştirme** | Kazanılan parayla yeni ray döşenir, hatalı hamle Ctrl+Z ile geri alınır. | `ArrayStack` + Command Pattern |

---

## 3. MVP (Kontroller ve Temel Mekanik)

### Şu an çalışan mekanikler (Sprint 1 + Sprint 2)

| Tuş | Ne yapar? | Kod tarafı |
| :--- | :--- | :--- |
| **W / S** | Treni ray üstünde ileri / geri sürer | `LocomotiveController` |
| **E** | Trenin sonuna kargo vagonu ekler | `AddLast` |
| **I** | Kargo vagonlarının tam ortasına zırhlı vagon sokar | `InsertAfter` |
| **X** | Sondaki vagonu siler | `Remove` (sondan) |
| **Z** | Aradaki zırhlı vagonu söker | `Remove` (ortadan, O(1)) |
| **K** | Haydut saldırısı: kanca kopar, tren ikiye bölünür | `SplitAfter` |
| **S ile geri yanaşma** | Kopan vagonlara değince tekrar bağlanır | `Concat` |

**Temel kurallar:**
- Lokomotif tek başına **15 m/s** hızla gider.
- Her kargo vagonu hızı **1** düşürür, zırhlı vagon **2** düşürür (en düşük hız 5 m/s).
- Vagonlar arası mesafe **4 metre**; her vagon önündeki vagonu takip eder.
- Vagonlar koparsa tren hafifler ve hızlanır.

### MVP'yi tamamlamak için kalanlar (Sprint 3–6)
- İstasyon peronu ve sıraya giren yolcular (Queue)
- Ray döşeme modu ve Ctrl+Z / Ctrl+Y (Stack + Command)
- Pazar ekranı ve sıralama algoritmaları
- Zaman Pusulası: son 10 saniyeyi geri sarma (Ring Buffer)
- VIP yolcular ve zamanlanmış olaylar (Min-Heap)
- Şehirler arası rota bulma (BFS + Dijkstra)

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
- Kargo vagonu: petrol mavisi · Zırhlı vagon: koyu demir grisi.
- Ahşap traversler, çelik raylar, yol kenarında telgraf direkleri.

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
