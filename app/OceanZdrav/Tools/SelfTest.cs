using OceanZdrav.Data;
using OceanZdrav.Services;
using MySqlConnector;

namespace OceanZdrav.Tools;

/// <summary>
/// Служебная проверка сквозного сценария «оформление заказа»: создаёт заказ,
/// читает его обратно, сверяет расчёты и удаляет тестовую запись.
/// Запуск: OceanZdrav.exe --selftest &lt;файл-отчёта&gt;
/// </summary>
internal static class SelfTest
{
    public static void Run(string reportPath)
    {
        var report = new List<string>();
        void Log(string message)
        {
            report.Add(message);
            Console.WriteLine(message);
        }

        var pharmacist = AuthService.Authenticate("we3l08z5@gmail.com", "rA19Gu");
        if (pharmacist is null)
        {
            Log("ОШИБКА: авторизация фармацевта не выполнена.");
            return;
        }

        Log($"Авторизация: {pharmacist.FullName}, роль {pharmacist.RoleName}");

        var medicines = MedicineService.GetAll();
        var cards = BonusCardService.GetAll();
        var card = cards.FirstOrDefault(c => c.Discount > 0);
        var before = PurchaseService.GetAll();

        Log($"Заказов до теста: {before.Count}");
        Log($"Клиент: {card?.FullName ?? "без карты"}, скидка {card?.Discount:P0}");

        var first = medicines.First(m => m.Id == 3);
        var second = medicines.First(m => m.Id == 7);
        var selection = new List<(int, int, decimal)>
        {
            (first.Id, 2, first.Price),
            (second.Id, 1, second.Price)
        };

        var gross = selection.Sum(s => s.Item3 * s.Item2);
        var expected = Math.Round(gross * (1 - (card?.Discount ?? 0m)), 2);
        Log($"Ожидаемая стоимость: {gross:N2} без скидки, {expected:N2} со скидкой");

        var id = PurchaseService.Create(pharmacist.Id, card?.Id, "893672",
            "Автотест: оформление заказа", selection);
        Log($"Создан заказ №{id}");

        var created = PurchaseService.GetAll().FirstOrDefault(p => p.Id == id);
        if (created is null)
        {
            Log("ОШИБКА: созданный заказ не найден в представлении v_purchase_summary.");
            return;
        }

        Log($"Прочитано: дата {created.Date:dd.MM.yyyy}, сотрудник {created.EmployeeName}, " +
            $"клиент {created.ClientName}, позиций {created.PositionCount}, кол-во {created.ItemsCount}, " +
            $"без скидки {created.GrossCost:N2}, итого {created.TotalCost:N2}");

        foreach (var line in PurchaseService.GetLines(id))
        {
            Log($"  позиция: {line.MedicineName} × {line.Quantity} = {line.LineCost:N2}");
        }

        var checks = new (string Name, bool Ok)[]
        {
            ("Итоговая стоимость совпадает с расчётной", created.TotalCost == expected),
            ("Стоимость без скидки совпадает", created.GrossCost == gross),
            ("Количество позиций = 2", created.PositionCount == 2),
            ("Количество элементов = 3", created.ItemsCount == 3),
            ("Клиент с бонусной картой сохранён", created.ClientName == card?.FullName),
            ("Номер рецепта сохранён", created.PrescriptionNumber == "893672"),
            ("Сотрудник сохранён", created.EmployeeName == pharmacist.FullName),
            ("Номер заказа = максимальный + 1", created.Id == before.Max(p => p.Id) + 1),
            ("Препарат из заказа нельзя удалить", MedicineService.IsUsedInPurchases(first.Id)),
            ("Препарат по рецепту нельзя удалить", MedicineService.IsPrescriptionOnly(6))
        };

        foreach (var (name, ok) in checks)
        {
            Log($"{(ok ? "OK  " : "FAIL")} {name}");
        }

        Delete(id);
        Log($"Тестовый заказ №{id} удалён. Заказов после теста: {PurchaseService.GetAll().Count}");

        File.WriteAllLines(reportPath, report);
        Application.Exit();
    }

    private static void Delete(int id)
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand("DELETE FROM purchase WHERE id_purchase = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }
}
