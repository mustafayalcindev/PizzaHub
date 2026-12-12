using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace PizzaDukkaniOtomasyon
{
    public class YeniSiparisForm : Form
    {
        private ComboBox cmbMusteri = null!, cmbSiparisTuru = null!, cmbMasa = null!, cmbAdres = null!, cmbKurye = null!, cmbKampanya = null!, cmbOdemeTuru = null!;
        private ComboBox cmbUrun = null!;
        private NumericUpDown nudAdet = null!;
        private DataGridView dgvSepet = null!;
        private Label lblToplam = null!;
        private DataTable dtSepet = new DataTable();

        public YeniSiparisForm()
        {
            ArayuzuKur();
            SepetTablosuHazirla();
            VerileriYukle();
        }

        private void ArayuzuKur()
        {
            this.Text = "Yeni Sipariş Oluştur";
            this.Size = new Size(760, 560);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            int y = 15;
            EkleLabel("Müşteri:", 15, y);
            cmbMusteri = new ComboBox { Location = new Point(120, y - 3), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbMusteri.SelectedIndexChanged += (s, e) => MusteriAdresleriniYukle();

            EkleLabel("Sipariş Türü:", 370, y);
            cmbSiparisTuru = new ComboBox { Location = new Point(475, y - 3), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbSiparisTuru.SelectedIndexChanged += (s, e) => TurAlanlariniAyarla();

            y += 38;
            EkleLabel("Masa:", 15, y);
            cmbMasa = new ComboBox { Location = new Point(120, y - 3), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };

            EkleLabel("Adres (Paket):", 370, y);
            cmbAdres = new ComboBox { Location = new Point(475, y - 3), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };

            y += 38;
            EkleLabel("Kurye (Paket):", 15, y);
            cmbKurye = new ComboBox { Location = new Point(120, y - 3), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };

            EkleLabel("Kampanya:", 370, y);
            cmbKampanya = new ComboBox { Location = new Point(475, y - 3), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbKampanya.SelectedIndexChanged += (s, e) => ToplamiGuncelle();

            y += 38;
            EkleLabel("Ödeme Türü:", 15, y);
            cmbOdemeTuru = new ComboBox { Location = new Point(120, y - 3), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };

            // Sepete ürün ekleme satırı
            y += 45;
            EkleLabel("Ürün Seç:", 15, y);
            cmbUrun = new ComboBox { Location = new Point(120, y - 3), Width = 310, DropDownStyle = ComboBoxStyle.DropDownList };
            nudAdet = new NumericUpDown { Location = new Point(440, y - 3), Width = 65, Minimum = 1, Maximum = 50, Value = 1 };

            var btnSepeteEkle = new Button
            {
                Text = "Sepete Ekle",
                Location = new Point(515, y - 5),
                Width = 100,
                Height = 28,
                BackColor = Color.SteelBlue,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnSepeteEkle.Click += BtnSepeteEkle_Click;

            var btnSepetSil = new Button { Text = "Satır Sil", Location = new Point(625, y - 5), Width = 90, Height = 28 };
            btnSepetSil.Click += (s, e) =>
            {
                if (dgvSepet.CurrentRow != null)
                {
                    dgvSepet.Rows.RemoveAt(dgvSepet.CurrentRow.Index);
                    ToplamiGuncelle();
                }
            };

            // Sepet grid
            dgvSepet = new DataGridView
            {
                Location = new Point(15, y + 35),
                Size = new Size(710, 220),
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };

            lblToplam = new Label
            {
                Text = "Tahmini Toplam: 0,00 TL",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Location = new Point(15, 470),
                AutoSize = true
            };

            var btnKaydet = new Button
            {
                Text = "Siparişi Onayla ve Kaydet",
                Location = new Point(505, 462),
                Width = 220,
                Height = 38,
                BackColor = Color.FromArgb(46, 125, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnKaydet.Click += BtnKaydet_Click;

            this.Controls.AddRange(new Control[]
            {
                cmbMusteri, cmbSiparisTuru, cmbMasa, cmbAdres, cmbKurye, cmbKampanya, cmbOdemeTuru,
                cmbUrun, nudAdet, btnSepeteEkle, btnSepetSil, dgvSepet, lblToplam, btnKaydet
            });
        }

        private void EkleLabel(string metin, int x, int y)
        {
            this.Controls.Add(new Label { Text = metin, Location = new Point(x, y), AutoSize = true });
        }

        private void SepetTablosuHazirla()
        {
            dtSepet.Columns.Add("UrunID", typeof(int));
            dtSepet.Columns.Add("UrunAdi", typeof(string));
            dtSepet.Columns.Add("BirimFiyat", typeof(decimal));
            dtSepet.Columns.Add("Adet", typeof(int));
            dtSepet.Columns.Add("AraToplam", typeof(decimal));
            dgvSepet.DataSource = dtSepet;
        }

        private void VerileriYukle()
        {
            cmbMusteri.DataSource = DbHelper.GetTable("SELECT MusteriID, Ad + ' ' + Soyad + ' (' + Telefon + ')' AS AdSoyad FROM MUSTERILER ORDER BY MusteriID");
            cmbMusteri.DisplayMember = "AdSoyad";
            cmbMusteri.ValueMember = "MusteriID";

            cmbSiparisTuru.DataSource = DbHelper.GetTable("SELECT SiparisTurID, TurAdi FROM SIPARIS_TURLERI ORDER BY SiparisTurID");
            cmbSiparisTuru.DisplayMember = "TurAdi";
            cmbSiparisTuru.ValueMember = "SiparisTurID";

            cmbMasa.DataSource = DbHelper.GetTable("SELECT MasaID, MasaNo FROM MASALAR ORDER BY MasaID");
            cmbMasa.DisplayMember = "MasaNo";
            cmbMasa.ValueMember = "MasaID";

            cmbKurye.DataSource = DbHelper.GetTable("SELECT KuryeID, AdSoyad FROM KURYELER WHERE MusaitMi = 1");
            cmbKurye.DisplayMember = "AdSoyad";
            cmbKurye.ValueMember = "KuryeID";

            var dtKampanya = DbHelper.GetTable("SELECT KampanyaID, KampanyaAdi + ' (%' + CAST(IndirimOrani AS NVARCHAR) + ')' AS Ad, IndirimOrani FROM KAMPANYALAR WHERE AktifMi = 1");
            var bosRow = dtKampanya.NewRow();
            bosRow["KampanyaID"] = DBNull.Value;
            bosRow["Ad"] = "Kampanya Yok";
            bosRow["IndirimOrani"] = 0m;
            dtKampanya.Rows.InsertAt(bosRow, 0);
            cmbKampanya.DataSource = dtKampanya;
            cmbKampanya.DisplayMember = "Ad";
            cmbKampanya.ValueMember = "KampanyaID";

            cmbOdemeTuru.DataSource = DbHelper.GetTable("SELECT OdemeTurID, OdemeTurAdi FROM ODEME_TURLERI");
            cmbOdemeTuru.DisplayMember = "OdemeTurAdi";
            cmbOdemeTuru.ValueMember = "OdemeTurID";

            cmbUrun.DataSource = DbHelper.GetTable("SELECT UrunID, UrunAdi + ' (' + ISNULL(Boyut,'') + ') - ' + CAST(Fiyat AS NVARCHAR) + ' TL [Stok:' + CAST(StokAdedi AS NVARCHAR) + ']' AS Gorunum, UrunAdi, Fiyat, StokAdedi FROM URUNLER WHERE AktifMi = 1 AND StokAdedi > 0");
            cmbUrun.DisplayMember = "Gorunum";
            cmbUrun.ValueMember = "UrunID";

            MusteriAdresleriniYukle();
            TurAlanlariniAyarla();
        }

        private void MusteriAdresleriniYukle()
        {
            if (cmbMusteri.SelectedValue == null || cmbMusteri.SelectedValue is DataRowView) return;
            int musteriId = Convert.ToInt32(cmbMusteri.SelectedValue);
            cmbAdres.DataSource = DbHelper.GetTable(
                "SELECT AdresID, AdresBasligi + ' - ' + AcikAdres AS Adres FROM MUSTERI_ADRESLERI WHERE MusteriID = @id",
                new SqlParameter("@id", musteriId));
            cmbAdres.DisplayMember = "Adres";
            cmbAdres.ValueMember = "AdresID";
        }

        private void TurAlanlariniAyarla()
        {
            if (cmbSiparisTuru.SelectedValue == null || cmbSiparisTuru.SelectedValue is DataRowView) return;
            int turId = Convert.ToInt32(cmbSiparisTuru.SelectedValue);
            cmbMasa.Enabled = (turId == 1);   // Masa
            cmbAdres.Enabled = (turId == 2);  // Paket
            cmbKurye.Enabled = (turId == 2);  // Paket
        }

        private void BtnSepeteEkle_Click(object? sender, EventArgs e)
        {
            if (cmbUrun.SelectedItem is not DataRowView row) return;
            int urunId = Convert.ToInt32(row["UrunID"]);
            string urunAdi = row["UrunAdi"].ToString()!;
            decimal fiyat = Convert.ToDecimal(row["Fiyat"]);
            int stok = Convert.ToInt32(row["StokAdedi"]);
            int adet = (int)nudAdet.Value;

            if (adet > stok)
            {
                MessageBox.Show($"Yetersiz stok! Mevcut stok: {stok}");
                return;
            }

            dtSepet.Rows.Add(urunId, urunAdi, fiyat, adet, fiyat * adet);
            ToplamiGuncelle();
        }

        private decimal IndirimOraniGetir()
        {
            if (cmbKampanya.SelectedItem is DataRowView row && row["IndirimOrani"] != DBNull.Value)
                return Convert.ToDecimal(row["IndirimOrani"]);
            return 0m;
        }

        private void ToplamiGuncelle()
        {
            decimal hamToplam = 0;
            foreach (DataRow r in dtSepet.Rows)
                hamToplam += Convert.ToDecimal(r["AraToplam"]);

            decimal indirim = IndirimOraniGetir();
            decimal netToplam = hamToplam * (1 - indirim / 100m);
            lblToplam.Text = $"Tahmini Toplam (%{indirim:0} indirimli): {netToplam:N2} TL";
        }

        private void BtnKaydet_Click(object? sender, EventArgs e)
        {
            if (dtSepet.Rows.Count == 0)
            {
                MessageBox.Show("Sepete en az bir ürün ekleyin.");
                return;
            }

            int turId = Convert.ToInt32(cmbSiparisTuru.SelectedValue);
            if (turId == 2 && cmbAdres.SelectedValue == null)
            {
                MessageBox.Show("Paket siparişi için seçilen müşterinin kayıtlı adresi olmalıdır (Ahmet Yılmaz veya Ayşe Demir seçebilirsiniz).");
                return;
            }

            object masaId = (turId == 1) ? cmbMasa.SelectedValue! : DBNull.Value;
            object adresId = (turId == 2) ? cmbAdres.SelectedValue! : DBNull.Value;
            object kuryeId = (turId == 2 && cmbKurye.SelectedValue != null) ? cmbKurye.SelectedValue : DBNull.Value;
            object kampanyaId = (cmbKampanya.SelectedValue == null || cmbKampanya.SelectedValue == DBNull.Value) ? DBNull.Value : cmbKampanya.SelectedValue;
            decimal indirimOrani = IndirimOraniGetir();

            using var conn = DbHelper.GetConnection();
            conn.Open();
            using var tran = conn.BeginTransaction();

            try
            {
                // 1. Ana siparişi oluştur (ToplamTutar = 0, trigger güncelleyecek)
                string siparisSql = @"
                    INSERT INTO SIPARISLER (MusteriID, KullaniciID, SiparisTurID, DurumID, MasaID, AdresID, KuryeID, KampanyaID, UygulananIndirimOrani)
                    VALUES (@mid, @kid, @tid, 1, @masa, @adres, @kurye, @kamp, @ind);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                int yeniSiparisId;
                using (var cmd = new SqlCommand(siparisSql, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@mid", cmbMusteri.SelectedValue);
                    cmd.Parameters.AddWithValue("@kid", Oturum.KullaniciID);
                    cmd.Parameters.AddWithValue("@tid", turId);
                    cmd.Parameters.AddWithValue("@masa", masaId);
                    cmd.Parameters.AddWithValue("@adres", adresId);
                    cmd.Parameters.AddWithValue("@kurye", kuryeId);
                    cmd.Parameters.AddWithValue("@kamp", kampanyaId);
                    cmd.Parameters.AddWithValue("@ind", indirimOrani);
                    yeniSiparisId = (int)cmd.ExecuteScalar()!;
                }

                // 2. Detayları ekle (trg_SiparisDetayEklendi çalışıp ToplamTutar'ı ve Stokları güncelleyecek)
                foreach (DataRow row in dtSepet.Rows)
                {
                    using var detayCmd = new SqlCommand(
                        "INSERT INTO SIPARIS_DETAYLARI (SiparisID, UrunID, Adet, SatildigiFiyat) VALUES (@sid, @uid, @adet, @fiyat)", conn, tran);
                    detayCmd.Parameters.AddWithValue("@sid", yeniSiparisId);
                    detayCmd.Parameters.AddWithValue("@uid", row["UrunID"]);
                    detayCmd.Parameters.AddWithValue("@adet", row["Adet"]);
                    detayCmd.Parameters.AddWithValue("@fiyat", row["BirimFiyat"]);
                    detayCmd.ExecuteNonQuery();
                }

                // 3. Trigger'ın hesapladığı son ToplamTutar'ı okuyup ODEMELER tablosuna yaz
                decimal sonTutar;
                using (var tutarCmd = new SqlCommand("SELECT ToplamTutar FROM SIPARISLER WHERE SiparisID = @sid", conn, tran))
                {
                    tutarCmd.Parameters.AddWithValue("@sid", yeniSiparisId);
                    sonTutar = Convert.ToDecimal(tutarCmd.ExecuteScalar());
                }

                using (var odemeCmd = new SqlCommand(
                    "INSERT INTO ODEMELER (SiparisID, OdemeTurID, OdenenTutar) VALUES (@sid, @otid, @tutar)", conn, tran))
                {
                    odemeCmd.Parameters.AddWithValue("@sid", yeniSiparisId);
                    odemeCmd.Parameters.AddWithValue("@otid", cmbOdemeTuru.SelectedValue);
                    odemeCmd.Parameters.AddWithValue("@tutar", sonTutar);
                    odemeCmd.ExecuteNonQuery();
                }

                tran.Commit();
                MessageBox.Show($"#{yeniSiparisId} numaralı sipariş oluşturuldu!\nTrigger tarafından hesaplanan tutar: {sonTutar:N2} TL", "Başarılı");
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                tran.Rollback();
                MessageBox.Show("Sipariş kaydedilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}