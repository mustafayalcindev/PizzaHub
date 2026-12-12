using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace PizzaDukkaniOtomasyon
{
    public partial class Form1 : Form
    {
        private TextBox txtKullaniciAdi = null!;
        private TextBox txtSifre = null!;
        private Button btnGiris = null!;
        private CheckBox chkSifreGoster = null!;

        // Kenarlıksız pencereyi sürüklemek için
        private bool surukleniyor = false;
        private Point baslangicNoktasi;

        private readonly Color RenkKoyu = Color.FromArgb(15, 23, 42);      // #0F172A
        private readonly Color RenkMavi = Color.FromArgb(59, 130, 246);    // #3B82F6
        private readonly Color RenkMaviHover = Color.FromArgb(37, 99, 235);// #2563EB
        private readonly Color RenkInputBg = Color.FromArgb(241, 245, 249);// #F1F5F9
        private readonly Color RenkYazi = Color.FromArgb(30, 41, 59);      // #1E293B
        private readonly Color RenkSoluk = Color.FromArgb(100, 116, 139);  // #64748B

        public Form1()
        {
            InitializeComponent();
            ArayuzuKur();
        }

        private void ArayuzuKur()
        {
            this.Text = "PizzaHub - Giriş";
            this.Size = new Size(720, 430);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9.5f);

            // Dış çerçeve çizgisi
            this.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(203, 213, 225), 1);
                e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
            };

            // SOL PANEL (KOYU MARKA ALANI)
            var pnlSol = new Panel
            {
                Dock = DockStyle.Left,
                Width = 285,
                BackColor = RenkKoyu
            };
            SuruklemeEkle(pnlSol);

            var lblIkon = new Label
            {
                Text = "🍕",
                Font = new Font("Segoe UI Emoji", 42),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(285, 85),
                Location = new Point(0, 105),
                TextAlign = ContentAlignment.MiddleCenter
            };
            SuruklemeEkle(lblIkon);

            var lblMarka = new Label
            {
                Text = "PizzaHub",
                Font = new Font("Segoe UI", 22, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Size = new Size(285, 45),
                Location = new Point(0, 195),
                TextAlign = ContentAlignment.MiddleCenter
            };
            SuruklemeEkle(lblMarka);

            var lblSlogan = new Label
            {
                Text = "Restoran & Sipariş Yönetim Paneli",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = false,
                Size = new Size(285, 25),
                Location = new Point(0, 242),
                TextAlign = ContentAlignment.MiddleCenter
            };
            SuruklemeEkle(lblSlogan);

            var lblVersiyon = new Label
            {
                Text = "v1.0 • SQL Server Otomasyon",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(71, 85, 105),
                Dock = DockStyle.Bottom,
                Height = 40,
                TextAlign = ContentAlignment.MiddleCenter
            };
            SuruklemeEkle(lblVersiyon);

            pnlSol.Controls.AddRange(new Control[] { lblIkon, lblMarka, lblSlogan, lblVersiyon });

            // SAĞ PANEL (GİRİŞ FORMU)
            var pnlSag = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };
            SuruklemeEkle(pnlSag);

            // Sağ üst kapatma butonu
            var btnKapat = new Button
            {
                Text = "✕",
                Size = new Size(36, 36),
                Location = new Point(390, 8),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = RenkSoluk,
                Font = new Font("Segoe UI", 11),
                Cursor = Cursors.Hand
            };
            btnKapat.FlatAppearance.BorderSize = 0;
            btnKapat.FlatAppearance.MouseOverBackColor = Color.FromArgb(254, 226, 226);
            btnKapat.MouseEnter += (s, e) => btnKapat.ForeColor = Color.FromArgb(220, 38, 38);
            btnKapat.MouseLeave += (s, e) => btnKapat.ForeColor = RenkSoluk;
            btnKapat.Click += (s, e) => Application.Exit();

            var lblHosgeldin = new Label
            {
                Text = "Hoş Geldiniz",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = RenkYazi,
                Location = new Point(50, 58),
                AutoSize = true
            };

            var lblAltBaslik = new Label
            {
                Text = "Devam etmek için hesabınıza giriş yapın",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = RenkSoluk,
                Location = new Point(52, 95),
                AutoSize = true
            };

            // Kullanıcı Adı
            var lblUser = new Label
            {
                Text = "Kullanıcı Adı",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = RenkYazi,
                Location = new Point(52, 145),
                AutoSize = true
            };
            var pnlUserInput = ModernInputOlustur(52, 170, 330, false, "Admin", out txtKullaniciAdi);

            // Şifre
            var lblPass = new Label
            {
                Text = "Şifre",
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = RenkYazi,
                Location = new Point(52, 222),
                AutoSize = true
            };
            var pnlPassInput = ModernInputOlustur(52, 247, 330, true, "1234", out txtSifre);

            // Şifreyi Göster
            chkSifreGoster = new CheckBox
            {
                Text = "Şifreyi göster",
                ForeColor = RenkSoluk,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(52, 294),
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            chkSifreGoster.CheckedChanged += (s, e) =>
            {
                txtSifre.UseSystemPasswordChar = !chkSifreGoster.Checked;
            };

            // Giriş Butonu
            btnGiris = new Button
            {
                Text = "Giriş Yap",
                Location = new Point(52, 332),
                Size = new Size(330, 42),
                BackColor = RenkMavi,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnGiris.FlatAppearance.BorderSize = 0;
            btnGiris.FlatAppearance.MouseOverBackColor = RenkMaviHover;
            btnGiris.Click += BtnGiris_Click;

            pnlSag.Controls.AddRange(new Control[]
            {
                btnKapat, lblHosgeldin, lblAltBaslik,
                lblUser, pnlUserInput,
                lblPass, pnlPassInput,
                chkSifreGoster, btnGiris
            });

            this.Controls.Add(pnlSag);
            this.Controls.Add(pnlSol);
            this.AcceptButton = btnGiris;
        }

        private Panel ModernInputOlustur(int x, int y, int genislik, bool sifreMi, string varsayilan, out TextBox txt)
        {
            var kutu = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(genislik, 38),
                BackColor = RenkInputBg,
                Padding = new Padding(12, 9, 12, 6)
            };

            txt = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = RenkInputBg,
                ForeColor = RenkYazi,
                Font = new Font("Segoe UI", 10.5f),
                Text = varsayilan,
                UseSystemPasswordChar = sifreMi
            };

            kutu.Controls.Add(txt);
            return kutu;
        }

        private void SuruklemeEkle(Control ctrl)
        {
            ctrl.MouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    surukleniyor = true;
                    baslangicNoktasi = new Point(e.X, e.Y);
                }
            };
            ctrl.MouseMove += (s, e) =>
            {
                if (surukleniyor)
                {
                    Point p = this.PointToScreen(e.Location);
                    this.Location = new Point(p.X - baslangicNoktasi.X, p.Y - baslangicNoktasi.Y);
                }
            };
            ctrl.MouseUp += (s, e) => surukleniyor = false;
        }

        private void BtnGiris_Click(object? sender, EventArgs e)
        {
            string kullaniciAdi = txtKullaniciAdi.Text.Trim();
            string sifreHash = DbHelper.Sha256Hash(txtSifre.Text);

            string query = @"
                SELECT K.KullaniciID, K.KullaniciAdi, R.RolAdi,
                       R.OkumaYetkisi, R.EklemeYetkisi, R.GuncellemeYetkisi, R.SilmeYetkisi
                FROM KULLANICILAR K
                INNER JOIN ROLLER R ON K.RolID = R.RolID
                WHERE K.KullaniciAdi = @kadi AND K.SifreHash = @sifre";

            try
            {
                var dt = DbHelper.GetTable(query,
                    new SqlParameter("@kadi", kullaniciAdi),
                    new SqlParameter("@sifre", sifreHash));

                if (dt.Rows.Count == 1)
                {
                    var row = dt.Rows[0];
                    Oturum.KullaniciID = Convert.ToInt32(row["KullaniciID"]);
                    Oturum.KullaniciAdi = row["KullaniciAdi"].ToString()!;
                    Oturum.RolAdi = row["RolAdi"].ToString()!;
                    Oturum.OkumaYetkisi = Convert.ToBoolean(row["OkumaYetkisi"]);
                    Oturum.EklemeYetkisi = Convert.ToBoolean(row["EklemeYetkisi"]);
                    Oturum.GuncellemeYetkisi = Convert.ToBoolean(row["GuncellemeYetkisi"]);
                    Oturum.SilmeYetkisi = Convert.ToBoolean(row["SilmeYetkisi"]);

                    this.Hide();
                    var anaForm = new AnaForm();
                    anaForm.FormClosed += (s, args) => this.Close();
                    anaForm.Show();
                }
                else
                {
                    MessageBox.Show("Kullanıcı adı veya şifre hatalı!", "Giriş Başarısız",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Veritabanı bağlantı hatası:\n" + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}