using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace Digital.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        public DatabaseService()
        {
            // Создаем базу в папке с приложением
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "db", "database.db");
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            _connectionString = $"Data Source={path}";
        }

        public void InitializeDatabase()
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();

            // Включаем WAL режим для многопоточности
            using var cmdWAL = conn.CreateCommand();
            cmdWAL.CommandText = "PRAGMA journal_mode=WAL;";
            cmdWAL.ExecuteNonQuery();

            // Создаем таблицы
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Products (
                    Id TEXT PRIMARY KEY,
                    Article TEXT UNIQUE,
                    Type TEXT,
                    Name TEXT,
                    BrandId INTEGER,
                    SpecData TEXT,
                    RRP REAL,
                    Status TEXT
                );
                
                CREATE TABLE IF NOT EXISTS PriceHistory (
                    Id TEXT PRIMARY KEY,
                    ProductId TEXT,
                    OldPrice REAL,
                    NewPrice REAL,
                    ChangedAt DATETIME,
                    ChangedBy TEXT
                );

                CREATE TABLE IF NOT EXISTS Projects (
                    Id TEXT PRIMARY KEY,
                    ProjectNo TEXT UNIQUE,
                    CompanyName TEXT,
                    ManagerName TEXT,
                    Region TEXT,
                    Date TEXT,
                    Status TEXT,
                    DocsLink TEXT
                );

                CREATE TABLE IF NOT EXISTS ProjectEquipments (
                    Id TEXT PRIMARY KEY,
                    ProjectId TEXT,
                    ProductId TEXT,
                    Quantity REAL,
                    RawText TEXT
                );

                CREATE TABLE IF NOT EXISTS Companies (
                    Id TEXT PRIMARY KEY,
                    Name TEXT,
                    INN TEXT UNIQUE
                );

                CREATE TABLE IF NOT EXISTS Files (
                    Id TEXT PRIMARY KEY,
                    ProductId TEXT,
                    FilePath TEXT,
                    FileType TEXT
                );
                
                -- Индексы для ускорения поиска
                CREATE INDEX IF NOT EXISTS idx_products_article ON Products(Article);
                CREATE INDEX IF NOT EXISTS idx_products_type ON Products(Type);
                CREATE INDEX IF NOT EXISTS idx_products_brand ON Products(BrandId);
                CREATE INDEX IF NOT EXISTS idx_products_status ON Products(Status);
            ";
            cmd.ExecuteNonQuery();
        }

        public int GetProductCount()
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM Products";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public int GetProjectCount()
        {
            using var conn = new SqliteConnection(_connectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM Projects";
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public string GetConnectionString()
        {
            return _connectionString;
        }
    }
}