using OceanZdrav.Models;
using OceanZdrav.Services;
using OceanZdrav.UI;
using MySqlConnector;

namespace OceanZdrav.Forms;

/// <summary>Добавление и редактирование препарата (роль «Администратор»).</summary>
internal sealed class MedicineEditForm : Form
{
    private readonly Medicine? _medicine;

    private readonly TextBox _name = Theme.Input(360);
    private readonly NumericUpDown _price = new();
    private readonly NumericUpDown _discount = new();
    private readonly NumericUpDown _stock = new();
    private readonly TextBox _batch = Theme.Input(180);
    private readonly ComboBox _supplier = new();
    private readonly ComboBox _release = new();
    private readonly ComboBox _analogue = new();
    private readonly PictureBox _preview = new();
    private readonly Button _save = Theme.PrimaryButton("Сохранить");

    private string? _imagePath;

    public MedicineEditForm(Medicine? medicine)
    {
        _medicine = medicine;
        var title = medicine is null ? "Добавление препарата" : "Редактирование препарата";

        Theme.ApplyChrome(this, "ОкеанЗдрав — " + title);
        ClientSize = new Size(760, 700);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        Controls.Add(Theme.Header(title));
        BuildFields(title);
        LoadDictionaries();

        if (medicine is not null)
        {
            _name.Text = medicine.Name;
            _price.Value = Math.Clamp(medicine.Price, 0, 1_000_000);
            _discount.Value = Math.Clamp(medicine.Discount * 100m, 0, 100);
            _stock.Value = Math.Clamp(medicine.Stock, 0, 100_000);
            _batch.Text = medicine.BatchNumber;
            _supplier.SelectedItem = medicine.SupplierName;
            _release.SelectedItem = medicine.ReleaseType;
            _analogue.SelectedItem = medicine.HasAnalogue == "—" ? "Не указано" : medicine.HasAnalogue;
            _imagePath = medicine.ImagePath;
        }
        else
        {
            _analogue.SelectedItem = "Не указано";
        }

        UpdatePreview();
        AcceptButton = _save;
    }

    private void BuildFields(string title)
    {
        var nameCaption = Theme.Caption("Наименование препарата");
        nameCaption.Location = new Point(26, 94);
        _name.Location = new Point(26, 118);
        _name.TabIndex = 0;

        var priceCaption = Theme.Caption("Цена, ₽");
        priceCaption.Location = new Point(26, 168);
        ConfigureNumeric(_price, 26, 192, 140, 2, 0, 1_000_000, 10);
        _price.TabIndex = 1;

        var discountCaption = Theme.Caption("Скидка, %");
        discountCaption.Location = new Point(186, 168);
        ConfigureNumeric(_discount, 186, 192, 120, 2, 0, 100, 5);
        _discount.TabIndex = 2;

        var stockCaption = Theme.Caption("Количество на складе");
        stockCaption.Location = new Point(326, 168);
        ConfigureNumeric(_stock, 326, 192, 120, 0, 0, 100_000, 1);
        _stock.TabIndex = 3;

        var batchCaption = Theme.Caption("Номер партии");
        batchCaption.Location = new Point(26, 242);
        _batch.Location = new Point(26, 266);
        _batch.TabIndex = 4;

        var supplierCaption = Theme.Caption("Поставщик");
        supplierCaption.Location = new Point(226, 242);
        ConfigureCombo(_supplier, 226, 266, 230);
        _supplier.TabIndex = 5;

        var releaseCaption = Theme.Caption("Отпуск");
        releaseCaption.Location = new Point(476, 242);
        ConfigureCombo(_release, 476, 266, 200);
        _release.TabIndex = 6;

        var analogueCaption = Theme.Caption("Наличие аналога");
        analogueCaption.Location = new Point(26, 316);
        ConfigureCombo(_analogue, 26, 340, 200);
        _analogue.Items.AddRange(new object[] { "Не указано", "Да", "Нет" });
        _analogue.SelectedIndex = 0;
        _analogue.TabIndex = 7;

        var photoCaption = Theme.Caption("Изображение препарата");
        photoCaption.Location = new Point(476, 316);

        _preview.Location = new Point(476, 340);
        _preview.Size = new Size(200, 200);
        _preview.BorderStyle = BorderStyle.FixedSingle;
        _preview.SizeMode = PictureBoxSizeMode.Zoom;
        _preview.BackColor = Color.White;

        var choose = Theme.SecondaryButton("Выбрать файл…");
        choose.Location = new Point(26, 400);
        choose.Size = new Size(200, 38);
        choose.Click += (_, _) => ChooseImage();

        var clear = Theme.SecondaryButton("Убрать изображение");
        clear.Location = new Point(238, 400);
        clear.Size = new Size(210, 38);
        clear.Click += (_, _) =>
        {
            _imagePath = null;
            UpdatePreview();
        };

        var hint = new Label
        {
            Text = "Если изображение не выбрано, в витрине\nпоказывается картинка-заглушка picture.png.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = false,
            Size = new Size(430, 44),
            Location = new Point(26, 448)
        };

        var cancel = Theme.SecondaryButton("Отмена");
        cancel.Location = new Point(360, 600);
        cancel.Size = new Size(160, 44);
        cancel.DialogResult = DialogResult.Cancel;

        _save.Location = new Point(540, 600);
        _save.Size = new Size(190, 44);
        _save.Click += (_, _) => Save();

        CancelButton = cancel;

        Controls.Add(nameCaption);
        Controls.Add(_name);
        Controls.Add(priceCaption);
        Controls.Add(_price);
        Controls.Add(discountCaption);
        Controls.Add(_discount);
        Controls.Add(stockCaption);
        Controls.Add(_stock);
        Controls.Add(batchCaption);
        Controls.Add(_batch);
        Controls.Add(supplierCaption);
        Controls.Add(_supplier);
        Controls.Add(releaseCaption);
        Controls.Add(_release);
        Controls.Add(analogueCaption);
        Controls.Add(_analogue);
        Controls.Add(photoCaption);
        Controls.Add(_preview);
        Controls.Add(choose);
        Controls.Add(clear);
        Controls.Add(hint);
        Controls.Add(cancel);
        Controls.Add(_save);
    }

    private static void ConfigureNumeric(NumericUpDown control, int left, int top, int width,
        int decimals, decimal minimum, decimal maximum, decimal increment)
    {
        control.Font = Theme.Body;
        control.Location = new Point(left, top);
        control.Size = new Size(width, 28);
        control.DecimalPlaces = decimals;
        control.Minimum = minimum;
        control.Maximum = maximum;
        control.Increment = increment;
        control.ThousandsSeparator = true;
    }

    private static void ConfigureCombo(ComboBox combo, int left, int top, int width)
    {
        combo.Font = Theme.Body;
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
        combo.Location = new Point(left, top);
        combo.Size = new Size(width, 28);
    }

    private void LoadDictionaries()
    {
        try
        {
            foreach (var supplier in MedicineService.GetSuppliers())
            {
                _supplier.Items.Add(supplier.Name);
            }

            foreach (var release in MedicineService.GetReleaseTypes())
            {
                _release.Items.Add(release.Name);
            }

            if (_supplier.Items.Count > 0)
            {
                _supplier.SelectedIndex = 0;
            }

            if (_release.Items.Count > 0)
            {
                _release.SelectedIndex = 0;
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось загрузить справочники.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ChooseImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Выбор изображения препарата",
            Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Theme.ImagesFolder);
            var fileName = Path.GetFileName(dialog.FileName);
            var destination = Path.Combine(Theme.ImagesFolder, fileName);
            if (!string.Equals(Path.GetFullPath(dialog.FileName), Path.GetFullPath(destination),
                    StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(dialog.FileName, destination, true);
            }

            _imagePath = fileName;
            UpdatePreview();
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось скопировать изображение.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void UpdatePreview()
    {
        _preview.Image = Theme.LoadMedicineImage(_imagePath);
    }

    private void Save()
    {
        var name = _name.Text.Trim();
        if (name.Length == 0)
        {
            MessageBox.Show(this, "Укажите наименование препарата.", "Проверка данных",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            _name.Focus();
            return;
        }

        var batch = _batch.Text.Trim();
        if (batch.Length == 0)
        {
            MessageBox.Show(this, "Укажите номер партии.", "Проверка данных",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            _batch.Focus();
            return;
        }

        if (_supplier.SelectedItem is not string supplierName || _release.SelectedItem is not string releaseName)
        {
            MessageBox.Show(this, "Выберите поставщика и вид отпуска.", "Проверка данных",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var suppliers = MedicineService.GetSuppliers();
        var releases = MedicineService.GetReleaseTypes();
        var supplier = suppliers.FirstOrDefault(s => s.Name == supplierName);
        var release = releases.FirstOrDefault(r => r.Name == releaseName);
        if (supplier is null || release is null)
        {
            MessageBox.Show(this, "Не удалось определить поставщика или вид отпуска.",
                "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var analogue = _analogue.SelectedItem as string;
        if (analogue == "Не указано")
        {
            analogue = null;
        }

        var discount = Math.Round(_discount.Value / 100m, 4);

        try
        {
            if (_medicine is null)
            {
                MedicineService.Insert(name, _price.Value, discount, (int)_stock.Value, batch,
                    _imagePath, analogue, supplier.Id, release.Id);
            }
            else
            {
                MedicineService.Update(_medicine.Id, name, _price.Value, discount, (int)_stock.Value,
                    batch, _imagePath, analogue, supplier.Id, release.Id);
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            MessageBox.Show(this, "Препарат с таким наименованием или номером партии уже существует.",
                "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось сохранить препарат.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
