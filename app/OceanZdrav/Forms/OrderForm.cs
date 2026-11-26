using OceanZdrav.Data;
using OceanZdrav.Models;
using OceanZdrav.Services;
using OceanZdrav.UI;

namespace OceanZdrav.Forms;

/// <summary>Оформление заказа по выбранным в витрине препаратам.</summary>
internal sealed class OrderForm : Form
{
    private static OrderForm? _opened;

    private readonly List<(Medicine Medicine, NumericUpDown Quantity, Label LineTotal)> _rows = new();
    private readonly ComboBox _client = new();
    private readonly TextBox _prescription = Theme.Input(240);
    private readonly Panel _prescriptionPanel = new();
    private readonly TextBox _comment = new();
    private readonly Label _positionsValue = new();
    private readonly Label _itemsValue = new();
    private readonly Label _grossValue = new();
    private readonly Label _discountValue = new();
    private readonly Label _totalValue = new();

    private List<BonusCard> _cards = new();

    private OrderForm(IReadOnlyList<Medicine> medicines)
    {
        Theme.ApplyChrome(this, "ОкеанЗдрав — оформление заказа");
        ClientSize = new Size(980, 860);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(Theme.Header("Оформление заказа"), 0, 0);
        root.Controls.Add(BuildInfo(), 0, 1);
        root.Controls.Add(BuildBody(medicines), 0, 2);
        Controls.Add(root);

        LoadCards();
        Recalculate();
    }

    /// <summary>Создание окна для служебных иллюстраций (без модального показа).</summary>
    internal static OrderForm CreateForDemo(IReadOnlyList<Medicine> medicines) => new(medicines);

    /// <summary>Открывает окно заказа; второе окно одновременно открыть нельзя.</summary>
    public static bool Open(IReadOnlyList<Medicine> medicines, IWin32Window owner)
    {
        if (_opened is { IsDisposed: false })
        {
            _opened.Activate();
            MessageBox.Show(owner, "Окно оформления заказа уже открыто.",
                "Заказ уже оформляется", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        using var form = new OrderForm(medicines);
        _opened = form;
        try
        {
            return form.ShowDialog(owner) == DialogResult.OK;
        }
        finally
        {
            _opened = null;
        }
    }

    private Control BuildInfo()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        var employee = Session.Current;

        panel.Controls.Add(new Label
        {
            Text = $"Оформляет заказ: {employee?.FullName} ({employee?.RoleName})",
            Font = Theme.BodyBold,
            ForeColor = Theme.Ink,
            AutoSize = true,
            Location = new Point(26, 12)
        });

        panel.Controls.Add(new Label
        {
            Text = $"Дата и время оформления: {DateTime.Now:dd.MM.yyyy HH:mm}",
            Font = Theme.Body,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(26, 38)
        });

        var clientCaption = Theme.Caption("Клиент (бонусная карта):");
        clientCaption.Location = new Point(26, 66);
        panel.Controls.Add(clientCaption);

        _client.DropDownStyle = ComboBoxStyle.DropDownList;
        _client.Font = Theme.Body;
        _client.Size = new Size(420, 28);
        _client.Location = new Point(220, 62);
        _client.SelectedIndexChanged += (_, _) => Recalculate();
        panel.Controls.Add(_client);

        panel.Controls.Add(new Label
        {
            Text = "Номер заказа присваивается автоматически.",
            Font = Theme.Small,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(660, 68)
        });

        return panel;
    }

    private Control BuildBody(IReadOnlyList<Medicine> medicines)
    {
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Background
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        body.RowStyles.Add(new RowStyle(SizeType.Absolute, 268F));

        var items = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Theme.ListBack,
            Padding = new Padding(12, 8, 12, 8)
        };

        var top = 8;
        foreach (var medicine in medicines)
        {
            items.Controls.Add(BuildRow(medicine, top));
            top += 92;
        }

        body.Controls.Add(items, 0, 0);
        body.Controls.Add(BuildFooter(), 0, 1);
        return body;
    }

    private Panel BuildRow(Medicine medicine, int top)
    {
        var row = new Panel
        {
            Left = 8,
            Top = top,
            Width = 910,
            Height = 82,
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var photo = new PictureBox
        {
            Left = 8,
            Top = 8,
            Size = new Size(64, 64),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.White
        };
        var image = Theme.LoadMedicineImage(medicine.ImagePath);
        if (image is not null)
        {
            photo.Image = image;
        }

        row.Controls.Add(photo);
        row.Controls.Add(new Label
        {
            Text = medicine.Name,
            Font = Theme.BodyBold,
            ForeColor = Theme.Ink,
            AutoSize = false,
            Size = new Size(420, 24),
            Left = 84,
            Top = 10,
            AutoEllipsis = true
        });

        row.Controls.Add(new Label
        {
            Text = $"Цена: {medicine.Price:N2} ₽ · {medicine.ReleaseType} · на складе {medicine.Stock}",
            Font = Theme.Body,
            ForeColor = Theme.Muted,
            AutoSize = false,
            Size = new Size(470, 22),
            Left = 84,
            Top = 40,
            AutoEllipsis = true
        });

        row.Controls.Add(new Label
        {
            Text = "Кол-во:",
            Font = Theme.Body,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Left = 560,
            Top = 28
        });

        var quantity = new NumericUpDown
        {
            Font = Theme.Body,
            Location = new Point(628, 24),
            Size = new Size(70, 28),
            Minimum = 0,
            Maximum = 999,
            Value = 1
        };
        row.Controls.Add(quantity);

        var lineTotal = new Label
        {
            Text = $"{medicine.Price:N2} ₽",
            Font = Theme.BodyBold,
            ForeColor = Color.FromArgb(26, 128, 12),
            AutoSize = false,
            Size = new Size(170, 26),
            Left = 716,
            Top = 26,
            TextAlign = ContentAlignment.MiddleRight
        };
        row.Controls.Add(lineTotal);

        quantity.ValueChanged += (_, _) =>
        {
            lineTotal.Text = $"{medicine.Price * quantity.Value:N2} ₽";
            Recalculate();
        };

        _rows.Add((medicine, quantity, lineTotal));
        return row;
    }

    private Control BuildFooter()
    {
        var footer = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        footer.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Line });

        footer.Controls.Add(new Label
        {
            Text = "Дополнительная информация к заказу",
            Font = Theme.Body,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(26, 12)
        });

        _comment.Font = Theme.Body;
        _comment.Multiline = true;
        _comment.BorderStyle = BorderStyle.FixedSingle;
        _comment.ScrollBars = ScrollBars.Vertical;
        _comment.Location = new Point(26, 38);
        _comment.Size = new Size(420, 84);
        footer.Controls.Add(_comment);

        // блок номера рецепта
        _prescriptionPanel.Location = new Point(26, 132);
        _prescriptionPanel.Size = new Size(470, 66);
        _prescriptionPanel.BackColor = Theme.Secondary;
        _prescriptionPanel.Visible = _rows.Any(r => r.Medicine.RequiresPrescription);

        _prescriptionPanel.Controls.Add(new Label
        {
            Text = "В заказе есть препараты по рецепту. Укажите номер рецепта:",
            Font = Theme.Body,
            ForeColor = Theme.Ink,
            AutoSize = true,
            Location = new Point(10, 6)
        });

        _prescription.Location = new Point(10, 30);
        _prescription.Size = new Size(240, 28);
        _prescriptionPanel.Controls.Add(_prescription);

        var check = Theme.HeaderButton("Проверить рецепт");
        check.Location = new Point(264, 26);
        check.Size = new Size(190, 32);
        check.Click += (_, _) => CheckPrescription();
        _prescriptionPanel.Controls.Add(check);

        footer.Controls.Add(_prescriptionPanel);

        AddSummary(footer, "Позиций в заказе:", _positionsValue, 20);
        AddSummary(footer, "Количество элементов:", _itemsValue, 46);
        AddSummary(footer, "Стоимость без скидки:", _grossValue, 72);
        AddSummary(footer, "Скидка клиента:", _discountValue, 98);

        footer.Controls.Add(new Label
        {
            Text = "Итого к оплате:",
            Font = Theme.BodyBold,
            ForeColor = Theme.Ink,
            AutoSize = true,
            Location = new Point(520, 132)
        });

        _totalValue.Font = new Font(Theme.BodyBold.FontFamily, 17F, FontStyle.Bold);
        _totalValue.ForeColor = Color.FromArgb(26, 128, 12);
        _totalValue.AutoSize = true;
        _totalValue.Location = new Point(700, 124);
        footer.Controls.Add(_totalValue);

        var cancel = Theme.SecondaryButton("Отмена");
        cancel.Location = new Point(590, 178);
        cancel.Size = new Size(150, 46);
        cancel.DialogResult = DialogResult.Cancel;

        var save = Theme.PrimaryButton("Оформить заказ");
        save.Location = new Point(760, 178);
        save.Size = new Size(210, 46);
        save.Click += (_, _) => Save();

        AcceptButton = save;
        CancelButton = cancel;

        footer.Controls.Add(cancel);
        footer.Controls.Add(save);
        return footer;
    }

    private static void AddSummary(Control parent, string caption, Label value, int top)
    {
        parent.Controls.Add(new Label
        {
            Text = caption,
            Font = Theme.Body,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Location = new Point(520, top)
        });

        value.Font = Theme.BodyBold;
        value.ForeColor = Theme.Ink;
        value.AutoSize = true;
        value.Location = new Point(760, top);
        parent.Controls.Add(value);
    }

    private void LoadCards()
    {
        try
        {
            _cards = BonusCardService.GetAll();
            _client.Items.Add("Без бонусной карты");
            foreach (var card in _cards)
            {
                _client.Items.Add(card);
            }

            _client.SelectedIndex = 0;
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось загрузить бонусные карты.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private BonusCard? SelectedCard => _client.SelectedItem as BonusCard;

    private void CheckPrescription()
    {
        var number = _prescription.Text.Trim();
        if (number.Length == 0)
        {
            MessageBox.Show(this, "Введите номер рецепта.", "Проверка рецепта",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var (found, validUntil, clientName) = PurchaseService.FindPrescription(number);
            if (!found)
            {
                MessageBox.Show(this,
                    $"Рецепт № {number} не найден в базе данных.",
                    "Проверка рецепта", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var expired = validUntil.HasValue && validUntil.Value.Date < DateTime.Today;
            MessageBox.Show(this,
                $"Рецепт № {number}\nКлиент: {clientName}\nДействителен до: {validUntil:dd.MM.yyyy}" +
                (expired ? "\n\nВнимание: срок действия рецепта истёк." : string.Empty),
                "Проверка рецепта", MessageBoxButtons.OK,
                expired ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось проверить рецепт.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Recalculate()
    {
        var positions = _rows.Count(r => r.Quantity.Value > 0);
        var items = _rows.Sum(r => (int)r.Quantity.Value);
        var gross = _rows.Sum(r => r.Medicine.Price * r.Quantity.Value);
        var discount = SelectedCard?.Discount ?? 0m;
        var total = Math.Round(gross * (1 - discount), 2);

        _positionsValue.Text = positions.ToString();
        _itemsValue.Text = items.ToString();
        _grossValue.Text = $"{gross:N2} ₽";
        _discountValue.Text = $"{discount:P0} (−{gross - total:N2} ₽)";
        _totalValue.Text = $"{total:N2} ₽";
    }

    /// <summary>Служебный метод: заполнение формы для иллюстраций руководства.</summary>
    internal void DemoFill(int quantity, int cardIndex, string comment, string prescription)
    {
        foreach (var row in _rows)
        {
            row.Quantity.Value = Math.Clamp(quantity, 0, 999);
        }

        if (cardIndex >= 0 && cardIndex < _client.Items.Count)
        {
            _client.SelectedIndex = cardIndex;
        }

        _comment.Text = comment;
        if (_rows.Any(r => r.Medicine.RequiresPrescription))
        {
            _prescription.Text = prescription;
        }

        Recalculate();
    }

    private void Save()
    {
        var employee = Session.Current;
        if (employee is null)
        {
            MessageBox.Show(this, "Сессия не найдена, войдите в систему заново.",
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var positions = _rows.Where(r => r.Quantity.Value > 0).ToList();
        if (positions.Count == 0)
        {
            MessageBox.Show(this,
                "Укажите количество хотя бы для одного препарата — заказ не может быть пустым.",
                "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var requiresPrescription = positions.Any(r => r.Medicine.RequiresPrescription);
        var prescriptionNumber = _prescription.Text.Trim();
        if (requiresPrescription && prescriptionNumber.Length == 0)
        {
            MessageBox.Show(this,
                "В заказе есть препараты, отпускаемые по рецепту. Укажите номер рецепта.",
                "Проверка данных", MessageBoxButtons.OK, MessageBoxIcon.Information);
            _prescription.Focus();
            return;
        }

        var card = SelectedCard;
        try
        {
            PurchaseService.Create(
                employee.Id,
                card?.Id,
                prescriptionNumber.Length > 0 ? prescriptionNumber : null,
                _comment.Text.Trim(),
                positions.Select(r => (r.Medicine.Id, (int)r.Quantity.Value, r.Medicine.Price)));

            MessageBox.Show(this, "Заказ успешно оформлен и сохранён в базе данных.",
                "Готово", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось сохранить заказ.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
