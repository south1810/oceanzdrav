using OceanZdrav.Data;
using OceanZdrav.Models;
using MySqlConnector;

namespace OceanZdrav.Services;

internal static class AuthService
{
    /// <summary>Проверка логина (почты) и пароля сотрудника.</summary>
    public static Employee? Authenticate(string email, string password)
    {
        const string sql = """
            SELECT e.id_employee, e.full_name, e.status, e.email, r.id_role, r.name
            FROM employee e
                     JOIN role r ON r.id_role = e.id_role
            WHERE e.email = @email AND e.password = @password
            LIMIT 1
            """;

        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@email", email.Trim());
        command.Parameters.AddWithValue("@password", password);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new Employee(
            reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
            reader.GetString(3), reader.GetInt32(4), reader.GetString(5));
    }
}
