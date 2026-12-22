using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /* =========================================================================
       5. & 6. AŞAMA - 5 ŞEHİRLİ DENGELİ PAZAR, DİNAMİK NADİRLİK, TEK TEK SATIŞ
                       VE TÜM 5 ŞEHRİN SİPARİŞ GÖREVLERİ
       -------------------------------------------------------------------------
       SLAYT REFERANSI: Slayt 3 (Şehirleri canlandırma), Slayt 4 (Market),
                        Slayt 6 (MarketBoard) ve Slayt 17 (4 Sıralama).
       5 ŞEHİRLİ EKONOMİ (Tüm sayılar tam sayı):
         - 0: Değirmenköy -> Gıda ucuz  | Görev: Maden Paketi (Kömür, Bakır, Demir)
         - 1: Demirkaya   -> Maden ucuz | Görev: Gıda Paketi  (Buğday, Tuz, Baharat)
         - 2: Tuzovası    -> Tuz/Kömür/Bakır ucuz | Görev: İnşa Paketi (Buğday, Demir)
         - 3: İpekhan     -> Baharat/Buğday/Bakır | Görev: Kervan Paketi (Tuz, Kömür)
         - 4: Kömürtepe   -> Kömür/Demir/Tuz ucuz | Görev: Sanayi Paketi (Baharat, Bakır)
       ========================================================================= */

    public enum GoodCategory
    {
        Gida,  // Buğday, Tuz, Baharat
        Maden  // Kömür, Bakır, Demir
    }

    public enum CityId
    {
        Degirmenkoy = 0, // Tarım & Yel Değirmeni
        Demirkaya   = 1, // Demir & Dökümhane
        Tuzovasi    = 2, // Tuz Havuzları & Depo
        Ipekhan     = 3, // İpek & Altın Kervansaray
        Komurtepe   = 4  // Kömür Siloları & Sanayi
    }

    public struct MarketGood
    {
        public string Name;
        public GoodCategory Category;
        public int BasePrice;    // Üretildiği şehirdeki ucuz fiyat (Altın - tam sayı)
        public int Weight;       // Ağırlık (Ton - tam sayı)
        public int Rarity;       // Temel nadirlik derecesi (1..3)
        public CityId PurchasedAt; // Hangi şehirde satın alındı? (Aynı şehirde al-sat görev hilesini engeller!)

        public MarketGood(string name, GoodCategory category, int basePrice, int weight, int rarity, CityId purchasedAt = CityId.Degirmenkoy)
        {
            Name = name;
            Category = category;
            BasePrice = basePrice;
            Weight = weight;
            Rarity = rarity;
            PurchasedAt = purchasedAt;
        }

        public int Price => BasePrice;
        public float ValuePerWeight => Weight > 0 ? (float)BasePrice / Weight : Price;
    }

    public sealed class MarketBoard
    {
        private struct PurchaseRecord
        {
            public string GoodName;
            public int PaidPrice;
        }

        private struct SaleRecord
        {
            public MarketGood Item; // Geldiği orijinal şehir (PurchasedAt) korunur!
            public CityId SoldAt;
            public int EarnedGold;
        }

        // [HOCA DEĞİŞTİR DERSE]: Vagon fiyatları ve görev ödülü sabitleri (tam sayı)
        public const int PassengerWagonCost = 50;
        public const int CargoWagonCost = 80;
        public const int ArmoredWagonCost = 120;
        public const int PassengerTicketReward = 30;
        public const int OrderCompletionBonus = 100;
        public const int TotalCityCount = 5;

        private readonly MarketGood[] _marketItems;
        private readonly int _marketCount;

        private readonly MarketGood[] _inventory = new MarketGood[128];
        private int _inventoryCount = 0;

        // Yanlışlıkla alınan ürünü kuruşu kuruşuna iade etmek için kendi ArrayStack'imiz
        private readonly ArrayStack<PurchaseRecord> _purchaseHistory = new ArrayStack<PurchaseRecord>(128);
        // Görevi almadan yanlışlıkla satılan başka şehir mallarını sattığın kadar geri almak için ArrayStack!
        private readonly ArrayStack<SaleRecord> _saleHistory = new ArrayStack<SaleRecord>(128);

        // Sol alttaki Kasa kutusunda son 4 altın hareketini göstermek için sabit dizi (Zero-GC)
        private readonly string[] _goldLog = new string[4];
        private int _goldLogCount = 0;

        // 5 Şehir için kilit/kabul/ödül durumu (Zero-GC sabit diziler)
        // Oyun başında sadece en yakın 2 komşu şehir görevi (Demirkaya & Tuzovası) açık!
        private readonly bool[] _orderUnlocked = new bool[TotalCityCount];
        private readonly bool[] _orderAccepted = new bool[TotalCityCount];
        private readonly bool[] _bonusPaid = new bool[TotalCityCount];

        public int Gold { get; private set; }
        public int GoldLogCount => _goldLogCount;
        public string GetGoldLog(int index) => _goldLog[index];

        // 0: Değirmenköy Maden Paketi (1 Kömür + 1 Bakır + 1 Demir)
        public int DeliveredCoal { get; private set; }
        public int DeliveredCopper { get; private set; }
        public int DeliveredIron { get; private set; }

        // 1: Demirkaya Gıda Paketi (1 Buğday + 1 Tuz + 1 Baharat)
        public int DeliveredWheat { get; private set; }
        public int DeliveredSalt { get; private set; }
        public int DeliveredSpice { get; private set; }

        // 2: Tuzovası İnşa Paketi (2 Buğday + 2 Demir = 12 Ton -> 2. Kargo Vagonu teşviki!)
        public int TuzovasiWheat { get; private set; }
        public int TuzovasiIron { get; private set; }

        // 3: İpekhan Kervan Paketi (2 Tuz + 2 Kömür = 14 Ton -> 2 Kargo Vagonu!)
        public int IpekhanSalt { get; private set; }
        public int IpekhanCoal { get; private set; }

        // 4: Kömürtepe Sanayi Paketi (2 Baharat + 3 Bakır + 1 Demir = 15 Ton -> 2 Kargo Vagonu!)
        public int KomurtepeSpice { get; private set; }
        public int KomurtepeCopper { get; private set; }
        public int KomurtepeIron { get; private set; }

        public bool IsDegirmenkoyOrderAccepted => _orderAccepted[(int)CityId.Degirmenkoy];
        public bool IsDemirkayaOrderAccepted   => _orderAccepted[(int)CityId.Demirkaya];
        public bool IsTuzovasiOrderAccepted    => _orderAccepted[(int)CityId.Tuzovasi];
        public bool IsIpekhanOrderAccepted     => _orderAccepted[(int)CityId.Ipekhan];
        public bool IsKomurtepeOrderAccepted   => _orderAccepted[(int)CityId.Komurtepe];

        public bool IsDegirmenkoyRevived => DeliveredCoal >= 1 && DeliveredCopper >= 1 && DeliveredIron >= 1;
        public bool IsDemirkayaRevived   => DeliveredWheat >= 1 && DeliveredSalt >= 1 && DeliveredSpice >= 1;
        public bool IsTuzovasiRevived    => TuzovasiWheat >= 2 && TuzovasiIron >= 2;
        public bool IsIpekhanRevived     => IpekhanSalt >= 2 && IpekhanCoal >= 2;
        public bool IsKomurtepeRevived   => KomurtepeSpice >= 2 && KomurtepeCopper >= 3 && KomurtepeIron >= 1;

        public int RevivedCityCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < TotalCityCount; i++)
                    if (IsCityRevived((CityId)i)) count++;
                return count;
            }
        }

        public bool IsAllCitiesRevived => RevivedCityCount == TotalCityCount;

        public int MarketCount => _marketCount;
        public int InventoryCount => _inventoryCount;
        public int UndoableSaleCount => _saleHistory.Count;
        public void ClearSaleHistory() => _saleHistory.Clear();

        public MarketBoard(int startingGold = 100)
        {
            Gold = startingGold;

            // Oyun başlangıcında Değirmenköy'den ulaşılabilen en yakın 2 şehrin görevi açık!
            _orderUnlocked[(int)CityId.Demirkaya] = true;
            _orderUnlocked[(int)CityId.Tuzovasi]  = true;

            _marketItems = new MarketGood[]
            {
                new MarketGood("Buğday",  GoodCategory.Gida,  15, 4, 1),
                new MarketGood("Tuz",     GoodCategory.Gida,  20, 3, 2),
                new MarketGood("Baharat", GoodCategory.Gida,  40, 2, 3),
                new MarketGood("Kömür",   GoodCategory.Maden, 20, 4, 1),
                new MarketGood("Bakır",   GoodCategory.Maden, 30, 3, 2),
                new MarketGood("Demir",   GoodCategory.Maden, 50, 2, 3)
            };
            _marketCount = _marketItems.Length;
        }

        public MarketGood GetMarketItem(int index) => _marketItems[index];
        public MarketGood GetInventoryItem(int index) => _inventory[index];

        public int TotalInventoryWeight
        {
            get
            {
                int total = 0;
                int limit = _inventoryCount < _inventory.Length ? _inventoryCount : _inventory.Length;
                for (int i = 0; i < limit; i++)
                    total += _inventory[i].Weight;
                return total;
            }
        }

        public bool IsOrderUnlocked(CityId city) => _orderUnlocked[(int)city];
        public bool IsOrderAccepted(CityId city) => _orderAccepted[(int)city];

        // Bir şehre ulaşıldığında o şehre komşu en yakın 2 şehrin görevini otomatik açar!
        public int UnlockNeighborsOf(CityId arrivedCity, out CityId firstNewlyUnlocked)
        {
            firstNewlyUnlocked = arrivedCity;
            int newlyUnlockedCount = 0;

            CityId n1, n2;
            switch (arrivedCity)
            {
                case CityId.Degirmenkoy: n1 = CityId.Demirkaya;   n2 = CityId.Tuzovasi;  break;
                case CityId.Demirkaya:   n1 = CityId.Degirmenkoy; n2 = CityId.Komurtepe; break;
                case CityId.Tuzovasi:    n1 = CityId.Degirmenkoy; n2 = CityId.Ipekhan;   break;
                case CityId.Ipekhan:     n1 = CityId.Tuzovasi;    n2 = CityId.Komurtepe; break;
                default:                 n1 = CityId.Demirkaya;   n2 = CityId.Ipekhan;   break;
            }

            if (TryUnlockCity(n1)) { if (newlyUnlockedCount == 0) firstNewlyUnlocked = n1; newlyUnlockedCount++; }
            if (TryUnlockCity(n2)) { if (newlyUnlockedCount == 0) firstNewlyUnlocked = n2; newlyUnlockedCount++; }
            return newlyUnlockedCount;
        }

        private bool TryUnlockCity(CityId city)
        {
            int idx = (int)city;
            if (_orderUnlocked[idx]) return false;
            _orderUnlocked[idx] = true;
            return true;
        }

        public bool IsCityRevived(CityId city)
        {
            return city switch
            {
                CityId.Degirmenkoy => IsDegirmenkoyRevived,
                CityId.Demirkaya   => IsDemirkayaRevived,
                CityId.Tuzovasi    => IsTuzovasiRevived,
                CityId.Ipekhan     => IsIpekhanRevived,
                CityId.Komurtepe   => IsKomurtepeRevived,
                _                  => false
            };
        }

        public static string GetCityName(CityId city)
        {
            return city switch
            {
                CityId.Degirmenkoy => "Değirmenköy",
                CityId.Demirkaya   => "Demirkaya",
                CityId.Tuzovasi    => "Tuzovası",
                CityId.Ipekhan     => "İpekhan",
                CityId.Komurtepe   => "Kömürtepe",
                _                  => "Bozkır"
            };
        }

        public string GetCityOrderTitle(CityId city)
        {
            return city switch
            {
                CityId.Degirmenkoy => "Değirmenköy (Maden)",
                CityId.Demirkaya   => "Demirkaya (Gıda)",
                CityId.Tuzovasi    => "Tuzovası (İnşa)",
                CityId.Ipekhan     => "İpekhan (Kervan)",
                CityId.Komurtepe   => "Kömürtepe (Sanayi)",
                _                  => "Şehir Görevi"
            };
        }

        public string GetCityOrderProgress(CityId city)
        {
            return city switch
            {
                CityId.Degirmenkoy => $"Kömür {DeliveredCoal}/1 · Bakır {DeliveredCopper}/1 · Demir {DeliveredIron}/1 (9t)",
                CityId.Demirkaya   => $"Buğday {DeliveredWheat}/1 · Tuz {DeliveredSalt}/1 · Baharat {DeliveredSpice}/1 (9t)",
                CityId.Tuzovasi    => $"Buğday {TuzovasiWheat}/2 · Demir {TuzovasiIron}/2 (12t · 2 Vagon!)",
                CityId.Ipekhan     => $"Tuz {IpekhanSalt}/2 · Kömür {IpekhanCoal}/2 (14t · 2 Vagon!)",
                CityId.Komurtepe   => $"Baharat {KomurtepeSpice}/2 · Bakır {KomurtepeCopper}/3 · Demir {KomurtepeIron}/1 (15t!)",
                _                  => ""
            };
        }

        // Oyuncuya sol alt görev kartında "Nereden alıp nereye satacağım?" sorusunu 1 cümlede açıklar!
        public static string GetCityOrderHowTo(CityId city)
        {
            return city switch
            {
                CityId.Demirkaya   => "Değirmenköy'den ucuz Gıda al → Demirkaya'da sat!",
                CityId.Tuzovasi    => "Değirmenköy'den 2 Buğday, Demirkaya'dan 2 Demir getir → Tuzovası'nda sat!",
                CityId.Degirmenkoy => "Demirkaya'dan ucuz Maden al → Değirmenköy'de sat!",
                CityId.Ipekhan     => "Tuzovası'ndan 2 Tuz + 2 Kömür (14t) getir → İpekhan'da sat!",
                CityId.Komurtepe   => "İpekhan'dan Baharat/Bakır, Demirkaya'dan Demir getir → Kömürtepe'de sat!",
                _                  => "Ucuz ürünleri başka şehirden getirip hedef şehirde sat!"
            };
        }

        // Ortak kasa işlemleri (vagon alımı, hurda iadesi, yolcu bileti geliri)
        public bool TrySpendGold(int amount, string reason = "Harcama")
        {
            if (amount <= 0) return true;
            if (Gold < amount) return false;
            Gold -= amount;
            RecordGoldLog($"<color=#ff8877><b>-{amount} Altın</b></color>  ({reason})");
            return true;
        }

        public void AddGold(int amount, string reason = "Gelir")
        {
            if (amount <= 0) return;
            Gold += amount;
            RecordGoldLog($"<color=#66ff88><b>+{amount} Altın</b></color>  ({reason})");
        }

        private void RecordGoldLog(string entry)
        {
            for (int i = _goldLog.Length - 1; i > 0; i--)
                _goldLog[i] = _goldLog[i - 1];
            _goldLog[0] = entry;
            if (_goldLogCount < _goldLog.Length) _goldLogCount++;
        }

        // Oyuncu 5 şehrin herhangi birinin görevini tıklayarak kabul edebilir
        public void AcceptOrder(CityId city)
        {
            _orderAccepted[(int)city] = true;
        }

        public int CountInInventory(string goodName)
        {
            int count = 0;
            for (int i = 0; i < _inventoryCount; i++)
            {
                if (_inventory[i].Name == goodName) count++;
            }
            return count;
        }

        public bool IsNeededForOrder(string goodName)
        {
            return goodName switch
            {
                "Buğday"  => (IsDemirkayaOrderAccepted && DeliveredWheat < 1) || (IsTuzovasiOrderAccepted && TuzovasiWheat < 2),
                "Tuz"     => (IsDemirkayaOrderAccepted && DeliveredSalt < 1)  || (IsIpekhanOrderAccepted && IpekhanSalt < 2),
                "Baharat" => (IsDemirkayaOrderAccepted && DeliveredSpice < 1) || (IsKomurtepeOrderAccepted && KomurtepeSpice < 2),
                "Kömür"   => (IsDegirmenkoyOrderAccepted && DeliveredCoal < 1) || (IsIpekhanOrderAccepted && IpekhanCoal < 2),
                "Bakır"   => (IsDegirmenkoyOrderAccepted && DeliveredCopper < 1) || (IsKomurtepeOrderAccepted && KomurtepeCopper < 3),
                "Demir"   => (IsDegirmenkoyOrderAccepted && DeliveredIron < 1) || (IsTuzovasiOrderAccepted && TuzovasiIron < 2) || (IsKomurtepeOrderAccepted && KomurtepeIron < 1),
                _         => false
            };
        }

        // Bu mal bu şehirde mi üretiliyor? (5 şehrin kendine has ucuz/pahalı ekonomisi!)
        public bool IsCheapAt(MarketGood good, CityId city)
        {
            return city switch
            {
                CityId.Degirmenkoy => good.Category == GoodCategory.Gida,
                CityId.Demirkaya   => good.Category == GoodCategory.Maden,
                CityId.Tuzovasi    => good.Name == "Tuz" || good.Name == "Kömür" || good.Name == "Bakır",
                CityId.Ipekhan     => good.Name == "Baharat" || good.Name == "Buğday" || good.Name == "Bakır",
                CityId.Komurtepe   => good.Name == "Kömür" || good.Name == "Demir" || good.Name == "Tuz",
                _                  => good.Category == GoodCategory.Gida
            };
        }

        // Şehre göre güncel fiyat: Üretildiği yerde 1x (Ucuz), üretilmediği yerde 2x (Pahalı)!
        public int GetPriceAt(MarketGood good, CityId city)
        {
            return IsCheapAt(good, city) ? good.BasePrice : good.BasePrice * 2;
        }

        /* ---------------------------------------------------------------------
           ŞEHRE GÖRE DİNAMİK NADİRLİK (1: Bol/Yaygın, 2: Nadir, 3: Çok Nadir):
           Üretildiği şehirde bol olduğu için nadirliği düşüktür (1-2);
           dışarıdan gelen ürün nadir olduğu için yüksektir (2-3)!
           --------------------------------------------------------------------- */
        public int GetRarityAt(MarketGood good, CityId city)
        {
            if (IsCheapAt(good, city))
                return good.Rarity >= 3 ? 2 : 1;
            return good.Rarity == 1 ? 2 : 3;
        }

        /* ---------------------------------------------------------------------
           SLAYT 17: PAZAR TABLOSU SIRALAMALARI -> MERGE SORT (Kararlı / Stable)
           --------------------------------------------------------------------- */
        public void SortByPrice(CityId city)
        {
            CustomSorts.MergeSort(_marketItems, _marketCount, (a, b) => GetPriceAt(a, city).CompareTo(GetPriceAt(b, city)));
        }

        public void SortByWeight()
        {
            CustomSorts.MergeSort(_marketItems, _marketCount, (a, b) => a.Weight.CompareTo(b.Weight));
        }

        public void SortByRarityDescending(CityId city)
        {
            CustomSorts.MergeSort(_marketItems, _marketCount, (a, b) => GetRarityAt(b, city).CompareTo(GetRarityAt(a, city)));
        }

        /* ---------------------------------------------------------------------
           SLAYT 17: ENVANTERE TEK TEK MAL EKLEME -> INSERTION SORT (O(n))
           --------------------------------------------------------------------- */
        public bool BuyGood(int marketIndex, int maxCargoWeight, CityId city)
        {
            if (marketIndex < 0 || marketIndex >= _marketCount) return false;
            if (_inventoryCount >= _inventory.Length) return false;

            MarketGood item = _marketItems[marketIndex];
            int priceHere = GetPriceAt(item, city);

            if (Gold < priceHere) return false;
            if (TotalInventoryWeight + item.Weight > maxCargoWeight) return false;

            Gold -= priceHere;
            RecordGoldLog($"<color=#ff8877><b>-{priceHere} Altın</b></color>  ({item.Name} alımı)");
            item.PurchasedAt = city; // Alındığı şehri damgala (aynı şehirde al-sat hilesini kapatır!)
            _inventory[_inventoryCount++] = item;
            _purchaseHistory.Push(new PurchaseRecord { GoodName = item.Name, PaidPrice = priceHere });

            CustomSorts.InsertionSort(_inventory, _inventoryCount, (a, b) => a.BasePrice.CompareTo(b.BasePrice));
            return true;
        }

        /* ---------------------------------------------------------------------
           TEK TEK SATIŞ: Oyuncu çantasındaki belirli bir ürünü tek başına satabilir!
           --------------------------------------------------------------------- */
        public bool SellOneGood(string goodName, CityId city, out int earnedGold, out bool bonusAwarded)
        {
            earnedGold = 0;
            bonusAwarded = false;

            int foundIndex = -1;
            for (int i = _inventoryCount - 1; i >= 0; i--)
            {
                if (_inventory[i].Name == goodName)
                {
                    foundIndex = i;
                    break;
                }
            }

            if (foundIndex == -1) return false;

            MarketGood item = _inventory[foundIndex];
            for (int j = foundIndex; j < _inventoryCount - 1; j++)
                _inventory[j] = _inventory[j + 1];
            _inventoryCount--;

            earnedGold = GetPriceAt(item, city);
            Gold += earnedGold;
            RecordGoldLog($"<color=#66ff88><b>+{earnedGold} Altın</b></color>  ({item.Name} satışı)");

            bool countedForOrder = ApplyOrderDelivery(item, city, out bonusAwarded);
            if (bonusAwarded)
            {
                Gold += OrderCompletionBonus;
                earnedGold += OrderCompletionBonus;
                RecordGoldLog($"<color=#ffdd55><b>+{OrderCompletionBonus} Altın</b></color>  ({GetCityName(city)} Görev Ödülü!)");
            }
            else if (!countedForOrder && item.PurchasedAt != city)
            {
                // Başka şehirden getirilip göreve sayılmadan satılan malı aynı fiyattan geri alabilme hakkı (ArrayStack!)
                _saleHistory.Push(new SaleRecord { Item = item, SoldAt = city, EarnedGold = earnedGold });
            }

            return true;
        }

        /* ---------------------------------------------------------------------
           SON SATIŞI GERİ AL (ArrayStack LIFO — Sattığın kadar & aynı fiyattan!)
           Görevi almadan yanlışlıkla sattığın başka şehir mallarını çantaya geri koyar.
           --------------------------------------------------------------------- */
        public bool UndoLastSale(int maxCargoWeight, CityId currentCity, out string restoredName, out int paidGold)
        {
            restoredName = null;
            paidGold = 0;

            if (_saleHistory.Count == 0) return false;

            SaleRecord last = _saleHistory.Peek();
            if (last.SoldAt != currentCity) return false;
            if (_inventoryCount >= _inventory.Length) return false;
            if (Gold < last.EarnedGold) return false;
            if (TotalInventoryWeight + last.Item.Weight > maxCargoWeight) return false;

            _saleHistory.TryPop(out last);
            Gold -= last.EarnedGold;
            _inventory[_inventoryCount++] = last.Item;
            CustomSorts.InsertionSort(_inventory, _inventoryCount, (a, b) => a.BasePrice.CompareTo(b.BasePrice));

            restoredName = last.Item.Name;
            paidGold = last.EarnedGold;
            RecordGoldLog($"<color=#ffbb66><b>-{paidGold} Altın</b></color>  ({restoredName} satışı geri alındı)");
            return true;
        }

        /* ---------------------------------------------------------------------
           SON ALIMI İPTAL ET / İADE ET (ArrayStack LIFO)
           --------------------------------------------------------------------- */
        public bool RefundLastGood(out string refundedName, out int refundedGold)
        {
            if (!_purchaseHistory.TryPop(out PurchaseRecord last))
            {
                refundedName = null;
                refundedGold = 0;
                return false;
            }

            for (int i = _inventoryCount - 1; i >= 0; i--)
            {
                if (_inventory[i].Name == last.GoodName)
                {
                    for (int j = i; j < _inventoryCount - 1; j++)
                        _inventory[j] = _inventory[j + 1];
                    _inventoryCount--;
                    break;
                }
            }

            Gold += last.PaidPrice;
            RecordGoldLog($"<color=#66ffcc><b>+{last.PaidPrice} Altın</b></color>  ({last.GoodName} iade)");
            refundedName = last.GoodName;
            refundedGold = last.PaidPrice;
            return true;
        }

        /* ---------------------------------------------------------------------
           SLAYT 17: AUTO-LOAD (Greedy) -> Bulunulan şehirde UCUZ olan en kârlı
           ürünleri HybridQuickSort ile sıralayıp otomatik yükler!
           --------------------------------------------------------------------- */
        public int AutoLoadGreedy(int maxCargoWeight, CityId city)
        {
            MarketGood[] ranked = new MarketGood[_marketCount];
            int cheapCount = 0;

            for (int i = 0; i < _marketCount; i++)
            {
                if (IsCheapAt(_marketItems[i], city))
                    ranked[cheapCount++] = _marketItems[i];
            }

            CustomSorts.HybridQuickSort(ranked, cheapCount, (a, b) => b.ValuePerWeight.CompareTo(a.ValuePerWeight));

            int boughtCount = 0;

            // 1. Tur: Çantada henüz bulunmayan ucuz ürünlerden birer tane yükle (kâr/ton sırasına göre)
            for (int i = 0; i < cheapCount; i++)
            {
                MarketGood candidate = ranked[i];
                int priceHere = GetPriceAt(candidate, city);

                if (CountInInventory(candidate.Name) == 0 &&
                    _inventoryCount < _inventory.Length &&
                    Gold >= priceHere &&
                    TotalInventoryWeight + candidate.Weight <= maxCargoWeight)
                {
                    Gold -= priceHere;
                    RecordGoldLog($"<color=#ff8877><b>-{priceHere} Altın</b></color>  ({candidate.Name} Auto-Load)");
                    candidate.PurchasedAt = city;
                    _inventory[_inventoryCount++] = candidate;
                    _purchaseHistory.Push(new PurchaseRecord { GoodName = candidate.Name, PaidPrice = priceHere });
                    CustomSorts.InsertionSort(_inventory, _inventoryCount, (a, b) => a.BasePrice.CompareTo(b.BasePrice));
                    boughtCount++;
                }
            }

            // 2. Tur: Hâlâ yer varsa (örn. 2 Kargo Vagonu = 20 Ton) görevde lazım olan veya en kârlı ucuz mallardan doldur!
            bool addedMore = true;
            while (addedMore && _inventoryCount < _inventory.Length)
            {
                addedMore = false;
                for (int i = 0; i < cheapCount && _inventoryCount < _inventory.Length; i++)
                {
                    MarketGood candidate = ranked[i];
                    int priceHere = GetPriceAt(candidate, city);
                    if (_inventoryCount < _inventory.Length &&
                        Gold >= priceHere &&
                        TotalInventoryWeight + candidate.Weight <= maxCargoWeight &&
                        (IsNeededForOrder(candidate.Name) || boughtCount == 0))
                    {
                        Gold -= priceHere;
                        RecordGoldLog($"<color=#ff8877><b>-{priceHere} Altın</b></color>  ({candidate.Name} Auto-Load)");
                        candidate.PurchasedAt = city;
                        _inventory[_inventoryCount++] = candidate;
                        _purchaseHistory.Push(new PurchaseRecord { GoodName = candidate.Name, PaidPrice = priceHere });
                        CustomSorts.InsertionSort(_inventory, _inventoryCount, (a, b) => a.BasePrice.CompareTo(b.BasePrice));
                        boughtCount++;
                        addedMore = true;
                    }
                }
            }

            return boughtCount;
        }

        public int SellAllGoods(CityId city, out int orderItemsDelivered)
        {
            int totalEarned = 0;
            orderItemsDelivered = 0;

            while (_inventoryCount > 0)
            {
                string name = _inventory[_inventoryCount - 1].Name;
                if (SellOneGood(name, city, out int earned, out _))
                {
                    totalEarned += earned;
                    orderItemsDelivered++;
                }
            }

            _purchaseHistory.Clear();
            return totalEarned;
        }

        // Seçenek A (Ölüm Cezası): Altın almaz; haydutlar sadece kargo vagonundaki malları yağmalar!
        public int LootAllCargo()
        {
            int lostCount = _inventoryCount;
            _inventoryCount = 0;
            _purchaseHistory.Clear();
            if (lostCount > 0)
            {
                RecordGoldLog($"<color=#ff7766><b>Kargo Yağmalandı</b></color> ({lostCount} mal kaybedildi)");
            }
            return lostCount;
        }

        private bool ApplyOrderDelivery(MarketGood item, CityId city, out bool bonusAwarded)
        {
            bonusAwarded = false;
            int idx = (int)city;
            if (!_orderAccepted[idx]) return false;

            // MANTIK KURALI: Aynı şehirde satın alınan mal o şehrin siparişine SAYILMAZ!
            // Gerçek ticaret için malın başka bir şehirden trenle taşınmış olması gerekir!
            if (item.PurchasedAt == city) return false;

            bool counted = false;
            switch (city)
            {
                case CityId.Degirmenkoy:
                    if (item.Name == "Kömür")        { DeliveredCoal++;   counted = true; }
                    else if (item.Name == "Bakır")   { DeliveredCopper++; counted = true; }
                    else if (item.Name == "Demir")   { DeliveredIron++;   counted = true; }
                    break;

                case CityId.Demirkaya:
                    if (item.Name == "Buğday")       { DeliveredWheat++;  counted = true; }
                    else if (item.Name == "Tuz")     { DeliveredSalt++;   counted = true; }
                    else if (item.Name == "Baharat") { DeliveredSpice++;  counted = true; }
                    break;

                case CityId.Tuzovasi:
                    if (item.Name == "Buğday")       { TuzovasiWheat++;   counted = true; }
                    else if (item.Name == "Demir")   { TuzovasiIron++;    counted = true; }
                    break;

                case CityId.Ipekhan:
                    if (item.Name == "Tuz")          { IpekhanSalt++;     counted = true; }
                    else if (item.Name == "Kömür")   { IpekhanCoal++;     counted = true; }
                    break;

                case CityId.Komurtepe:
                    if (item.Name == "Baharat")      { KomurtepeSpice++;  counted = true; }
                    else if (item.Name == "Bakır")   { KomurtepeCopper++; counted = true; }
                    else if (item.Name == "Demir")   { KomurtepeIron++;   counted = true; }
                    break;
            }

            if (IsCityRevived(city) && !_bonusPaid[idx])
            {
                _bonusPaid[idx] = true;
                bonusAwarded = true;
            }

            return counted;
        }
    }
}
