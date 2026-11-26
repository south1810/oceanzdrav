using OceanZdrav.Data;
using OceanZdrav.Models;
using MySqlConnector;

namespace OceanZdrav.Services;

internal static class BonusCardService
{
    public static List<BonusCard> GetAll()
    {
        var result = new List<BonusCard>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(
            "SELECT id_bonus_card, full_name, phone, email, discount FROM bonus_card ORDER BY full_name",
            connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new BonusCard(
                reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetDecimal(4)));
        }

        return result;
    }

    public static int Insert(string fullName, string phone, string email, decimal discount)
    {
        const string sql = """
            INSERT INTO bonus_card (full_name, phone, email, discount)
            VALUES (@name, @phone, @email, @discount)
            """;

        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@name", fullName);
        command.Parameters.AddWithValue("@phone", phone);
        command.Parameters.AddWithValue("@email", email);
        command.Parameters.AddWithValue("@discount", discount);
        command.ExecuteNonQuery();
        return (int)command.LastInsertedId;
    }

    public static bool Exists(string phone)
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand(
            "SELECT COUNT(*) FROM bonus_card WHERE phone = @phone", connection);
        command.Parameters.AddWithValue("@phone", phone);
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }
}
