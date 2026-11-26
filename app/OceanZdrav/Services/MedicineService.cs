using OceanZdrav.Data;
using OceanZdrav.Models;
using MySqlConnector;

namespace OceanZdrav.Services;

/// <summary>Работа со справочником препаратов (список витрины и CRUD администратора).</summary>
internal static class MedicineService
{
    public static List<Medicine> GetAll()
    {
        const string sql = """
            SELECT id_medicine, name, price, discount, stock, batch_number, image_path,
                   has_analogue, supplier_name, release_type, requires_prescription
            FROM v_medicine_card
            ORDER BY id_medicine
            """;

        var result = new List<Medicine>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Medicine(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetDecimal(2),
                reader.GetDecimal(3),
                reader.GetInt32(4),
                reader.GetString(5),
                reader.IsDBNull(6) ? null : reader.GetString(6),
                reader.GetString(7),
                reader.GetString(8),
                reader.GetString(9),
                reader.GetBoolean(10)));
        }

        return result;
    }

    public static List<Supplier> GetSuppliers()
    {
        var result = new List<Supplier>();
        using var connection = Database.Open();
        using var command = new MySqlCommand("SELECT id_supplier, name FROM supplier ORDER BY name", connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Supplier(reader.GetInt32(0), reader.GetString(1)));
        }

        return result;
    }

    public static List<ReleaseType> GetReleaseTypes()
    {
        var result = new List<ReleaseType>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(
            "SELECT id_release_type, name, requires_prescription FROM release_type ORDER BY id_release_type",
            connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new ReleaseType(reader.GetInt32(0), reader.GetString(1), reader.GetBoolean(2)));
        }

        return result;
    }

    public static int Count()
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand("SELECT COUNT(*) FROM medicine", connection);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    /// <summary>Препарат присутствует в покупках — удалять нельзя.</summary>
    public static bool IsUsedInPurchases(int id)
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM purchase_item WHERE id_medicine = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    /// <summary>Препарат отпускается только по рецепту — удалять нельзя.</summary>
    public static bool IsPrescriptionOnly(int id)
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand("""
            SELECT requires_prescription
            FROM medicine m JOIN release_type r ON r.id_release_type = m.id_release
            WHERE m.id_medicine = @id
            """, connection);
        command.Parameters.AddWithValue("@id", id);
        var value = command.ExecuteScalar();
        return value is not null && Convert.ToBoolean(value);
    }

    public static void Insert(string name, decimal price, decimal discount, int stock,
        string batch, string? imagePath, string? analogue, int supplierId, int releaseId)
    {
        const string sql = """
            INSERT INTO medicine (name, price, discount, stock, batch_number,
                                  image_path, has_analogue, id_supplier, id_release)
            VALUES (@name, @price, @discount, @stock, @batch, @image, @analogue, @supplier, @release)
            """;

        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        Fill(command, name, price, discount, stock, batch, imagePath, analogue, supplierId, releaseId);
        command.ExecuteNonQuery();
    }

    public static void Update(int id, string name, decimal price, decimal discount, int stock,
        string batch, string? imagePath, string? analogue, int supplierId, int releaseId)
    {
        const string sql = """
            UPDATE medicine
            SET name = @name, price = @price, discount = @discount, stock = @stock,
                batch_number = @batch, image_path = @image, has_analogue = @analogue,
                id_supplier = @supplier, id_release = @release
            WHERE id_medicine = @id
            """;

        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        Fill(command, name, price, discount, stock, batch, imagePath, analogue, supplierId, releaseId);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public static void Delete(int id)
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand("DELETE FROM medicine WHERE id_medicine = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    private static void Fill(MySqlCommand command, string name, decimal price, decimal discount,
        int stock, string batch, string? imagePath, string? analogue, int supplierId, int releaseId)
    {
        command.Parameters.AddWithValue("@name", name);
        command.Parameters.AddWithValue("@price", price);
        command.Parameters.AddWithValue("@discount", discount);
        command.Parameters.AddWithValue("@stock", stock);
        command.Parameters.AddWithValue("@batch", batch);
        command.Parameters.AddWithValue("@image", (object?)imagePath ?? DBNull.Value);
        command.Parameters.AddWithValue("@analogue", (object?)analogue ?? DBNull.Value);
        command.Parameters.AddWithValue("@supplier", supplierId);
        command.Parameters.AddWithValue("@release", releaseId);
    }
}
