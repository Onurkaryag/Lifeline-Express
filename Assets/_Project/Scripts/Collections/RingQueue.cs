using System;

namespace IronCaravan.Collections
{
    /* =========================================================================
       1. AŞAMA (SPRINT 1) - DAİRESEL DİZİ KUYRUĞU (RING QUEUE)
       -------------------------------------------------------------------------
       MANTIK: Ekmek fırını sırası gibidir.
       KURAL:  İlk gelen ilk ekmeği alır ve çıkar (FIFO - First In First Out).
       NEDEN DAİRESEL? Sıradan biri çıkınca arkadaki 1000 kişiyi kaydırmayız.
                       Sadece baş işaretçisini (head) bir yana kaydırırız (O(1)).
       NEREDE KULLANILACAK: Slayt 14 - İstasyonda yolcu sırası ve haydut dalgaları.
       ========================================================================= */
    public sealed class RingQueue<T>
    {
        private T[] _buffer; // Kuyruktaki elemanların durduğu dizi
        private int _head;   // Sıranın en başındaki (ekmeği ilk alacak) kişinin kutu numarası
        private int _tail;   // Sıraya yeni katılacak kişinin duracağı boş kutu numarası
        private int _count;  // Kuyrukta şu an toplam kaç kişi olduğu

        public int Count => _count;
        public int Capacity => _buffer.Length;
        public bool IsEmpty => _count == 0;

        // [HOCA DEĞİŞTİR DERSE]: Başlangıç sırası kapasitesini buradan ayarla (varsayılan 16)
        public RingQueue(int capacity = 16)
        {
            if (capacity < 1)
                capacity = 16;

            _buffer = new T[capacity];
            _head = 0;
            _tail = 0;
            _count = 0;
        }

        /* ---------------------------------------------------------------------
           ENQUEUE (Slayt 14): Sıranın en arkasına yeni birini ekler (O(1))
           --------------------------------------------------------------------- */
        public void Enqueue(T item)
        {
            // Kuyruk dolduysa kapasiteyi 2 katına çıkar
            if (_count == _buffer.Length)
            {
                Grow();
            }

            _buffer[_tail] = item;

            // [HOCA SORARSA]: "%" (mod alma) işareti ne işe yarar?
            // CEVAP: Dizi sonuna gelince duvar saati gibi tekrar 0'a (başa) dönmesini sağlar (Dairesel hareket).
            _tail = (_tail + 1) % _buffer.Length;
            _count++;
        }

        /* ---------------------------------------------------------------------
           DEQUEUE (Slayt 14): Sıranın başındakine ekmeği verir ve sıradan çıkarır (O(1))
           --------------------------------------------------------------------- */
        public T Dequeue()
        {
            if (_count == 0)
                throw new InvalidOperationException("Kuyruk boş, eleman çekilemez!");

            T item = _buffer[_head];
            _buffer[_head] = default; // Çıkan kişinin yerini temizle

            // Baş işaretçisini bir adım ileri kaydır (Dairesel olarak)
            _head = (_head + 1) % _buffer.Length;
            _count--;
            return item;
        }

        /* ---------------------------------------------------------------------
           TRYDEQUEUE: Güvenli çekme (Boşsa hata fırlatmaz, false döner)
           --------------------------------------------------------------------- */
        public bool TryDequeue(out T item)
        {
            if (_count == 0)
            {
                item = default;
                return false;
            }

            item = Dequeue();
            return true;
        }

        /* ---------------------------------------------------------------------
           PEEK: Sıranın en önündekine sadece bakar, sıradan çıkarmaz
           --------------------------------------------------------------------- */
        public T Peek()
        {
            if (_count == 0)
                throw new InvalidOperationException("Kuyruk boş!");

            return _buffer[_head];
        }

        /* ---------------------------------------------------------------------
           CLEAR: Kuyruğu tamamen boşaltır
           --------------------------------------------------------------------- */
        public void Clear()
        {
            Array.Clear(_buffer, 0, _buffer.Length);
            _head = 0;
            _tail = 0;
            _count = 0;
        }

        /* ---------------------------------------------------------------------
           GROW: Kapasite dolduğunda 2 katı büyüklükte yeni dizi açar ve sırayı düzeltir
           --------------------------------------------------------------------- */
        private void Grow()
        {
            int newCapacity = _buffer.Length * 2;
            T[] newBuffer = new T[newCapacity];

            // Dairesel döngüdeki kişileri yeni sıraya baştan sona düzgünce diz
            for (int i = 0; i < _count; i++)
            {
                newBuffer[i] = _buffer[(_head + i) % _buffer.Length];
            }

            _buffer = newBuffer;
            _head = 0;
            _tail = _count;
        }
    }
}
