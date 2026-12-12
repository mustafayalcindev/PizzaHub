using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace PizzaDukkaniOtomasyon
{
    public static class Oturum
    {
        public static int KullaniciID { get; set; }
        public static string KullaniciAdi { get; set; } = "";
        public static string RolAdi { get; set; } = "";
        public static bool OkumaYetkisi { get; set; }
        public static bool EklemeYetkisi { get; set; }
        public static bool GuncellemeYetkisi { get; set; }
        public static bool SilmeYetkisi { get; set; }
    }

    public static class DbHelper
    {
        public static string ConnectionString =
            @"Server=.\SQLEXPRESS;Database=SiparisDB;Trusted_Connection=True;TrustServerCertificate=True;";

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        // '1234' gibi şifreleri SQL'deki SHA-256 formatına çevirir
        public static string Sha256Hash(string text)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(text));
            var sb = new StringBuilder();
            foreach (byte b in bytes)
                sb.Append(b.ToString("X2")); // Büyük harf HEX
            return sb.ToString();
        }

        // SELECT sorgularını DataTable olarak döndürür
        public static DataTable GetTable(string query, params SqlParameter[] parameters)
        {
            using var conn = GetConnection();
            using var cmd = new SqlCommand(query, conn);
            if (parameters != null && parameters.Length > 0)
                cmd.Parameters.AddRange(parameters);

            using var adapter = new SqlDataAdapter(cmd);
            var dt = new DataTable();
            adapter.Fill(dt);
            return dt;
        }

        // INSERT / UPDATE / DELETE sorgularını çalıştırır
        public static int ExecuteNonQuery(string query, params SqlParameter[] parameters)
        {
            using var conn = GetConnection();
            using var cmd = new SqlCommand(query, conn);
            if (parameters != null && parameters.Length > 0)
                cmd.Parameters.AddRange(parameters);

            conn.Open();
            return cmd.ExecuteNonQuery();
        }
    }
}