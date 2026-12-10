using ProductionPlanner.Data;

namespace ProductionPlanner.Services;

public static class ProductionService
{
    public static void CreateOrder(string customer, string product, int quantity,
        double width, double height, double plannedCost)
    {
        using var connection = Database.Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO Orders(Customer, Product, Quantity, Width, Height, Status, CreatedAt, PlannedCost)
            VALUES($customer, $product, $quantity, $width, $height, 'Новый', $created, $cost);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$customer", customer);
        command.Parameters.AddWithValue("$product", product);
        command.Parameters.AddWithValue("$quantity", quantity);
        command.Parameters.AddWithValue("$width", width);
        command.Parameters.AddWithValue("$height", height);
        command.Parameters.AddWithValue("$created", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        command.Parameters.AddWithValue("$cost", plannedCost);
        var id = Convert.ToInt64(command.ExecuteScalar());

        foreach (var stage in new[] { "Раскрой", "Обработка", "Сборка" })
        {
            using var stageCommand = connection.CreateCommand();
            stageCommand.Transaction = transaction;
            stageCommand.CommandText = "INSERT INTO ProductionStages(OrderId, Stage) VALUES($id, $stage);";
            stageCommand.Parameters.AddWithValue("$id", id);
            stageCommand.Parameters.AddWithValue("$stage", stage);
            stageCommand.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public static void AddMaterial(string name, string unit, double quantity, double price, double min)
    {
        using var connection = Database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Materials(Name, Unit, Quantity, UnitPrice, MinQuantity)
            VALUES($name, $unit, $quantity, $price, $min);
            """;
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$unit", unit);
        command.Parameters.AddWithValue("$quantity", quantity);
        command.Parameters.AddWithValue("$price", price);
        command.Parameters.AddWithValue("$min", min);
        command.ExecuteNonQuery();
    }

    public static void ReceiveMaterial(long id, double quantity, string note)
        => MoveMaterial(id, quantity, "Приход", note, true);

    public static void ConsumeMaterial(long id, double quantity, string note)
        => MoveMaterial(id, quantity, "Расход", note, false);

    private static void MoveMaterial(long id, double quantity, string type, string note, bool receipt)
    {
        if (quantity <= 0) throw new ArgumentException("Количество должно быть больше нуля.");
        using var connection = Database.Open();
        using var transaction = connection.BeginTransaction();
        using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = receipt
            ? "UPDATE Materials SET Quantity=Quantity+$qty WHERE Id=$id;"
            : "UPDATE Materials SET Quantity=Quantity-$qty WHERE Id=$id AND Quantity >= $qty;";
        update.Parameters.AddWithValue("$qty", quantity);
        update.Parameters.AddWithValue("$id", id);
        if (update.ExecuteNonQuery() == 0)
            throw new InvalidOperationException("Материал не найден или недостаточно остатка на складе.");

        using var log = connection.CreateCommand();
        log.Transaction = transaction;
        log.CommandText = """
            INSERT INTO MaterialMovements(MaterialId, MovementType, Quantity, Note, CreatedAt)
            VALUES($id, $type, $qty, $note, $created);
            """;
        log.Parameters.AddWithValue("$id", id);
        log.Parameters.AddWithValue("$type", type);
        log.Parameters.AddWithValue("$qty", quantity);
        log.Parameters.AddWithValue("$note", note);
        log.Parameters.AddWithValue("$created", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        log.ExecuteNonQuery();
        transaction.Commit();
    }

    public static void UpdateStage(long stageId, string status)
    {
        using var connection = Database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE ProductionStages SET Status=$status WHERE Id=$id;";
        command.Parameters.AddWithValue("$status", status);
        command.Parameters.AddWithValue("$id", stageId);
        command.ExecuteNonQuery();
    }
}
