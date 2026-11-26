using OceanZdrav.Models;

namespace OceanZdrav.UI;

/// <summary>Карточка препарата в витрине (по макету задания).</summary>
internal sealed class MedicineCard : Panel
{
    private readonly PictureBox _photo;
    private readonly Label _name;
    private readonly Label _price;
    private readonly Label _stock;
    private readonly Label _release;
    private readonly Label _batch;
    private readonly Label _supplier;
    private readonly Label _analogue;

    public Medicine Medicine { get; }

    public CheckBox OrderCheck { get; }

    public MedicineCard(Medicine medicine)
    {
        Medicine = medicine;
        Height = 148;
        Width = 1000;
        BackColor = medicine.LowStock ? Theme.LowStock : Color.White;
        BorderStyle = BorderStyle.FixedSingle;
        Margin = new Padding(4);
        Cursor = Cursors.Hand;

        _photo = new PictureBox
        {
            Left = 10,
            Top = 12,
            Size = new Size(120, 120),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = medicine.LowStock ? Theme.LowStock : Color.White
        };
        var image = Theme.LoadMedicineImage(medicine.ImagePath);
        if (image is not null)
        {
            _photo.Image = image;
        }

        _name = Label(medicine.Name, Theme.Subtitle, Theme.Ink, 142, 10, 430);

        var discountText = medicine.Discount > 0
            ? $"Цена: {medicine.Price:N0} ₽ (скидка {medicine.Discount:P0})"
            : $"Цена: {medicine.Price:N0} ₽";
        _price = Label(discountText, Theme.BodyBold, Color.FromArgb(26, 128, 12), 142, 38, 430);

        _stock = Label($"Количество: {medicine.Stock}", Theme.Body, Theme.Ink, 142, 64, 430);
        _release = Label($"Отпуск: {medicine.ReleaseType}", Theme.Body, Theme.Ink, 142, 88, 430);
        _batch = Label($"Номер партии: {medicine.BatchNumber}", Theme.Body, Theme.Ink, 142, 112, 430);

        _supplier = Label($"Поставщик: {medicine.SupplierName}", Theme.Body, Theme.Ink, 560, 64, 330);
        _analogue = Label($"Наличие аналога: {medicine.HasAnalogue}", Theme.Body, Theme.Ink, 560, 88, 330);

        OrderCheck = new CheckBox
        {
            Text = "В заказ",
            Font = Theme.Body,
            AutoSize = false,
            Size = new Size(104, 26),
            Top = 10,
            Left = Width - 122,
            Cursor = Cursors.Hand,
            BackColor = Color.Transparent
        };

        Controls.Add(_photo);
        Controls.Add(_name);
        Controls.Add(_price);
        Controls.Add(_stock);
        Controls.Add(_release);
        Controls.Add(_batch);
        Controls.Add(_supplier);
        Controls.Add(_analogue);
        Controls.Add(OrderCheck);

        SetCardWidth(Width);
    }

    private static Label Label(string text, Font font, Color color, int left, int top, int width) => new()
    {
        Text = text,
        Font = font,
        ForeColor = color,
        AutoSize = false,
        Size = new Size(width, 22),
        Left = left,
        Top = top,
        AutoEllipsis = true,
        BackColor = Color.Transparent
    };

    public void SetSelected(bool selected)
    {
        var back = selected ? Theme.Secondary : (Medicine.LowStock ? Theme.LowStock : Color.White);
        BackColor = back;
        _photo.BackColor = back;
    }

    public void SetCardWidth(int width)
    {
        Width = Math.Max(700, width);
        var rightColumn = Math.Max(560, Width - 420);
        _supplier.Left = rightColumn;
        _analogue.Left = rightColumn;
        _supplier.Width = Width - rightColumn - 140;
        _analogue.Width = Width - rightColumn - 140;
        OrderCheck.Left = Width - 122;
    }
}
