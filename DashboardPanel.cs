using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace PizzaDukkaniOtomasyon
{
    public class DashboardPanel : UserControl
    {
        private Label lblCiro = null!, lblSiparis = null!, lblMusteri = null!, lblKritikStok = null!;
        private Panel pnlBarChart = null!, pnlPieChart = null!;

        private List<(string Ad, decimal Deger)> kategoriVeri = new();
        private List<(string Ad, int Deger)> turVeri = new();

        private readonly Color[] renkler =
        {
            Color.FromArgb(52, 152, 219),  // Mavi
            Color.FromArgb(46, 204, 113),  // Yeşil
            Color.FromArgb(230, 126, 34),  // Turuncu
            Color.FromArgb(155, 89, 182),  // Mor
            Color.FromArgb(231, 76, 60)    // Kırmızı
        };

        public DashboardPanel()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.FromArgb(245, 246, 250);
            ArayuzuKur();
            VerileriYukle();
        }

        private void ArayuzuKur()
        {
            // Üst Bar (Yenile Butonu)
            var ustBar = new Panel { Dock = DockStyle.Top, Height = 45, Padding = new Padding(15, 8, 15, 5) };
            var lblBaslik = new Label
            {
                Text = "PİZZA DÜKKANI - CANLI ANALİZ PANELİ",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(44, 62, 80),
                AutoSize = true,
                Location = new Point(15, 10)
            };
            var btnYenile = new Button
            {
                Text = "Grafikleri Yenile",
                Width = 140,
                Height = 30,
                Dock = DockStyle.Right,
                BackColor = Color.FromArgb(41, 128, 185),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnYenile.Click += (s, e) => VerileriYukle();
            ustBar.Controls.Add(lblBaslik);
            ustBar.Controls.Add(btnYenile);

            // 4 KPI Kartı
            var kartPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 110,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(10)
            };
            for (int i = 0; i < 4; i++)
                kartPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));

            kartPanel.Controls.Add(KartOlustur("TOPLAM CİRO", Color.FromArgb(39, 174, 96), out lblCiro), 0, 0);
            kartPanel.Controls.Add(KartOlustur("TOPLAM SİPARİŞ", Color.FromArgb(41, 128, 185), out lblSiparis), 1, 0);
            kartPanel.Controls.Add(KartOlustur("KAYITLI MÜŞTERİ", Color.FromArgb(142, 68, 173), out lblMusteri), 2, 0);
            kartPanel.Controls.Add(KartOlustur("KRİTİK STOK (<=25)", Color.FromArgb(192, 57, 43), out lblKritikStok), 3, 0);

            // Alt Kısım: 2 Grafik Yan Yana
            var grafikPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10)
            };
            grafikPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
            grafikPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));

            pnlBarChart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(8) };
            pnlBarChart.Paint += PnlBarChart_Paint;
            pnlBarChart.Resize += (s, e) => pnlBarChart.Invalidate();

            pnlPieChart = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(8) };
            pnlPieChart.Paint += PnlPieChart_Paint;
            pnlPieChart.Resize += (s, e) => pnlPieChart.Invalidate();

            grafikPanel.Controls.Add(pnlBarChart, 0, 0);
            grafikPanel.Controls.Add(pnlPieChart, 1, 0);

            this.Controls.Add(grafikPanel);
            this.Controls.Add(kartPanel);
            this.Controls.Add(ustBar);
        }

        private Panel KartOlustur(string baslik, Color renk, out Label degerLabel)
        {
            var kart = new Panel { Dock = DockStyle.Fill, BackColor = renk, Margin = new Padding(8), Padding = new Padding(12) };
            var lblBaslik = new Label
            {
                Text = baslik,
                ForeColor = Color.FromArgb(230, 230, 230),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 22
            };
            degerLabel = new Label
            {
                Text = "0",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            kart.Controls.Add(degerLabel);
            kart.Controls.Add(lblBaslik);
            return kart;
        }

        public void VerileriYukle()
        {
            try
            {
                var dtOzet = DbHelper.GetTable(@"
                    SELECT
                        (SELECT ISNULL(SUM(ToplamTutar), 0) FROM SIPARISLER) AS Ciro,
                        (SELECT COUNT(*) FROM SIPARISLER) AS SiparisSayisi,
                        (SELECT COUNT(*) FROM MUSTERILER) AS MusteriSayisi,
                        (SELECT COUNT(*) FROM URUNLER WHERE StokAdedi <= 25 OR AktifMi = 0) AS KritikStok");

                if (dtOzet.Rows.Count > 0)
                {
                    var r = dtOzet.Rows[0];
                    lblCiro.Text = $"{Convert.ToDecimal(r["Ciro"]):N2} TL";
                    lblSiparis.Text = r["SiparisSayisi"].ToString()!;
                    lblMusteri.Text = r["MusteriSayisi"].ToString()!;
                    lblKritikStok.Text = r["KritikStok"].ToString()!;
                }

                // Sütun Grafiği Verisi: Kategori Cirosu
                var dtKat = DbHelper.GetTable(@"
                    SELECT K.KategoriAdi, ISNULL(SUM(SD.AraToplam), 0) AS Ciro
                    FROM KATEGORILER K
                    LEFT JOIN URUNLER U ON K.KategoriID = U.KategoriID
                    LEFT JOIN SIPARIS_DETAYLARI SD ON U.UrunID = SD.UrunID
                    GROUP BY K.KategoriAdi
                    ORDER BY Ciro DESC");

                kategoriVeri = dtKat.AsEnumerable()
                    .Select(r => (r["KategoriAdi"].ToString()!, Convert.ToDecimal(r["Ciro"])))
                    .ToList();

                // Pasta Grafiği Verisi: Sipariş Türü Dağılımı
                var dtTur = DbHelper.GetTable(@"
                    SELECT ST.TurAdi, COUNT(S.SiparisID) AS Adet
                    FROM SIPARIS_TURLERI ST
                    LEFT JOIN SIPARISLER S ON ST.SiparisTurID = S.SiparisTurID
                    GROUP BY ST.TurAdi");

                turVeri = dtTur.AsEnumerable()
                    .Select(r => (r["TurAdi"].ToString()!, Convert.ToInt32(r["Adet"])))
                    .ToList();

                pnlBarChart.Invalidate();
                pnlPieChart.Invalidate();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Grafik verileri yüklenemedi: " + ex.Message);
            }
        }

        // SÜTUN GRAFİĞİ ÇİZİMİ
        private void PnlBarChart_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.DrawString("Kategorilere Göre Gelir Dağılımı (TL)", new Font("Segoe UI", 11, FontStyle.Bold), Brushes.Black, 15, 15);

            if (kategoriVeri.Count == 0 || kategoriVeri.All(x => x.Deger == 0))
            {
                g.DrawString("Henüz satış verisi yok.", new Font("Segoe UI", 10), Brushes.Gray, 20, 60);
                return;
            }

            int sol = 50, sag = 25, ust = 60, alt = 55;
            int genislik = pnlBarChart.Width - sol - sag;
            int yukseklik = pnlBarChart.Height - ust - alt;
            if (genislik <= 0 || yukseklik <= 0) return;

            decimal maxDeger = kategoriVeri.Max(x => x.Deger);
            if (maxDeger == 0) maxDeger = 1;

            // Eksen çizgileri
            using var pen = new Pen(Color.LightGray, 1);
            g.DrawLine(pen, sol, ust, sol, ust + yukseklik);
            g.DrawLine(pen, sol, ust + yukseklik, sol + genislik, ust + yukseklik);

            int barAlan = genislik / kategoriVeri.Count;
            int barGenislik = Math.Min(70, barAlan - 20);

            for (int i = 0; i < kategoriVeri.Count; i++)
            {
                var item = kategoriVeri[i];
                int barYukseklik = (int)((item.Deger / maxDeger) * (yukseklik - 20));
                int x = sol + i * barAlan + (barAlan - barGenislik) / 2;
                int y = ust + yukseklik - barYukseklik;

                using var brush = new SolidBrush(renkler[i % renkler.Length]);
                g.FillRectangle(brush, x, y, barGenislik, barYukseklik);

                // Üstüne tutarı yaz
                string tutarTxt = $"{item.Deger:N0} TL";
                var tutarBoyut = g.MeasureString(tutarTxt, new Font("Segoe UI", 8, FontStyle.Bold));
                g.DrawString(tutarTxt, new Font("Segoe UI", 8, FontStyle.Bold), Brushes.Black, x + (barGenislik - tutarBoyut.Width) / 2, y - 18);

                // Altına kategori adını yaz
                var adBoyut = g.MeasureString(item.Ad, new Font("Segoe UI", 9));
                g.DrawString(item.Ad, new Font("Segoe UI", 9), Brushes.DimGray, x + (barGenislik - adBoyut.Width) / 2, ust + yukseklik + 8);
            }
        }

        // PASTA GRAFİĞİ ÇİZİMİ
        private void PnlPieChart_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            g.DrawString("Sipariş Türlerine Göre Dağılım", new Font("Segoe UI", 11, FontStyle.Bold), Brushes.Black, 15, 15);

            int toplam = turVeri.Sum(x => x.Deger);
            if (toplam == 0)
            {
                g.DrawString("Henüz sipariş yok.", new Font("Segoe UI", 10), Brushes.Gray, 20, 60);
                return;
            }

            int cap = Math.Min(pnlPieChart.Width - 180, pnlPieChart.Height - 90);
            if (cap < 80) cap = 80;
            var rect = new Rectangle(25, 60, cap, cap);

            float baslangicAci = 0;
            int legendY = 70;
            int legendX = rect.Right + 25;

            for (int i = 0; i < turVeri.Count; i++)
            {
                var item = turVeri[i];
                float aci = (item.Deger / (float)toplam) * 360f;
                using var brush = new SolidBrush(renkler[i % renkler.Length]);

                if (aci > 0)
                    g.FillPie(brush, rect, baslangicAci, aci);

                baslangicAci += aci;

                // Sağ tarafa açıklama (Legend) çiz
                g.FillRectangle(brush, legendX, legendY + 3, 14, 14);
                double yuzde = (item.Deger * 100.0) / toplam;
                g.DrawString($"{item.Ad}: {item.Deger} (%{yuzde:0})", new Font("Segoe UI", 9, FontStyle.Bold), Brushes.Black, legendX + 20, legendY);
                legendY += 28;
            }
        }
    }
}