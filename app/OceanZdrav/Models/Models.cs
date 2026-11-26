namespace OceanZdrav.Models;

/// <summary>Сотрудник аптеки, вошедший в систему.</summary>
internal sealed record Employee(int Id, string FullName, string Status, string Email, int RoleId, string RoleName)
{
    public bool IsAdministrator =>
        string.Equals(RoleName, "Администратор", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Лекарственный препарат в списке витрины.</summary>
internal sealed record Medicine(
    int Id,
    string Name,
    decimal Price,
    decimal Discount,
    int Stock,
    string BatchNumber,
    string? ImagePath,
    string HasAnalogue,
    string SupplierName,
    string ReleaseType,
    bool RequiresPrescription)
{
    public bool LowStock => Stock < 10;

    public decimal PriceWithDiscount => Math.Round(Price * (1 - Discount), 2);

    /// <summary>Строка для поиска по всем отображаемым полям.</summary>
    public string SearchText =>
        $"{Name} {Price:0.00} {Stock} {BatchNumber} {SupplierName} {ReleaseType} " +
        $"{HasAnalogue} {Discount:P0} {Id}".ToLowerInvariant();
}

internal sealed record Supplier(int Id, string Name);

internal sealed record ReleaseType(int Id, string Name, bool RequiresPrescription);

/// <summary>Бонусная карта клиента.</summary>
internal sealed record BonusCard(int Id, string FullName, string Phone, string Email, decimal Discount)
{
    public override string ToString() => Discount > 0
        ? $"{FullName} (скидка {Discount:P0})"
        : FullName;
}

internal sealed record PurchaseSummary(
    int Id,
    DateTime Date,
    string EmployeeName,
    string ClientName,
    decimal ClientDiscount,
    int PositionCount,
    int ItemsCount,
    decimal GrossCost,
    decimal TotalCost,
    string? PrescriptionNumber,
    string? Comment);

internal sealed record PurchaseLine(string MedicineName, int Quantity, decimal UnitPrice, decimal LineCost)
{
    public decimal LineTotal => Quantity * UnitPrice;
}
