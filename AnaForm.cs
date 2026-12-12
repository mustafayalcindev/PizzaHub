using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace PizzaDukkaniOtomasyon
{
    public class AnaForm : Form
    {
        // Modern Web Paleti (Tailwind Slate + Indigo)
        private readonly Color RenkSidebar = Color.FromArgb(15, 23, 42);        // #0F172A
        private readonly Color RenkSidebarHover = Color.FromArgb(30, 41, 59);   // #1E293B
        private readonly Color RenkAktif = Color.FromArgb(59, 130, 246);        // #3B82F6
        private readonly Color RenkArkaPlan = Color.FromArgb(241, 245, 249);    // #F1F5F9
        private readonly Color RenkYazi = Color.FromArgb(30, 41, 59);           // #1E293B

        private Panel pnlIcerik = null!;
        private Label lblSayfaBaslik = null!;
        private readonly List<Button> menuButonlari = new();
        private readonly Dictionary<string, Control> sayfalar = new();

        // Siparişler
        private DataGridView dgvSiparisler = null!;
        private Button btnSiparisSil = null!, btnTeslimEt = null!;

        // Canlı Sipariş Simülasyonu
        private System.Windows.Forms.Timer tmrSimulasyon = null!;
        private System.Windows.Forms.Timer tmrGeriSayim = null!;
        private System.Windows.Forms.Timer tmrBildirim = null!;
        private Label lblBildirim = null!;
        private Button btnSimulasyon = null!;
        private readonly Random rndSim = new();
        private int kalanSaniye = 0;

        // Ürünler
        private DataGridView dgvUrunler = null!;
        private TextBox txtUrunAdi = null!, txtFiyat = null!, txtStok = null!;
        private ComboBox cmbKategori = null!, cmbBoyut = null!;
        private Button btnUrunEkle = null!, btnStokGuncelle = null!;

        // Müşteriler
        private DataGridView dgvMusteriler = null!;
        private TextBox txtMusteriAd = null!, txtMusteriSoyad = null!, txtMusteriTel = null!;
        private Button btnMusteriEkle = null!;

        // Raporlar
        private DataGridView dgvRapor = null!;
        private TextBox txtAraAd = null!, txtAraSoyad = null!;
        private DateTimePicker dtpBaslangic = null!, dtpBitis = null!;

        public AnaForm()
        {
            ArayuzuKur();
            YetkileriUygula();
            VerileriYukle();
            SayfaGoster("Özet & Grafikler");
        }

        private void ArayuzuKur()
        {
            this.Text = "PizzaHub - Yönetim Paneli";
            this.Size = new Size(1220, 740);
            this.MinimumSize = new Size(1000, 620);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = RenkArkaPlan;
            this.Font = new Font("Segoe UI", 9.5f);

            // 1. SOL SIDEBAR (WEB MENÜ)
            var pnlSidebar = new Panel { Dock = DockStyle.Left, Width = 230, BackColor = RenkSidebar };

            var pnlLogo = new Panel { Dock = DockStyle.Top, Height = 75, BackColor = Color.FromArgb(10, 15, 30) };
            var lblLogo = new Label
            {
                Text = "🍕 PizzaHub",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlLogo.Controls.Add(lblLogo);

            var pnlMenu = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(12, 18, 12, 12)
            };

            var pnlAlt = new Panel { Dock = DockStyle.Bottom, Height = 65, BackColor = Color.FromArgb(10, 15, 30), Padding = new Padding(14, 10, 10, 10) };
            var lblUser = new Label
            {
                Text = $"{Oturum.KullaniciAdi}\nRol: {Oturum.RolAdi}",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.5f),
                Dock = DockStyle.Fill
            };
            pnlAlt.Controls.Add(lblUser);

            pnlSidebar.Controls.Add(pnlMenu);
            pnlSidebar.Controls.Add(pnlAlt);
            pnlSidebar.Controls.Add(pnlLogo);

            // 2. ÜST HEADER BAR
            var pnlHeader = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White, Padding = new Padding(24, 0, 24, 0) };
            var cizgi = new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(226, 232, 240) };
            lblSayfaBaslik = new Label
            {
                Text = "Özet & Grafikler",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = RenkYazi,
                Dock = DockStyle.Left,
                AutoSize = false,
                Width = 400,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var btnCikis = new Button
            {
                Text = "Çıkış Yap",
                Width = 95,
                Height = 34,
                Dock = DockStyle.Right,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = RenkYazi,
                Cursor = Cursors.Hand
            };
            btnCikis.FlatAppearance.BorderSize = 0;
            btnCikis.Click += (s, e) => this.Close();

            var pnlSag = new Panel { Dock = DockStyle.Right, Width = 110, Padding = new Padding(0, 15, 0, 15) };
            pnlSag.Controls.Add(btnCikis);

            pnlHeader.Controls.Add(lblSayfaBaslik);
            pnlHeader.Controls.Add(pnlSag);
            pnlHeader.Controls.Add(cizgi);

            // 3. BİLDİRİM BANDI VE ANA İÇERİK ALANI
            lblBildirim = new Label
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.FromArgb(22, 163, 74),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Visible = false
            };

            pnlIcerik = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20), BackColor = RenkArkaPlan };

            // Sayfaları oluştur
            sayfalar["Özet & Grafikler"] = new DashboardPanel();
            sayfalar["Siparişler"] = SiparisSayfasiKur();
            sayfalar["Ürünler"] = UrunSayfasiKur();
            sayfalar["Müşteriler"] = MusteriSayfasiKur();
            sayfalar["Raporlar"] = RaporSayfasiKur();
            if (Oturum.RolAdi == "Admin")
                sayfalar["Admin & Sistem"] = new AdminPanel();

            // Menü butonlarını ekle
            MenuButonuEkle(pnlMenu, "📊  Özet & Grafikler", "Özet & Grafikler");
            MenuButonuEkle(pnlMenu, "🧾  Siparişler", "Siparişler");
            MenuButonuEkle(pnlMenu, "🍕  Ürünler", "Ürünler");
            MenuButonuEkle(pnlMenu, "👥  Müşteriler", "Müşteriler");
            MenuButonuEkle(pnlMenu, "📈  Raporlar", "Raporlar");
            if (Oturum.RolAdi == "Admin")
                MenuButonuEkle(pnlMenu, "⚙️  Admin & Sistem", "Admin & Sistem");

            // Simülasyon zamanlayıcıları
            tmrSimulasyon = new System.Windows.Forms.Timer();
            tmrSimulasyon.Tick += (s, e) =>
            {
                int adet = rndSim.Next(2, 4); // Her dalgada 2 veya 3 sipariş
                CanliSiparisDusur(adet);
                tmrSimulasyon.Interval = rndSim.Next(7000, 14000); // 7-14 sn arası rastgele
            };

            tmrGeriSayim = new System.Windows.Forms.Timer { Interval = 1000 };
            tmrGeriSayim.Tick += (s, e) =>
            {
                kalanSaniye--;
                if (kalanSaniye <= 0)
                {
                    SimulasyonuDurdur();
                    lblBildirim.Text = "✅ 60 saniyelik canlı sipariş akışı tamamlandı!";
                    lblBildirim.Visible = true;
                    tmrBildirim.Stop();
                    tmrBildirim.Start();
                }
                else
                {
                    btnSimulasyon.Text = $"⏸ Canlı Akış ({kalanSaniye} sn)";
                }
            };

            tmrBildirim = new System.Windows.Forms.Timer { Interval = 5000 };
            tmrBildirim.Tick += (s, e) => { lblBildirim.Visible = false; tmrBildirim.Stop(); };

            var pnlAna = new Panel { Dock = DockStyle.Fill };
            pnlAna.Controls.Add(pnlIcerik);
            pnlAna.Controls.Add(lblBildirim);
            pnlAna.Controls.Add(pnlHeader);

            this.Controls.Add(pnlAna);
            this.Controls.Add(pnlSidebar);
        }

        private void MenuButonuEkle(FlowLayoutPanel pnl, string metin, string sayfaAnahtar)
        {
            var btn = new Button
            {
                Text = "  " + metin,
                Tag = sayfaAnahtar,
                Width = 204,
                Height = 44,
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = RenkSidebar,
                ForeColor = Color.FromArgb(203, 213, 225),
                Font = new Font("Segoe UI", 10, FontStyle.Regular),
                Margin = new Padding(0, 0, 0, 6),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = RenkSidebarHover;
            btn.Click += (s, e) => SayfaGoster(sayfaAnahtar);

            menuButonlari.Add(btn);
            pnl.Controls.Add(btn);
        }

        private void SayfaGoster(string ad)
        {
            if (!sayfalar.ContainsKey(ad)) return;

            pnlIcerik.Controls.Clear();
            var sayfa = sayfalar[ad];
            sayfa.Dock = DockStyle.Fill;
            pnlIcerik.Controls.Add(sayfa);
            lblSayfaBaslik.Text = ad;

            if (sayfa is DashboardPanel dash) dash.VerileriYukle();

            foreach (var btn in menuButonlari)
            {
                bool aktif = btn.Tag?.ToString() == ad;
                btn.BackColor = aktif ? RenkAktif : RenkSidebar;
                btn.ForeColor = aktif ? Color.White : Color.FromArgb(203, 213, 225);
                btn.Font = new Font("Segoe UI", 10, aktif ? FontStyle.Bold : FontStyle.Regular);
            }
        }

        private void YetkileriUygula()
        {
            btnUrunEkle.Enabled = Oturum.EklemeYetkisi;
            btnMusteriEkle.Enabled = Oturum.EklemeYetkisi;
            btnStokGuncelle.Enabled = Oturum.GuncellemeYetkisi;
            btnTeslimEt.Enabled = Oturum.GuncellemeYetkisi;
            btnSiparisSil.Enabled = Oturum.SilmeYetkisi;
        }

        private void VerileriYukle()
        {
            SiparisleriYukle();
            KategorileriYukle();
            UrunleriYukle();
            MusterileriYukle();
        }

        // ================= SİPARİŞLER =================
        private Panel SiparisSayfasiKur()
        {
            var kart = KartPanel();
            var ust = new Panel { Dock = DockStyle.Top, Height = 56, Padding = new Padding(12) };

            var btnYeni = ModernButon("+ Yeni Sipariş", Color.FromArgb(22, 163, 74), 125);
            btnYeni.Location = new Point(12, 10);
            btnYeni.Enabled = Oturum.EklemeYetkisi;
            btnYeni.Click += (s, e) =>
            {
                using var frm = new YeniSiparisForm();
                if (frm.ShowDialog() == DialogResult.OK) { SiparisleriYukle(); UrunleriYukle(); }
            };

            btnTeslimEt = ModernButon("✔ Teslim Et", Color.FromArgb(13, 148, 136), 115);
            btnTeslimEt.Location = new Point(145, 10);
            btnTeslimEt.Click += BtnTeslimEt_Click;

            btnSiparisSil = ModernButon("Siparişi Sil (Logla)", Color.FromArgb(220, 38, 38), 145);
            btnSiparisSil.Location = new Point(268, 10);
            btnSiparisSil.Click += BtnSiparisSil_Click;

            var btnYenile = ModernButon("Yenile", Color.FromArgb(71, 85, 105), 80);
            btnYenile.Location = new Point(421, 10);
            btnYenile.Click += (s, e) => SiparisleriYukle();

            var btnAnlikDusur = ModernButon("⚡ 1 Sipariş Düşür", Color.FromArgb(234, 88, 12), 145);
            btnAnlikDusur.Location = new Point(509, 10);
            btnAnlikDusur.Click += (s, e) => CanliSiparisDusur(1);

            btnSimulasyon = ModernButon("▶ Canlı Akış (60 sn)", Color.FromArgb(100, 116, 139), 175);
            btnSimulasyon.Location = new Point(662, 10);
            btnSimulasyon.Click += (s, e) =>
            {
                if (tmrGeriSayim.Enabled)
                {
                    SimulasyonuDurdur();
                }
                else
                {
                    kalanSaniye = 60;
                    btnSimulasyon.Text = $"⏸ Canlı Akış ({kalanSaniye} sn)";
                    btnSimulasyon.BackColor = Color.FromArgb(22, 163, 74);

                    CanliSiparisDusur(rndSim.Next(2, 4));
                    tmrSimulasyon.Interval = rndSim.Next(7000, 14000);
                    tmrSimulasyon.Start();
                    tmrGeriSayim.Start();
                }
            };

            ust.Controls.AddRange(new Control[] { btnYeni, btnTeslimEt, btnSiparisSil, btnYenile, btnAnlikDusur, btnSimulasyon });
            dgvSiparisler = ModernGrid();
            kart.Controls.Add(dgvSiparisler);
            kart.Controls.Add(ust);
            return kart;
        }

        private void SiparisleriYukle()
        {
            dgvSiparisler.DataSource = DbHelper.GetTable(@"
                SELECT S.SiparisID, M.Ad + ' ' + M.Soyad AS Musteri, ST.TurAdi AS Tur,
                       SD.DurumAdi AS Durum, S.SiparisTarihi, S.UygulananIndirimOrani AS Indirim, S.ToplamTutar
                FROM SIPARISLER S
                INNER JOIN MUSTERILER M ON S.MusteriID = M.MusteriID
                INNER JOIN SIPARIS_TURLERI ST ON S.SiparisTurID = ST.SiparisTurID
                INNER JOIN SIPARIS_DURUMLARI SD ON S.DurumID = SD.DurumID
                ORDER BY S.SiparisID DESC");
        }

        private void BtnTeslimEt_Click(object? sender, EventArgs e)
        {
            if (dgvSiparisler.CurrentRow == null) return;

            int id = Convert.ToInt32(dgvSiparisler.CurrentRow.Cells["SiparisID"].Value);
            string mevcutDurum = dgvSiparisler.CurrentRow.Cells["Durum"].Value?.ToString() ?? "";

            if (mevcutDurum.Contains("Teslim", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show($"#{id} numaralı sipariş zaten teslim edilmiş.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                var dtDurum = DbHelper.GetTable("SELECT TOP 1 DurumID FROM SIPARIS_DURUMLARI WHERE DurumAdi LIKE N'%Teslim%'");
                if (dtDurum.Rows.Count == 0)
                {
                    MessageBox.Show("SIPARIS_DURUMLARI tablosunda 'Teslim Edildi' durumu bulunamadı.");
                    return;
                }

                int teslimDurumId = Convert.ToInt32(dtDurum.Rows[0]["DurumID"]);
                DbHelper.ExecuteNonQuery("UPDATE SIPARISLER SET DurumID = @durum WHERE SiparisID = @id",
                    new SqlParameter("@durum", teslimDurumId),
                    new SqlParameter("@id", id));

                SiparisleriYukle();
                MessageBox.Show($"#{id} numaralı sipariş 'Teslim Edildi' olarak güncellendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Güncelleme hatası: " + ex.Message);
            }
        }

        private void BtnSiparisSil_Click(object? sender, EventArgs e)
        {
            if (dgvSiparisler.CurrentRow == null) return;
            int id = Convert.ToInt32(dgvSiparisler.CurrentRow.Cells["SiparisID"].Value);
            if (MessageBox.Show($"#{id} numaralı siparişi silmek istiyor musunuz?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

            try
            {
                using var conn = DbHelper.GetConnection();
                conn.Open();
                using (var ctx = new SqlCommand("EXEC sp_set_session_context N'SilenKullaniciID', @uid; EXEC sp_set_session_context N'SilinmeNedeni', N'Arayuzden silindi';", conn))
                {
                    ctx.Parameters.AddWithValue("@uid", Oturum.KullaniciID);
                    ctx.ExecuteNonQuery();
                }
                using (var del = new SqlCommand("DELETE FROM SIPARISLER WHERE SiparisID = @id", conn))
                {
                    del.Parameters.AddWithValue("@id", id);
                    del.ExecuteNonQuery();
                }
                MessageBox.Show("Sipariş silindi ve log tablosuna arşivlendi!");
                SiparisleriYukle();
            }
            catch (Exception ex) { MessageBox.Show("Hata: " + ex.Message); }
        }

        // ================= ÜRÜNLER =================
        private Panel UrunSayfasiKur()
        {
            var kart = KartPanel();
            var ust = new Panel { Dock = DockStyle.Top, Height = 92, Padding = new Padding(12) };

            cmbKategori = new ComboBox { Location = new Point(12, 12), Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            txtUrunAdi = new TextBox { Location = new Point(142, 12), Width = 160, PlaceholderText = "Ürün Adı" };
            cmbBoyut = new ComboBox { Location = new Point(312, 12), Width = 100, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbBoyut.Items.AddRange(new[] { "Küçük", "Orta", "Büyük", "Standart" });
            cmbBoyut.SelectedIndex = 1;
            txtFiyat = new TextBox { Location = new Point(422, 12), Width = 80, PlaceholderText = "Fiyat" };
            txtStok = new TextBox { Location = new Point(512, 12), Width = 75, PlaceholderText = "Stok" };

            btnUrunEkle = ModernButon("+ Ürün Ekle", Color.FromArgb(22, 163, 74), 115);
            btnUrunEkle.Location = new Point(598, 9);
            btnUrunEkle.Click += BtnUrunEkle_Click;

            btnStokGuncelle = ModernButon("Seçili Ürün Stoğunu Güncelle", Color.FromArgb(59, 130, 246), 215);
            btnStokGuncelle.Location = new Point(12, 50);
            btnStokGuncelle.Click += BtnStokGuncelle_Click;

            ust.Controls.AddRange(new Control[] { cmbKategori, txtUrunAdi, cmbBoyut, txtFiyat, txtStok, btnUrunEkle, btnStokGuncelle });
            dgvUrunler = ModernGrid();
            kart.Controls.Add(dgvUrunler);
            kart.Controls.Add(ust);
            return kart;
        }

        private void KategorileriYukle()
        {
            cmbKategori.DataSource = DbHelper.GetTable("SELECT KategoriID, KategoriAdi FROM KATEGORILER");
            cmbKategori.DisplayMember = "KategoriAdi";
            cmbKategori.ValueMember = "KategoriID";
        }

        private void UrunleriYukle()
        {
            dgvUrunler.DataSource = DbHelper.GetTable(@"
                SELECT U.UrunID, K.KategoriAdi AS Kategori, U.UrunAdi, U.Boyut, U.Fiyat, U.StokAdedi, U.AktifMi
                FROM URUNLER U INNER JOIN KATEGORILER K ON U.KategoriID = K.KategoriID ORDER BY U.UrunID DESC");
        }

        private void BtnUrunEkle_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUrunAdi.Text) || !decimal.TryParse(txtFiyat.Text, out decimal fiyat) || !int.TryParse(txtStok.Text, out int stok))
            { MessageBox.Show("Ürün adı, fiyat ve stok alanlarını doğru doldurun."); return; }

            DbHelper.ExecuteNonQuery("INSERT INTO URUNLER (KategoriID, UrunAdi, Boyut, Fiyat, StokAdedi) VALUES (@kat, @ad, @boyut, @fiyat, @stok)",
                new SqlParameter("@kat", cmbKategori.SelectedValue), new SqlParameter("@ad", txtUrunAdi.Text.Trim()),
                new SqlParameter("@boyut", cmbBoyut.Text), new SqlParameter("@fiyat", fiyat), new SqlParameter("@stok", stok));
            txtUrunAdi.Clear(); txtFiyat.Clear(); txtStok.Clear();
            UrunleriYukle();
        }

        private void BtnStokGuncelle_Click(object? sender, EventArgs e)
        {
            if (dgvUrunler.CurrentRow == null) return;
            if (!int.TryParse(txtStok.Text, out int yeniStok) || yeniStok < 0)
            { MessageBox.Show("Yeni stok değerini üstteki 'Stok' kutusuna yazın."); return; }

            int id = Convert.ToInt32(dgvUrunler.CurrentRow.Cells["UrunID"].Value);
            DbHelper.ExecuteNonQuery("UPDATE URUNLER SET StokAdedi = @stok WHERE UrunID = @id",
                new SqlParameter("@stok", yeniStok), new SqlParameter("@id", id));
            UrunleriYukle();
        }

        // ================= MÜŞTERİLER =================
        private Panel MusteriSayfasiKur()
        {
            var kart = KartPanel();
            var ust = new Panel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(12) };

            txtMusteriAd = new TextBox { Location = new Point(12, 14), Width = 150, PlaceholderText = "Ad" };
            txtMusteriSoyad = new TextBox { Location = new Point(172, 14), Width = 150, PlaceholderText = "Soyad" };
            txtMusteriTel = new TextBox { Location = new Point(332, 14), Width = 150, PlaceholderText = "Telefon" };

            btnMusteriEkle = ModernButon("+ Müşteri Ekle", Color.FromArgb(22, 163, 74), 130);
            btnMusteriEkle.Location = new Point(495, 11);
            btnMusteriEkle.Click += BtnMusteriEkle_Click;

            ust.Controls.AddRange(new Control[] { txtMusteriAd, txtMusteriSoyad, txtMusteriTel, btnMusteriEkle });
            dgvMusteriler = ModernGrid();
            kart.Controls.Add(dgvMusteriler);
            kart.Controls.Add(ust);
            return kart;
        }

        private void MusterileriYukle() =>
            dgvMusteriler.DataSource = DbHelper.GetTable("SELECT MusteriID, Ad, Soyad, Telefon, KayitTarihi FROM MUSTERILER ORDER BY MusteriID DESC");

        private void BtnMusteriEkle_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMusteriAd.Text) || string.IsNullOrWhiteSpace(txtMusteriTel.Text))
            { MessageBox.Show("Ad ve Telefon zorunludur."); return; }

            try
            {
                DbHelper.ExecuteNonQuery("INSERT INTO MUSTERILER (Ad, Soyad, Telefon) VALUES (@ad, @soyad, @tel)",
                    new SqlParameter("@ad", txtMusteriAd.Text.Trim()), new SqlParameter("@soyad", txtMusteriSoyad.Text.Trim()),
                    new SqlParameter("@tel", txtMusteriTel.Text.Trim()));
                txtMusteriAd.Clear(); txtMusteriSoyad.Clear(); txtMusteriTel.Clear();
                MusterileriYukle();
            }
            catch (Exception ex) { MessageBox.Show("Hata: " + ex.Message); }
        }

        // ================= RAPORLAR =================
        private Panel RaporSayfasiKur()
        {
            var kart = KartPanel();
            var ust = new Panel { Dock = DockStyle.Top, Height = 135, Padding = new Padding(12) };

            txtAraAd = new TextBox { Location = new Point(12, 12), Width = 110, PlaceholderText = "Ad Ara" };
            txtAraSoyad = new TextBox { Location = new Point(132, 12), Width = 110, PlaceholderText = "Soyad Ara" };
            var btnSp1 = ModernButon("Rapor 1 (SP): Müşteri Ara", RenkAktif, 180);
            btnSp1.Location = new Point(252, 9);
            btnSp1.Click += (s, e) => dgvRapor.DataSource = DbHelper.GetTable("EXEC sp_MusteriAra @Ad, @Soyad",
                new SqlParameter("@Ad", txtAraAd.Text.Trim()), new SqlParameter("@Soyad", txtAraSoyad.Text.Trim()));

            var btnLog = ModernButon("Silinen Sipariş Logları", Color.FromArgb(100, 116, 139), 170);
            btnLog.Location = new Point(442, 9);
            btnLog.Click += (s, e) => dgvRapor.DataSource = DbHelper.GetTable("SELECT * FROM SILINMIS_SIPARIS_LOG ORDER BY LogID DESC");

            dtpBaslangic = new DateTimePicker { Location = new Point(12, 52), Width = 115, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-1) };
            dtpBitis = new DateTimePicker { Location = new Point(137, 52), Width = 115, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1) };
            var btnSp2 = ModernButon("Rapor 2 (SP): Tarih Bazlı Satış", RenkAktif, 210);
            btnSp2.Location = new Point(262, 49);
            btnSp2.Click += (s, e) => dgvRapor.DataSource = DbHelper.GetTable("EXEC sp_TarihVeTurBazliSatis @BaslangicTarihi, @BitisTarihi",
                new SqlParameter("@BaslangicTarihi", dtpBaslangic.Value.Date),
                new SqlParameter("@BitisTarihi", dtpBitis.Value.Date.AddDays(1).AddSeconds(-1)));

            var btnR3 = ModernButon("Rapor 3: En Çok Satanlar", Color.FromArgb(71, 85, 105), 175);
            btnR3.Location = new Point(12, 92);
            btnR3.Click += (s, e) => dgvRapor.DataSource = DbHelper.GetTable(@"
                SELECT U.UrunAdi, U.Boyut, SUM(SD.Adet) AS ToplamSatilanAdet, SUM(SD.AraToplam) AS ToplamCiro
                FROM SIPARIS_DETAYLARI SD INNER JOIN URUNLER U ON SD.UrunID = U.UrunID
                GROUP BY U.UrunAdi, U.Boyut ORDER BY ToplamSatilanAdet DESC");

            var btnR4 = ModernButon("Rapor 4: Kategori Cirosu", Color.FromArgb(71, 85, 105), 175);
            btnR4.Location = new Point(197, 92);
            btnR4.Click += (s, e) => dgvRapor.DataSource = DbHelper.GetTable(@"
                SELECT K.KategoriAdi, COUNT(DISTINCT SD.SiparisID) AS SiparisSayisi, SUM(SD.AraToplam) AS ToplamGelir
                FROM SIPARIS_DETAYLARI SD INNER JOIN URUNLER U ON SD.UrunID = U.UrunID INNER JOIN KATEGORILER K ON U.KategoriID = K.KategoriID
                GROUP BY K.KategoriAdi ORDER BY ToplamGelir DESC");

            var btnR5 = ModernButon("Rapor 5: Kritik Stoklar", Color.FromArgb(71, 85, 105), 170);
            btnR5.Location = new Point(382, 92);
            btnR5.Click += (s, e) => dgvRapor.DataSource = DbHelper.GetTable(@"
                SELECT U.UrunID, K.KategoriAdi, U.UrunAdi, U.StokAdedi, U.AktifMi
                FROM URUNLER U INNER JOIN KATEGORILER K ON U.KategoriID = K.KategoriID
                WHERE U.StokAdedi <= 25 OR U.AktifMi = 0 ORDER BY U.StokAdedi ASC");

            var btnCsv = ModernButon("Excel (CSV) Kaydet", Color.FromArgb(22, 163, 74), 145);
            btnCsv.Location = new Point(630, 9);
            btnCsv.Click += (s, e) => RaporCsvKaydet();

            var btnPdf = ModernButon("PDF / Yazdır", Color.FromArgb(99, 102, 241), 145);
            btnPdf.Location = new Point(630, 49);
            btnPdf.Click += (s, e) => RaporPdfYazdir();

            var btnGunSonu = ModernButon("🧾 Gün Sonu Raporu", Color.FromArgb(234, 88, 12), 145);
            btnGunSonu.Location = new Point(630, 89);
            btnGunSonu.Click += (s, e) => { using var frm = new GunSonuRaporForm(); frm.ShowDialog(); };

            ust.Controls.AddRange(new Control[] { txtAraAd, txtAraSoyad, btnSp1, btnLog, dtpBaslangic, dtpBitis, btnSp2, btnR3, btnR4, btnR5, btnCsv, btnPdf, btnGunSonu });
            dgvRapor = ModernGrid();
            kart.Controls.Add(dgvRapor);
            kart.Controls.Add(ust);
            return kart;
        }

        private void RaporCsvKaydet()
        {
            if (dgvRapor.Rows.Count == 0) { MessageBox.Show("Önce bir rapor çalıştırın."); return; }
            using var sfd = new SaveFileDialog { Filter = "Excel CSV (*.csv)|*.csv", FileName = $"Rapor_{DateTime.Now:yyyyMMdd_HHmm}.csv" };
            if (sfd.ShowDialog() != DialogResult.OK) return;

            var sb = new StringBuilder();
            for (int i = 0; i < dgvRapor.Columns.Count; i++)
                sb.Append(dgvRapor.Columns[i].HeaderText + (i < dgvRapor.Columns.Count - 1 ? ";" : ""));
            sb.AppendLine();
            foreach (DataGridViewRow row in dgvRapor.Rows)
            {
                for (int i = 0; i < dgvRapor.Columns.Count; i++)
                    sb.Append((row.Cells[i].Value?.ToString() ?? "") + (i < dgvRapor.Columns.Count - 1 ? ";" : ""));
                sb.AppendLine();
            }
            File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
            MessageBox.Show("Rapor Excel (CSV) olarak kaydedildi!");
        }

        private void RaporPdfYazdir()
        {
            if (dgvRapor.Rows.Count == 0) { MessageBox.Show("Önce bir rapor çalıştırın."); return; }
            var doc = new PrintDocument();
            doc.PrintPage += (s, ev) =>
            {
                float y = 40;
                ev.Graphics!.DrawString("PİZZAHUB RAPOR ÇIKTISI - " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"), new Font("Segoe UI", 12, FontStyle.Bold), Brushes.Black, 40, y);
                y += 35;
                string baslik = "";
                foreach (DataGridViewColumn col in dgvRapor.Columns) baslik += col.HeaderText.PadRight(18) + " ";
                ev.Graphics.DrawString(baslik, new Font("Consolas", 9, FontStyle.Bold), Brushes.Black, 40, y);
                y += 22;
                foreach (DataGridViewRow row in dgvRapor.Rows)
                {
                    string satir = "";
                    foreach (DataGridViewCell cell in row.Cells) satir += (cell.Value?.ToString() ?? "").PadRight(18) + " ";
                    ev.Graphics.DrawString(satir, new Font("Consolas", 9), Brushes.Black, 40, y);
                    y += 18;
                    if (y > ev.MarginBounds.Bottom) break;
                }
            };
            using var dlg = new PrintDialog { Document = doc };
            if (dlg.ShowDialog() == DialogResult.OK) doc.Print();
        }

        // ================= SİMÜLASYON YARDIMCILARI =================
        private void SimulasyonuDurdur()
        {
            tmrSimulasyon.Stop();
            tmrGeriSayim.Stop();
            btnSimulasyon.Text = "▶ Canlı Akış (60 sn)";
            btnSimulasyon.BackColor = Color.FromArgb(100, 116, 139);
        }

        private void CanliSiparisDusur(int adet = 1)
        {
            try
            {
                string sonMesaj = "";
                for (int i = 0; i < adet; i++)
                    sonMesaj = SiparisSimulator.RastgeleSiparisOlustur();

                System.Media.SystemSounds.Exclamation.Play();

                lblBildirim.Text = adet > 1
                    ? $"🔥 {adet} Yeni Online Sipariş Düştü! Son: {sonMesaj}"
                    : sonMesaj;
                lblBildirim.Visible = true;
                tmrBildirim.Stop();
                tmrBildirim.Start();

                SiparisleriYukle();
                MusterileriYukle();
                UrunleriYukle();
                if (sayfalar["Özet & Grafikler"] is DashboardPanel dash)
                    dash.VerileriYukle();
            }
            catch (Exception ex)
            {
                SimulasyonuDurdur();
                MessageBox.Show("Simülasyon durduruldu: " + ex.Message);
            }
        }

        // ================= MODERN UI YARDIMCILARI =================
        private Panel KartPanel() => new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(8) };

        private Button ModernButon(string metin, Color renk, int genislik)
        {
            var btn = new Button
            {
                Text = metin,
                Width = genislik,
                Height = 32,
                BackColor = renk,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private DataGridView ModernGrid()
        {
            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(226, 232, 240),
                RowTemplate = { Height = 34 }
            };
            dgv.ColumnHeadersHeight = 38;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 234, 254);
            dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 58, 138);
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            return dgv;
        }
    }
}