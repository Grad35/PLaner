using Microsoft.Data.Sqlite;

namespace ProductionPlanner.Data;

public static class Database
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ProductionPlanner");
    private static readonly string DbPath = Path.Combine(Folder, "production.db");

    public static SqliteConnection Open()
    {
        Directory.CreateDirectory(Folder);
        var connection = new SqliteConnection($"Data Source={DbPath}");
        connection.Open();
        return connection;
    }

    public static string DatabasePath => DbPath;

    public static void Initialize()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
        PRAGMA foreign_keys = ON;
        CREATE TABLE IF NOT EXISTS Materials (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL,
            Unit TEXT NOT NULL DEFAULT 'шт.',
            Quantity REAL NOT NULL DEFAULT 0,
            UnitPrice REAL NOT NULL DEFAULT 0,
            MinQuantity REAL NOT NULL DEFAULT 0
        );
        CREATE TABLE IF NOT EXISTS Orders (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Customer TEXT NOT NULL,
            Product TEXT NOT NULL,
            Quantity INTEGER NOT NULL,
            Width REAL NOT NULL DEFAULT 0,
            Height REAL NOT NULL DEFAULT 0,
            Status TEXT NOT NULL DEFAULT 'Новый',
            CreatedAt TEXT NOT NULL,
            PlannedCost REAL NOT NULL DEFAULT 0
        );
        CREATE TABLE IF NOT EXISTS ProductionStages (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            OrderId INTEGER NOT NULL,
            Stage TEXT NOT NULL,
            Status TEXT NOT NULL DEFAULT 'Ожидает',
            FOREIGN KEY(OrderId) REFERENCES Orders(Id) ON DELETE CASCADE
        );
        CREATE TABLE IF NOT EXISTS MaterialMovements (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            MaterialId INTEGER NOT NULL,
            MovementType TEXT NOT NULL,
            Quantity REAL NOT NULL,
            Note TEXT,
            CreatedAt TEXT NOT NULL,
            FOREIGN KEY(MaterialId) REFERENCES Materials(Id)
        );
        """;
        command.ExecuteNonQuery();

        using var count = connection.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM Materials;";
        if (Convert.ToInt32(count.ExecuteScalar()) == 0)
        {
            using var seed = connection.CreateCommand();
            seed.CommandText = """
            INSERT INTO Materials(Name, Unit, Quantity, UnitPrice, MinQuantity) VALUES
            ('ЛДСП 16 мм', 'лист', 12, 1850, 3),
            ('Кромка ПВХ 2 мм', 'м', 120, 18, 20),
            ('Саморез 3.5×16', 'шт.', 800, 0.8, 100),
            ('Фанера 10 мм', 'лист', 6, 1250, 2);
            """;
            seed.ExecuteNonQuery();
        }
    }
}
