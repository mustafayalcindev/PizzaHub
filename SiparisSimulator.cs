using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;

namespace PizzaDukkaniOtomasyon
{
    public static class SiparisSimulator
    {
        private static readonly Random rnd = new();

        private static readonly string[] Adlar =
        {
            "Ahmet", "Mehmet", "Mustafa", "Emre", "Can", "Burak", "Kerem", "Yusuf", "Mert", "Kaan",
            "Zeynep", "Elif", "Ayşe", "Fatma", "Merve", "Selin", "Buse", "Ece", "İrem", "Derya"
        };

        private static readonly string[] Soyadlar =
        {
            "Yılmaz", "Kaya", "Demir", "Çelik", "Şahin", "Yıldız", "Öztürk", "Aydın", "Arslan", "Doğan",
            "Kılıç", "Aslan", "Çetin", "Kara", "Koç", "Kurt", "Özkan", "Şimşek", "Polat", "Yalçın"
        };

        private static readonly string[] Mahalleler =
        {
            "Atatürk Mah.", "Cumhuriyet Mah.", "Fevzi Çakmak Mah.", "Kültür Mah.",
            "Bahçelievler Mah.", "Yeni Mah.", "Çamlıca Mah.", "Hürriyet Mah."
        };

        private static readonly string[] Sokaklar =
        {
            "Gül Sok.", "Lale Cad.", "Çınar Sok.", "Papatya Cad.",
            "İstiklal Cad.", "Vatan Sok.", "Barış Cad.", "Meşe Sok."
        };

        private static readonly string[] AdresBasliklari = { "Ev", "İş", "Yurt", "Ofis" };
        private static readonly string[] Platformlar = { "Yemeksepeti", "GetirYemek", "Trendyol Yemek" };

        public static string RastgeleSiparisOlustur()
        {
            string ad = Adlar[rnd.Next(Adlar.Length)];
            string soyad = Soyadlar[rnd.Next(Soyadlar.Length)];
            string tel = $"05{rnd.Next(30, 60)}{rnd.Next(1000000, 9999999)}";
            string baslik = AdresBasliklari[rnd.Next(AdresBasliklari.Length)];
            string acikAdres = $"{Mahalleler[rnd.Next(Mahalleler.Length)]} {Sokaklar[rnd.Next(Sokaklar.Length)]} No:{rnd.Next(1, 85)} D:{rnd.Next(1, 16)}";
            string platform = Platformlar[rnd.Next(Platformlar.Length)];

            // Stokta olan aktif ürünleri çek
            var dtUrunler = DbHelper.GetTable("SELECT UrunID, UrunAdi, Fiyat, StokAdedi FROM URUNLER WHERE AktifMi = 1 AND StokAdedi >= 2");
            if (dtUrunler.Rows.Count == 0)
                throw new Exception("Stokta yeterli ürün kalmadı! Önce ürün stoğu ekleyin.");

            // Müsait kurye ve ödeme türü çek
            var dtKurye = DbHelper.GetTable("SELECT TOP 1 KuryeID FROM KURYELER WHERE MusaitMi = 1 ORDER BY NEWID()");
            object kuryeId = dtKurye.Rows.Count > 0 ? dtKurye.Rows[0]["KuryeID"] : DBNull.Value;

            var dtOdeme = DbHelper.GetTable("SELECT TOP 1 OdemeTurID FROM ODEME_TURLERI ORDER BY NEWID()");
            int odemeTurId = dtOdeme.Rows.Count > 0 ? Convert.ToInt32(dtOdeme.Rows[0]["OdemeTurID"]) : 1;

            using var conn = DbHelper.GetConnection();
            conn.Open();
            using var tran = conn.BeginTransaction();

            try
            {
                // 1. Yeni rastgele müşteri ekle
                int musteriId;
                using (var cmd = new SqlCommand(
                    "INSERT INTO MUSTERILER (Ad, Soyad, Telefon) VALUES (@ad, @soyad, @tel); SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tran))
                {
                    cmd.Parameters.AddWithValue("@ad", ad);
                    cmd.Parameters.AddWithValue("@soyad", soyad);
                    cmd.Parameters.AddWithValue("@tel", tel);
                    musteriId = (int)cmd.ExecuteScalar()!;
                }

                // 2. Müşteriye rastgele adres ekle
                int adresId;
                using (var cmd = new SqlCommand(
                    "INSERT INTO MUSTERI_ADRESLERI (MusteriID, AdresBasligi, AcikAdres) VALUES (@mid, @baslik, @adres); SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tran))
                {
                    cmd.Parameters.AddWithValue("@mid", musteriId);
                    cmd.Parameters.AddWithValue("@baslik", baslik);
                    cmd.Parameters.AddWithValue("@adres", acikAdres);
                    adresId = (int)cmd.ExecuteScalar()!;
                }

                // 3. Paket Siparişi (SiparisTurID = 2) oluştur
                int siparisId;
                using (var cmd = new SqlCommand(@"
                    INSERT INTO SIPARISLER (MusteriID, KullaniciID, SiparisTurID, DurumID, MasaID, AdresID, KuryeID, KampanyaID, UygulananIndirimOrani)
                    VALUES (@mid, @kid, 2, 1, NULL, @adresId, @kuryeId, NULL, 0);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tran))
                {
                    cmd.Parameters.AddWithValue("@mid", musteriId);
                    cmd.Parameters.AddWithValue("@kid", Oturum.KullaniciID);
                    cmd.Parameters.AddWithValue("@adresId", adresId);
                    cmd.Parameters.AddWithValue("@kuryeId", kuryeId);
                    siparisId = (int)cmd.ExecuteScalar()!;
                }

                // 4. Rastgele 1 ile 3 arası farklı ürün ekle (Trigger stok düşüp tutarı hesaplayacak)
                int urunSayisi = rnd.Next(1, Math.Min(4, dtUrunler.Rows.Count + 1));
                var secilenIndexler = new HashSet<int>();
                while (secilenIndexler.Count < urunSayisi)
                    secilenIndexler.Add(rnd.Next(dtUrunler.Rows.Count));

                foreach (int idx in secilenIndexler)
                {
                    var uRow = dtUrunler.Rows[idx];
                    int urunId = Convert.ToInt32(uRow["UrunID"]);
                    decimal fiyat = Convert.ToDecimal(uRow["Fiyat"]);
                    int maxAdet = Math.Min(3, Convert.ToInt32(uRow["StokAdedi"]));
                    int adet = rnd.Next(1, maxAdet + 1);

                    using var detayCmd = new SqlCommand(
                        "INSERT INTO SIPARIS_DETAYLARI (SiparisID, UrunID, Adet, SatildigiFiyat) VALUES (@sid, @uid, @adet, @fiyat)", conn, tran);
                    detayCmd.Parameters.AddWithValue("@sid", siparisId);
                    detayCmd.Parameters.AddWithValue("@uid", urunId);
                    detayCmd.Parameters.AddWithValue("@adet", adet);
                    detayCmd.Parameters.AddWithValue("@fiyat", fiyat);
                    detayCmd.ExecuteNonQuery();
                }

                // 5. Trigger'ın hesapladığı tutarı okuyup ödemeyi kaydet
                decimal sonTutar;
                using (var tutarCmd = new SqlCommand("SELECT ToplamTutar FROM SIPARISLER WHERE SiparisID = @sid", conn, tran))
                {
                    tutarCmd.Parameters.AddWithValue("@sid", siparisId);
                    sonTutar = Convert.ToDecimal(tutarCmd.ExecuteScalar());
                }

                using (var odemeCmd = new SqlCommand(
                    "INSERT INTO ODEMELER (SiparisID, OdemeTurID, OdenenTutar) VALUES (@sid, @otid, @tutar)", conn, tran))
                {
                    odemeCmd.Parameters.AddWithValue("@sid", siparisId);
                    odemeCmd.Parameters.AddWithValue("@otid", odemeTurId);
                    odemeCmd.Parameters.AddWithValue("@tutar", sonTutar);
                    odemeCmd.ExecuteNonQuery();
                }

                tran.Commit();
                return $"🛵 [{platform}] Yeni Sipariş #{siparisId} • {ad} {soyad} ({baslik}: {acikAdres}) • {sonTutar:N2} TL";
            }
            catch
            {
                tran.Rollback();
                throw;
            }
        }
    }
}