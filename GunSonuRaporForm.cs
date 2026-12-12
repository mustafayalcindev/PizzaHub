using System;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace PizzaDukkaniOtomasyon
{
    public class GunSonuRaporForm : Form
    {
        private DateTimePicker dtpTarih = null!;
        private Label lblCiro = null!, lblSiparisSayisi = null!, lblOrtalama = null!, lblSilinen = null!;
        private DataGridView dgvTurDagilimi = null!, dgvEnCokSatan = null!;

        public GunSonuRaporForm()
        {
            ArayuzuKur();
            RaporuYukle(DateTime.Today);
        }

        private void ArayuzuKur()
        {
            this.Text = "PizzaHub - Gün Sonu Raporu (Z-Raporu)";
            this.Size = new Size(880, 620);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(241, 245, 249);
            this.Font = new Font("Segoe UI", 9.5f);

            // ÜST BAR
            var pnlUst = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.FromArgb(15, 23, 42), Padding = new Padding(18, 14, 18, 14) };
            var lblBaslik = new Label
            {
                Text = "🧾 Gün Sonu Raporu (Z-Raporu)",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 18)
            };

            dtpTarih = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today,
                Width = 120,
                Location = new Point(450, 18)
            };

            var btnGetir = new Button
            {
                Text = "Raporu Getir",
                Location = new Point(580, 16),
                Size = new Size(115, 32),
                BackColor = Color.FromArgb(59, 130, 246),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnGetir.FlatAppearance.BorderSize = 0;
            btnGetir.Click += (s, e) => RaporuYukle(dtpTarih.Value.Date);

            var btnYazdir = new Button
            {
                Text = "🖨️ PDF / Yazdır",
                Location = new Point(705, 16),
                Size = new Size(140, 32),
                BackColor = Color.FromArgb(22, 163, 74),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnYazdir.FlatAppearance.BorderSize = 0;
            btnYazdir.Click += (s, e) => ZRaporuYazdir();

            pnlUst.Controls.AddRange(new Control[] { lblBaslik, dtpTarih, btnGetir, btnYazdir });

            // ÖZET KARTLARI
            var pnlKartlar = new Panel { Dock = DockStyle.Top, Height = 115, Padding = new Padding(16, 14, 16, 8) };
            pnlKartlar.Controls.Add(KartOlustur("Günlük Toplam Ciro", Color.FromArgb(22, 163, 74), 16, out lblCiro));
            pnlKartlar.Controls.Add(KartOlustur("Toplam Sipariş", Color.FromArgb(59, 130, 246), 226, out lblSiparisSayisi));
            pnlKartlar.Controls.Add(KartOlustur("Ortalama Sepet", Color.FromArgb(139, 92, 246), 436, out lblOrtalama));
            pnlKartlar.Controls.Add(KartOlustur("Silinen / İptal", Color.FromArgb(220, 38, 38), 646, out lblSilinen));

            // TABLOLAR (SOL: TÜR DAĞILIMI, SAĞ: EN ÇOK SATANLAR)
            var pnlAlt = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 4, 16, 16) };

            var grpTur = new GroupBox
            {
                Text = "Sipariş Türüne Göre Dağılım",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(16, 8),
                Size = new Size(405, 370),
                BackColor = Color.White
            };
            dgvTurDagilimi = ModernGrid();
            grpTur.Controls.Add(dgvTurDagilimi);

            var grpUrun = new GroupBox
            {
                Text = "Günün En Çok Satan Ürünleri",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 41, 59),
                Location = new Point(435, 8),
                Size = new Size(410, 370),
                BackColor = Color.White
            };
            dgvEnCokSatan = ModernGrid();
            grpUrun.Controls.Add(dgvEnCokSatan);

            pnlAlt.Controls.AddRange(new Control[] { grpTur, grpUrun });

            this.Controls.Add(pnlAlt);
            this.Controls.Add(pnlKartlar);
            this.Controls.Add(pnlUst);
        }

        private Panel KartOlustur(string baslik, Color renk, int x, out Label lblDeger)
        {
            var kart = new Panel
            {
                Location = new Point(x, 14),
                Size = new Size(198, 86),
                BackColor = Color.White
            };
            var serit = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = renk };
            var lblBaslik = new Label
            {
                Text = baslik,
                ForeColor = Color.FromArgb(100, 116, 139),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(16, 14),
                AutoSize = true
            };
            lblDeger = new Label
            {
                Text = "0",
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI", 15, FontStyle.Bold),
                Location = new Point(16, 40),
                AutoSize = true
            };
            kart.Controls.AddRange(new Control[] { serit, lblBaslik, lblDeger });
            return kart;
        }

        private void RaporuYukle(DateTime tarih)
        {
            DateTime baslangic = tarih.Date;
            DateTime bitis = baslangic.AddDays(1);

            // 1. Özet KPI
            var dtOzet = DbHelper.GetTable(@"
                SELECT COUNT(*) AS SiparisSayisi,
                       ISNULL(SUM(ToplamTutar), 0) AS ToplamCiro,
                       ISNULL(AVG(ToplamTutar), 0) AS OrtalamaSepet
                FROM SIPARISLER
                WHERE SiparisTarihi >= @bas AND SiparisTarihi < @bit",
                new SqlParameter("@bas", baslangic), new SqlParameter("@bit", bitis));

            int siparisSayisi = Convert.ToInt32(dtOzet.Rows[0]["SiparisSayisi"]);
            decimal ciro = Convert.ToDecimal(dtOzet.Rows[0]["ToplamCiro"]);
            decimal ortalama = Convert.ToDecimal(dtOzet.Rows[0]["OrtalamaSepet"]);

            var dtSilinen = DbHelper.GetTable(@"
                SELECT COUNT(*) AS SilinenSayisi
                FROM SILINMIS_SIPARIS_LOG
                WHERE SilinmeTarihi >= @bas AND SilinmeTarihi < @bit",
                new SqlParameter("@bas", baslangic), new SqlParameter("@bit", bitis));
            int silinen = Convert.ToInt32(dtSilinen.Rows[0]["SilinenSayisi"]);

            lblCiro.Text = $"{ciro:N2} ₺";
            lblSiparisSayisi.Text = $"{siparisSayisi} Adet";
            lblOrtalama.Text = $"{ortalama:N2} ₺";
            lblSilinen.Text = $"{silinen} Adet";

            // 2. Sipariş Türü Dağılımı
            dgvTurDagilimi.DataSource = DbHelper.GetTable(@"
                SELECT ST.TurAdi AS [Sipariş Türü],
                       COUNT(*) AS [Adet],
                       SUM(S.ToplamTutar) AS [Ciro (TL)]
                FROM SIPARISLER S
                INNER JOIN SIPARIS_TURLERI ST ON S.SiparisTurID = ST.SiparisTurID
                WHERE S.SiparisTarihi >= @bas AND S.SiparisTarihi < @bit
                GROUP BY ST.TurAdi",
                new SqlParameter("@bas", baslangic), new SqlParameter("@bit", bitis));

            // 3. Günün En Çok Satan Ürünleri
            dgvEnCokSatan.DataSource = DbHelper.GetTable(@"
                SELECT TOP 10 U.UrunAdi AS [Ürün],
                       U.Boyut AS [Boyut],
                       SUM(SD.Adet) AS [Adet],
                       SUM(SD.AraToplam) AS [Gelir (TL)]
                FROM SIPARIS_DETAYLARI SD
                INNER JOIN SIPARISLER S ON SD.SiparisID = S.SiparisID
                INNER JOIN URUNLER U ON SD.UrunID = U.UrunID
                WHERE S.SiparisTarihi >= @bas AND S.SiparisTarihi < @bit
                GROUP BY U.UrunAdi, U.Boyut
                ORDER BY SUM(SD.Adet) DESC",
                new SqlParameter("@bas", baslangic), new SqlParameter("@bit", bitis));
        }

        private void ZRaporuYazdir()
        {
            var doc = new PrintDocument();
            doc.PrintPage += (s, ev) =>
            {
                float y = 40;
                var fBaslik = new Font("Consolas", 13, FontStyle.Bold);
                var fNormal = new Font("Consolas", 10);
                var fKalin = new Font("Consolas", 10, FontStyle.Bold);

                ev.Graphics!.DrawString("==========================================", fNormal, Brushes.Black, 40, y); y += 22;
                ev.Graphics.DrawString("      PIZZAHUB - GUN SONU (Z-RAPORU)      ", fBaslik, Brushes.Black, 40, y); y += 26;
                ev.Graphics.DrawString($"Tarih     : {dtpTarih.Value:dd.MM.yyyy}", fNormal, Brushes.Black, 40, y); y += 20;
                ev.Graphics.DrawString($"Alan Kisi : {Oturum.KullaniciAdi} ({Oturum.RolAdi})", fNormal, Brushes.Black, 40, y); y += 20;
                ev.Graphics.DrawString("==========================================", fNormal, Brushes.Black, 40, y); y += 26;

                ev.Graphics.DrawString($"Toplam Ciro      : {lblCiro.Text}", fKalin, Brushes.Black, 40, y); y += 22;
                ev.Graphics.DrawString($"Toplam Siparis   : {lblSiparisSayisi.Text}", fNormal, Brushes.Black, 40, y); y += 22;
                ev.Graphics.DrawString($"Ortalama Sepet   : {lblOrtalama.Text}", fNormal, Brushes.Black, 40, y); y += 22;
                ev.Graphics.DrawString($"Silinen / Iptal  : {lblSilinen.Text}", fNormal, Brushes.Black, 40, y); y += 30;

                ev.Graphics.DrawString("--- GUNUN EN COK SATAN URUNLERI ---", fKalin, Brushes.Black, 40, y); y += 24;
                foreach (DataGridViewRow row in dgvEnCokSatan.Rows)
                {
                    string satir = $"{row.Cells[0].Value} ({row.Cells[1].Value}) x{row.Cells[2].Value} -> {row.Cells[3].Value} TL";
                    ev.Graphics.DrawString(satir, fNormal, Brushes.Black, 40, y);
                    y += 20;
                }
            };

            using var dlg = new PrintDialog { Document = doc };
            if (dlg.ShowDialog() == DialogResult.OK) doc.Print();
        }

        private DataGridView ModernGrid()
        {
            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                EnableHeadersVisualStyles = false,
                GridColor = Color.FromArgb(226, 232, 240),
                RowTemplate = { Height = 30 }
            };
            dgv.ColumnHeadersHeight = 34;
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            return dgv;
        }
    }
}