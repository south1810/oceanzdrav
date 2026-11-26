using OceanZdrav.Data;
using OceanZdrav.Models;
using MySqlConnector;

namespace OceanZdrav.Services;

internal static class PurchaseService
{
    public static List<PurchaseSummary> GetAll()
    {
        const string sql = """
            SELECT id_purchase, purchase_date, employee_name, client_name, client_discount,
                   position_count, items_count, gross_cost, total_cost,
                   prescription_number, comment
            FROM v_purchase_summary
            ORDER BY id_purchase
            """;

        var result = new List<PurchaseSummary>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new PurchaseSummary(
                reader.GetInt32(0),
                reader.GetDateTime(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetDecimal(4),
                Convert.ToInt32(reader.GetValue(5)),
                Convert.ToInt32(reader.GetValue(6)),
                reader.GetDecimal(7),
                reader.GetDecimal(8),
                reader.IsDBNull(9) ? null : reader.GetString(9),
                reader.IsDBNull(10) ? null : reader.GetString(10)));
        }

        return result;
    }

    public static List<PurchaseLine> GetLines(int purchaseId)
    {
        const string sql = """
            SELECT medicine_name, quantity, unit_price, line_cost
            FROM v_purchase_item_detail
            WHERE id_purchase = @id
            ORDER BY id_purchase_item
            """;

        var result = new List<PurchaseLine>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@id", purchaseId);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new PurchaseLine(
                reader.GetString(0), reader.GetInt32(1),
                reader.GetDecimal(2), reader.GetDecimal(3)));
        }

        return result;
    }

    /// <summary>
    /// Оформление покупки: номер формируется автоматически (+1 к максимальному),
    /// дата подставляется в момент сохранения.
    /// </summary>
    public static int Create(int employeeId, int? bonusCardId, string? prescriptionNumber,
        string? comment, IEnumerable<(int MedicineId, int Quantity, decimal UnitPrice)> items)
    {
        var positions = items.Where(i => i.Quantity > 0).ToList();
        if (positions.Count == 0)
        {
            throw new InvalidOperationException(
                "В заказе должна быть хотя бы одна позиция с количеством больше нуля.");
        }

        using var connection = Database.Open();
        using var transaction = connection.BeginTransaction();

        var id = Convert.ToInt32(new MySqlCommand(
            "SELECT COALESCE(MAX(id_purchase), 0) + 1 FROM purchase FOR UPDATE",
            connection, transaction).ExecuteScalar());

        using (var command = new MySqlCommand("""
                   INSERT INTO purchase (id_purchase, purchase_date, id_employee, id_bonus_card,
                                         prescription_number, comment)
                   VALUES (@id, @date, @employee, @card, @prescription, @comment)
                   """, connection, transaction))
        {
            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@date", DateTime.Today);
            command.Parameters.AddWithValue("@employee", employeeId);
            command.Parameters.AddWithValue("@card", (object?)bonusCardId ?? DBNull.Value);
            command.Parameters.AddWithValue("@prescription", (object?)prescriptionNumber ?? DBNull.Value);
            command.Parameters.AddWithValue("@comment", (object?)comment ?? DBNull.Value);
            command.ExecuteNonQuery();
        }

        foreach (var (medicineId, quantity, unitPrice) in positions)
        {
            using var command = new MySqlCommand("""
                INSERT INTO purchase_item (id_purchase, id_medicine, quantity, unit_price)
                VALUES (@purchase, @medicine, @quantity, @price)
                """, connection, transaction);
            command.Parameters.AddWithValue("@purchase", id);
            command.Parameters.AddWithValue("@medicine", medicineId);
            command.Parameters.AddWithValue("@quantity", quantity);
            command.Parameters.AddWithValue("@price", unitPrice);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
        return id;
    }

    /// <summary>Проверка существования рецепта и срока его действия.</summary>
    public static (bool Found, DateTime? ValidUntil, string? ClientName) FindPrescription(string number)
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand("""
            SELECT pr.valid_until, b.full_name
            FROM prescription pr
                     JOIN bonus_card b ON b.id_bonus_card = pr.id_bonus_card
            WHERE pr.number = @number
            LIMIT 1
            """, connection);
        command.Parameters.AddWithValue("@number", number.Trim());
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return (false, null, null);
        }

        return (true, reader.GetDateTime(0), reader.GetString(1));
    }
}
