using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace PizzaDukkaniOtomasyon
{
    public class AdminPanel : UserControl
    {
        private DataGridView dgvKullanicilar = null!;
        private TextBox txtYeniKadi = null!, txtYeniSifre = null!;
        private ComboBox cmbRol = null!;

        public AdminPanel()
        {
            this.Dock = DockStyle.Fill;
            ArayuzuKur();
            RolleriYukle();
            KullanicilariYukle();
        }

        private void ArayuzuKur()
        {
            // ÜST KISIM: Kullanıcı Yönetimi
            var grpKullanici = new GroupBox
            {
                Text = "Kullanıcı ve Yetki Yönetimi (Sadece Admin)",
                Dock = DockStyle.Top,
                Height = 320,
                Padding = new Padding(10)
            };

            var ustBar = new Panel { Dock = DockStyle.Top, Height = 45 };
            txtYeniKadi = new TextBox { Location = new Point(5, 10), Width = 140, PlaceholderText = "Kullanıcı Adı" };
            txtYeniSifre = new TextBox { Location = new Point(155, 10), Width = 120, PlaceholderText = "Şifre", PasswordChar = '*' };
            cmbRol = new ComboBox { Location = new Point(285, 10), Width = 130, DropDownStyle = ComboBoxStyle.DropDownList };

            var btnEkle = new Button
            {
                Text = "Kullanıcı Ekle",
                Location = new Point(425, 8),
                Width = 120,
                Height = 28,
                BackColor = Color.FromArgb(46, 125, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnEkle.Click += BtnKullaniciEkle_Click;

            var btnSil = new Button
            {
                Text = "Seçili Kullanıcıyı Sil",
                Location = new Point(555, 8),
                Width = 145,
                Height = 28,
                BackColor = Color.Firebrick,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnSil.Click += BtnKullaniciSil_Click;

            ustBar.Controls.AddRange(new Control[] { txtYeniKadi, txtYeniSifre, cmbRol, btnEkle, btnSil });

            dgvKullanicilar = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White
            };

            grpKullanici.Controls.Add(dgvKullanicilar);
            grpKullanici.Controls.Add(ustBar);

            // ALT KISIM: Yedekleme ve Excel (CSV) İşlemleri
            var grpSistem = new GroupBox
            {
                Text = "Veritabanı Yedekleme (BACKUP / RESTORE) ve Excel (CSV) İçe / Dışa Aktarma",
                Dock = DockStyle.Fill,
                Padding = new Padding(15)
            };

            var btnYedekAl = new Button
            {
                Text = "Veritabanı Yedeği Al (.bak)",
                Location = new Point(20, 35),
                Width = 220,
                Height = 40,
                BackColor = Color.SteelBlue,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnYedekAl.Click += BtnYedekAl_Click;

            var btnYedektenDon = new Button
            {
                Text = "Yedekten Geri Yükle (.bak)",
                Location = new Point(255, 35),
                Width = 220,
                Height = 40,
                BackColor = Color.DarkOrange,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnYedektenDon.Click += BtnYedektenDon_Click;

            var btnExport = new Button
            {
                Text = "Müşterileri Excel (CSV) Aktar",
                Location = new Point(20, 95),
                Width = 220,
                Height = 40
            };
            btnExport.Click += BtnCsvExport_Click;

            var btnImport = new Button
            {
                Text = "Excel (CSV) Müşteri İçe Aktar",
                Location = new Point(255, 95),
                Width = 220,
                Height = 40
            };
            btnImport.Click += BtnCsvImport_Click;

            var lblBilgi = new Label
            {
                Text = "İçe aktarma CSV formatı: Ad;Soyad;Telefon (Her satırda bir müşteri)",
                Location = new Point(20, 145),
                AutoSize = true,
                ForeColor = Color.DimGray
            };

            grpSistem.Controls.AddRange(new Control[] { btnYedekAl, btnYedektenDon, btnExport, btnImport, lblBilgi });

            this.Controls.Add(grpSistem);
            this.Controls.Add(grpKullanici);
        }

        // ================= KULLANICI YÖNETİMİ =================
        private void RolleriYukle()
        {
            cmbRol.DataSource = DbHelper.GetTable("SELECT RolID, RolAdi FROM ROLLER");
            cmbRol.DisplayMember = "RolAdi";
            cmbRol.ValueMember = "RolID";
        }

        private void KullanicilariYukle()
        {
            string query = @"
                SELECT K.KullaniciID, K.KullaniciAdi, R.RolAdi,
                       R.OkumaYetkisi, R.EklemeYetkisi, R.GuncellemeYetkisi, R.SilmeYetkisi
                FROM KULLANICILAR K
                INNER JOIN ROLLER R ON K.RolID = R.RolID
                ORDER BY K.KullaniciID";
            dgvKullanicilar.DataSource = DbHelper.GetTable(query);
        }

        private void BtnKullaniciEkle_Click(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtYeniKadi.Text) || string.IsNullOrWhiteSpace(txtYeniSifre.Text))
            {
                MessageBox.Show("Kullanıcı adı ve şifre boş olamaz.");
                return;
            }

            try
            {
                string hash = DbHelper.Sha256Hash(txtYeniSifre.Text);
                DbHelper.ExecuteNonQuery(
                    "INSERT INTO KULLANICILAR (RolID, KullaniciAdi, SifreHash) VALUES (@rol, @kadi, @hash)",
                    new SqlParameter("@rol", cmbRol.SelectedValue),
                    new SqlParameter("@kadi", txtYeniKadi.Text.Trim()),
                    new SqlParameter("@hash", hash));

                txtYeniKadi.Clear();
                txtYeniSifre.Clear();
                KullanicilariYukle();
                MessageBox.Show("Yeni kullanıcı eklendi.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hata (Kullanıcı adı benzersiz olmalıdır): " + ex.Message);
            }
        }

        private void BtnKullaniciSil_Click(object? sender, EventArgs e)
        {
            if (dgvKullanicilar.CurrentRow == null) return;
            int id = Convert.ToInt32(dgvKullanicilar.CurrentRow.Cells["KullaniciID"].Value);

            if (id == Oturum.KullaniciID)
            {
                MessageBox.Show("Aktif giriş yaptığınız kendi hesabınızı silemezsiniz.");
                return;
            }

            try
            {
                DbHelper.ExecuteNonQuery("DELETE FROM KULLANICILAR WHERE KullaniciID = @id", new SqlParameter("@id", id));
                KullanicilariYukle();
                MessageBox.Show("Kullanıcı silindi.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Bu kullanıcının geçmiş sipariş kayıtları olduğu için silinemedi.\nDetay: " + ex.Message);
            }
        }

        // ================= BACKUP / RESTORE =================
        private string SqlVarsayilanYedekKlasoru()
        {
            try
            {
                var dt = DbHelper.GetTable("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500))");
                if (dt.Rows.Count > 0 && dt.Rows[0][0] != DBNull.Value)
                    return dt.Rows[0][0].ToString()!;
            }
            catch { }
            return @"C:\";
        }

        private void BtnYedekAl_Click(object? sender, EventArgs e)
        {
            using var sfd = new SaveFileDialog
            {
                InitialDirectory = SqlVarsayilanYedekKlasoru(),
                Filter = "SQL Yedek Dosyası (*.bak)|*.bak",
                FileName = $"SiparisDB_{DateTime.Now:yyyyMMdd_HHmm}.bak"
            };

            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                DbHelper.ExecuteNonQuery(
                    "BACKUP DATABASE [SiparisDB] TO DISK = @path WITH FORMAT, INIT;",
                    new SqlParameter("@path", sfd.FileName));

                MessageBox.Show($"Yedek başarıyla alındı!\nKonum: {sfd.FileName}", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Yedekleme hatası (SQL Server varsayılan Backup klasörünü seçtiğinizden emin olun):\n" + ex.Message);
            }
        }

        private void BtnYedektenDon_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog
            {
                InitialDirectory = SqlVarsayilanYedekKlasoru(),
                Filter = "SQL Yedek Dosyası (*.bak)|*.bak"
            };

            if (ofd.ShowDialog() != DialogResult.OK) return;

            var onay = MessageBox.Show("Mevcut veritabanı seçilen yedekle değiştirilecek. Devam edilsin mi?",
                "Yedekten Dön", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (onay != DialogResult.Yes) return;

            try
            {
                SqlConnection.ClearAllPools();
                var builder = new SqlConnectionStringBuilder(DbHelper.ConnectionString) { InitialCatalog = "master" };

                using var conn = new SqlConnection(builder.ConnectionString);
                conn.Open();

                string sql = @"
                    ALTER DATABASE [SiparisDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    RESTORE DATABASE [SiparisDB] FROM DISK = @path WITH REPLACE;
                    ALTER DATABASE [SiparisDB] SET MULTI_USER;";

                using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@path", ofd.FileName);
                cmd.ExecuteNonQuery();

                SqlConnection.ClearAllPools();
                MessageBox.Show("Veritabanı yedekten başarıyla geri yüklendi!", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                KullanicilariYukle();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Geri yükleme hatası:\n" + ex.Message);
            }
        }

        // ================= EXCEL (CSV) EXPORT / IMPORT =================
        private void BtnCsvExport_Click(object? sender, EventArgs e)
        {
            using var sfd = new SaveFileDialog
            {
                Filter = "CSV (Excel) Dosyası (*.csv)|*.csv",
                FileName = $"Musteriler_{DateTime.Now:yyyyMMdd}.csv"
            };

            if (sfd.ShowDialog() != DialogResult.OK) return;

            try
            {
                var dt = DbHelper.GetTable("SELECT Ad, Soyad, Telefon FROM MUSTERILER ORDER BY MusteriID");
                var sb = new StringBuilder();
                sb.AppendLine("Ad;Soyad;Telefon");

                foreach (DataRow row in dt.Rows)
                    sb.AppendLine($"{row["Ad"]};{row["Soyad"]};{row["Telefon"]}");

                // UTF-8 BOM ile kaydediyoruz ki Türkçe Excel harfleri bozmasın
                File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                MessageBox.Show("Müşteriler CSV olarak dışa aktarıldı!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Dışa aktarma hatası: " + ex.Message);
            }
        }

        private void BtnCsvImport_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog { Filter = "CSV Dosyası (*.csv)|*.csv" };
            if (ofd.ShowDialog() != DialogResult.OK) return;

            int eklenen = 0, atlanan = 0;
            try
            {
                var satirlar = File.ReadAllLines(ofd.FileName, Encoding.UTF8);
                for (int i = 0; i < satirlar.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(satirlar[i])) continue;
                    var parcalar = satirlar[i].Split(new[] { ';', ',' });
                    if (parcalar.Length < 3) continue;

                    // Başlık satırını atla
                    if (i == 0 && parcalar[0].Trim().Equals("Ad", StringComparison.OrdinalIgnoreCase)) continue;

                    try
                    {
                        DbHelper.ExecuteNonQuery(
                            "INSERT INTO MUSTERILER (Ad, Soyad, Telefon) VALUES (@ad, @soyad, @tel)",
                            new SqlParameter("@ad", parcalar[0].Trim()),
                            new SqlParameter("@soyad", parcalar[1].Trim()),
                            new SqlParameter("@tel", parcalar[2].Trim()));
                        eklenen++;
                    }
                    catch
                    {
                        atlanan++; // Telefon zaten kayıtlıysa atlar
                    }
                }

                MessageBox.Show($"İçe aktarma tamamlandı!\nEklenen: {eklenen}\nAtlanan (mevcut/hatalı): {atlanan}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("İçe aktarma hatası: " + ex.Message);
            }
        }
    }
}