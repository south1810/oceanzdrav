using OceanZdrav.Data;
using OceanZdrav.Models;
using OceanZdrav.Services;
using OceanZdrav.UI;

namespace OceanZdrav.Forms;

/// <summary>Главный экран: витрина препаратов с поиском, сортировкой и фильтрацией.</summary>
internal sealed class MainForm : Form
{
    private const string ResetFilter = "Сбросить фильтрацию";

    private readonly Employee? _employee;
    private readonly bool _guest;

    private readonly TextBox _search = Theme.Input(300);
    private readonly ComboBox _releaseFilter = new();
    private readonly ComboBox _supplierFilter = new();
    private readonly ComboBox _analogueFilter = new();
    private readonly ComboBox _sortBox = new();
    private readonly Label _counter = new();
    private readonly FlowLayoutPanel _list = new();

    private readonly List<Medicine> _medicines = new();
    private readonly HashSet<int> _checked = new();
    private List<Medicine> _filtered = new();
    private MedicineCard? _selected;

    private bool _suspended;

    public bool LogoutRequested { get; private set; }

    public MainForm()
    {
        _employee = Session.Current;
        _guest = Session.IsGuest;

        Theme.ApplyChrome(this, "ОкеанЗдрав — препараты");
        ClientSize = new Size(1320, 860);
        MinimumSize = new Size(1150, 760);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Theme.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildFilters(), 0, 1);
        root.Controls.Add(BuildActions(), 0, 2);
        root.Controls.Add(BuildList(), 0, 3);
        root.Controls.Add(BuildCounter(), 0, 4);
        Controls.Add(root);

        LoadFilters();
        Reload();

        Shown += (_, _) => _search.Focus();
    }

    // ------------------------------------------------------------------ шапка
    private Control BuildHeader()
    {
        var right = new Panel { Dock = DockStyle.Right, Width = 520, BackColor = Color.Transparent };

        var who = new Label
        {
            Text = _guest
                ? "Гость\nпросмотр витрины"
                : $"{_employee!.FullName}\n{_employee.RoleName}",
            Font = Theme.BodyBold,
            ForeColor = Theme.Ink,
            TextAlign = ContentAlignment.MiddleRight,
            AutoSize = false,
            Size = new Size(360, 46),
            Location = new Point(0, 16)
        };

        var logout = Theme.HeaderButton(_guest ? "На экран входа" : "Выйти");
        logout.Size = new Size(140, 40);
        logout.Location = new Point(372, 19);
        logout.Click += (_, _) =>
        {
            LogoutRequested = true;
            Close();
        };

        right.Controls.Add(who);
        right.Controls.Add(logout);

        return Theme.Header(_guest ? "ОкеанЗдрав — витрина" : "ОкеанЗдрав — препараты", right);
    }

    // ------------------------------------------------------------------ фильтры
    private Control BuildFilters()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };

        var searchCaption = Theme.Caption("Поиск:");
        _search.Location = new Point(0, 0);
        _search.PlaceholderText = "поиск по всем полям";
        _search.TextChanged += (_, _) => ApplyFilter();

        var sortCaption = Theme.Caption("Сортировка:");
        _sortBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _sortBox.Font = Theme.Body;
        _sortBox.Items.AddRange(new object[]
        {
            "Без сортировки",
            "По названию (А–Я)",
            "По названию (Я–А)",
            "По цене (по возрастанию)",
            "По цене (по убыванию)"
        });
        _sortBox.SelectedIndex = 0;
        _sortBox.SelectedIndexChanged += (_, _) => ApplyFilter();

        var releaseCaption = Theme.Caption("Отпуск:");
        var supplierCaption = Theme.Caption("Поставщик:");
        var analogueCaption = Theme.Caption("Наличие аналога:");

        PrepareFilterCombo(_releaseFilter, 210);
        PrepareFilterCombo(_supplierFilter, 300);
        PrepareFilterCombo(_analogueFilter, 240);

        _releaseFilter.SelectedIndexChanged += (_, _) => OnFilterChanged(_releaseFilter);
        _supplierFilter.SelectedIndexChanged += (_, _) => OnFilterChanged(_supplierFilter);
        _analogueFilter.SelectedIndexChanged += (_, _) => OnFilterChanged(_analogueFilter);

        panel.Controls.Add(searchCaption);
        panel.Controls.Add(_search);
        panel.Controls.Add(sortCaption);
        panel.Controls.Add(_sortBox);
        panel.Controls.Add(releaseCaption);
        panel.Controls.Add(_releaseFilter);
        panel.Controls.Add(supplierCaption);
        panel.Controls.Add(_supplierFilter);
        panel.Controls.Add(analogueCaption);
        panel.Controls.Add(_analogueFilter);

        // последовательная раскладка по фактической ширине подписей
        const int row1 = 12;
        const int row2 = 54;
        var x = 18;

        searchCaption.Location = new Point(x, row1 + 2);
        x = searchCaption.Right + 8;
        _search.Location = new Point(x, row1);
        _search.Size = new Size(300, 28);
        x = _search.Right + 34;

        sortCaption.Location = new Point(x, row1 + 2);
        x = sortCaption.Right + 8;
        _sortBox.Location = new Point(x, row1 - 1);
        _sortBox.Size = new Size(270, 28);

        x = 18;
        releaseCaption.Location = new Point(x, row2 + 2);
        x = releaseCaption.Right + 8;
        _releaseFilter.Location = new Point(x, row2 - 1);
        x = _releaseFilter.Right + 30;

        supplierCaption.Location = new Point(x, row2 + 2);
        x = supplierCaption.Right + 8;
        _supplierFilter.Location = new Point(x, row2 - 1);
        x = _supplierFilter.Right + 30;

        analogueCaption.Location = new Point(x, row2 + 2);
        x = analogueCaption.Right + 8;
        _analogueFilter.Location = new Point(x, row2 - 1);

        return panel;
    }

    private static void PrepareFilterCombo(ComboBox combo, int width)
    {
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
        combo.Font = Theme.Body;
        combo.Size = new Size(width, 28);
        combo.Items.Add(ResetFilter);
        combo.SelectedIndex = 0;
    }

    // ------------------------------------------------------------------ кнопки
    private Control BuildActions()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        panel.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Theme.Line });

        if (_guest)
        {
            panel.Controls.Add(new Label
            {
                Text = "Режим гостя: доступен только просмотр витрины. " +
                       "Для оформления заказа войдите в систему.",
                Font = Theme.Body,
                ForeColor = Theme.Muted,
                AutoSize = true,
                Location = new Point(18, 18)
            });
            return panel;
        }

        var order = Theme.PrimaryButton("Оформить заказ");
        order.Size = new Size(180, 40);
        order.Location = new Point(18, 9);
        order.Click += (_, _) => CreateOrder();
        panel.Controls.Add(order);

        var bonus = Theme.SecondaryButton("Бонусные карты");
        bonus.Size = new Size(170, 40);
        bonus.Location = new Point(212, 9);
        bonus.Click += (_, _) => OpenBonusCards();
        panel.Controls.Add(bonus);

        if (_employee is { IsAdministrator: true })
        {
            var add = Theme.SecondaryButton("Добавить препарат");
            add.Size = new Size(180, 40);
            add.Location = new Point(396, 9);
            add.Click += (_, _) => AddMedicine();
            panel.Controls.Add(add);

            var edit = Theme.SecondaryButton("Редактировать");
            edit.Size = new Size(160, 40);
            edit.Location = new Point(588, 9);
            edit.Click += (_, _) => EditMedicine();
            panel.Controls.Add(edit);

            var delete = Theme.SecondaryButton("Удалить");
            delete.Size = new Size(120, 40);
            delete.Location = new Point(760, 9);
            delete.Click += (_, _) => DeleteMedicine();
            panel.Controls.Add(delete);

            var orders = Theme.SecondaryButton("Заказы");
            orders.Size = new Size(120, 40);
            orders.Location = new Point(892, 9);
            orders.Click += (_, _) => OpenOrders();
            panel.Controls.Add(orders);
        }

        return panel;
    }

    // ------------------------------------------------------------------ список
    private Control BuildList()
    {
        _list.Dock = DockStyle.Fill;
        _list.FlowDirection = FlowDirection.TopDown;
        _list.WrapContents = false;
        _list.AutoScroll = true;
        _list.BackColor = Theme.ListBack;
        _list.Padding = new Padding(8);
        _list.ClientSizeChanged += (_, _) => ResizeCards();
        return _list;
    }

    private Control BuildCounter()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };
        panel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Theme.Line });

        _counter.AutoSize = false;
        _counter.Dock = DockStyle.Fill;
        _counter.Font = Theme.BodyBold;
        _counter.ForeColor = Theme.Ink;
        _counter.TextAlign = ContentAlignment.MiddleRight;
        _counter.Padding = new Padding(0, 0, 22, 0);
        panel.Controls.Add(_counter);
        return panel;
    }

    // ------------------------------------------------------------------ данные
    private void LoadFilters()
    {
        try
        {
            _suspended = true;
            foreach (var release in MedicineService.GetReleaseTypes())
            {
                _releaseFilter.Items.Add(release.Name);
            }

            foreach (var supplier in MedicineService.GetSuppliers())
            {
                _supplierFilter.Items.Add(supplier.Name);
            }

            _analogueFilter.Items.Add("Да");
            _analogueFilter.Items.Add("Нет");
            _releaseFilter.SelectedIndex = 0;
            _supplierFilter.SelectedIndex = 0;
            _analogueFilter.SelectedIndex = 0;
        }
        catch (Exception exception)
        {
            ShowDatabaseError(exception);
        }
        finally
        {
            _suspended = false;
        }
    }

    private void Reload()
    {
        try
        {
            _medicines.Clear();
            _medicines.AddRange(MedicineService.GetAll());
            _checked.RemoveWhere(id => _medicines.All(m => m.Id != id));
            ApplyFilter();
        }
        catch (Exception exception)
        {
            ShowDatabaseError(exception);
        }
    }

    private void OnFilterChanged(ComboBox source)
    {
        if (_suspended)
        {
            return;
        }

        // выбор «Сбросить фильтрацию» в любом списке очищает все фильтры
        if (source.SelectedIndex == 0)
        {
            _suspended = true;
            _releaseFilter.SelectedIndex = 0;
            _supplierFilter.SelectedIndex = 0;
            _analogueFilter.SelectedIndex = 0;
            _suspended = false;
        }

        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var query = _search.Text.Trim().ToLowerInvariant();
        IEnumerable<Medicine> items = _medicines;

        var release = _releaseFilter.SelectedIndex > 0 ? _releaseFilter.SelectedItem as string : null;
        if (!string.IsNullOrEmpty(release))
        {
            items = items.Where(m => m.ReleaseType == release);
        }

        var supplier = _supplierFilter.SelectedIndex > 0 ? _supplierFilter.SelectedItem as string : null;
        if (!string.IsNullOrEmpty(supplier))
        {
            items = items.Where(m => m.SupplierName == supplier);
        }

        var analogue = _analogueFilter.SelectedIndex > 0 ? _analogueFilter.SelectedItem as string : null;
        if (!string.IsNullOrEmpty(analogue))
        {
            items = items.Where(m => m.HasAnalogue == analogue);
        }

        if (query.Length > 0)
        {
            items = items.Where(m => m.SearchText.Contains(query, StringComparison.Ordinal));
        }

        var result = items.ToList();
        result = _sortBox.SelectedIndex switch
        {
            1 => result.OrderBy(m => m.Name, StringComparer.CurrentCulture).ToList(),
            2 => result.OrderByDescending(m => m.Name, StringComparer.CurrentCulture).ToList(),
            3 => result.OrderBy(m => m.Price).ThenBy(m => m.Id).ToList(),
            4 => result.OrderByDescending(m => m.Price).ThenBy(m => m.Id).ToList(),
            _ => result.OrderBy(m => m.Id).ToList()
        };

        _filtered = result;
        RenderCards();
        UpdateCounter();
    }

    private void RenderCards()
    {
        _list.SuspendLayout();
        foreach (Control control in _list.Controls.Cast<Control>().ToList())
        {
            control.Dispose();
        }

        _list.Controls.Clear();
        _selected = null;

        foreach (var medicine in _filtered)
        {
            var card = new MedicineCard(medicine);
            card.OrderCheck.Visible = !_guest;
            card.OrderCheck.Checked = _checked.Contains(medicine.Id);
            card.OrderCheck.CheckedChanged += (sender, _) =>
            {
                if (sender is CheckBox box && box.Parent is MedicineCard owner)
                {
                    if (box.Checked)
                    {
                        _checked.Add(owner.Medicine.Id);
                    }
                    else
                    {
                        _checked.Remove(owner.Medicine.Id);
                    }
                }
            };

            card.Click += (_, _) => Select(card);
            foreach (var child in card.Controls.Cast<Control>())
            {
                if (child is not CheckBox)
                {
                    child.Click += (_, _) => Select(card);
                    child.DoubleClick += (_, _) => EditMedicine(card.Medicine);
                }
            }

            card.DoubleClick += (_, _) => EditMedicine(card.Medicine);
            _list.Controls.Add(card);
        }

        ResizeCards();
        _list.ResumeLayout();
    }

    private void ResizeCards()
    {
        var cards = _list.Controls.OfType<MedicineCard>().ToList();
        var needed = cards.Sum(c => c.Height + c.Margin.Vertical) + _list.Padding.Vertical;
        var hasScroll = needed > _list.ClientSize.Height;

        var width = _list.ClientSize.Width - 30;
        if (hasScroll)
        {
            width -= SystemInformation.VerticalScrollBarWidth;
        }

        foreach (var card in cards)
        {
            card.SetCardWidth(width);
        }
    }

    private void UpdateCounter()
    {
        _counter.Text = $"Показано {_filtered.Count} из {_medicines.Count}";
    }

    private void Select(MedicineCard card)
    {
        if (_selected is not null && !ReferenceEquals(_selected, card))
        {
            _selected.SetSelected(false);
        }

        _selected = card;
        card.SetSelected(true);
    }

    // ------------------------------------------------------------------ действия
    private void CreateOrder()
    {
        var selected = _medicines.Where(m => _checked.Contains(m.Id)).ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show(this,
                "Отметьте флажком «В заказ» хотя бы один препарат, затем нажмите «Оформить заказ».",
                "Заказ не выбран", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (OrderForm.Open(selected, this))
        {
            _checked.Clear();
            Reload();
        }
    }

    private void OpenBonusCards()
    {
        using var form = new BonusCardForm();
        form.ShowDialog(this);
    }

    private void AddMedicine()
    {
        if (_employee is not { IsAdministrator: true })
        {
            return;
        }

        using var form = new MedicineEditForm(null);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void EditMedicine()
    {
        if (_employee is not { IsAdministrator: true })
        {
            return;
        }

        if (_selected is null)
        {
            MessageBox.Show(this, "Выберите препарат в списке.", "Препарат не выбран",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        EditMedicine(_selected.Medicine);
    }

    private void EditMedicine(Medicine medicine)
    {
        if (_employee is not { IsAdministrator: true })
        {
            return;
        }

        using var form = new MedicineEditForm(medicine);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            Reload();
        }
    }

    private void DeleteMedicine()
    {
        if (_employee is not { IsAdministrator: true })
        {
            return;
        }

        if (_selected is null)
        {
            MessageBox.Show(this, "Выберите препарат в списке.", "Препарат не выбран",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var medicine = _selected.Medicine;
        try
        {
            if (MedicineService.IsUsedInPurchases(medicine.Id))
            {
                MessageBox.Show(this,
                    $"Препарат «{medicine.Name}» присутствует в заказе, поэтому удалить его нельзя.",
                    "Удаление запрещено", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MedicineService.IsPrescriptionOnly(medicine.Id))
            {
                MessageBox.Show(this,
                    $"Препарат «{medicine.Name}» отпускается только по рецепту, поэтому удалить его нельзя.",
                    "Удаление запрещено", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = MessageBox.Show(this,
                $"Удалить препарат «{medicine.Name}»?", "Подтверждение удаления",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes)
            {
                return;
            }

            MedicineService.Delete(medicine.Id);
            Reload();
        }
        catch (Exception exception)
        {
            ShowDatabaseError(exception);
        }
    }

    private void OpenOrders()
    {
        using var form = new OrdersForm();
        form.ShowDialog(this);
    }

    /// <summary>Служебный метод: подготовка состояния фильтров для иллюстраций.</summary>
    internal void DemoApply(string search, string? release, string? supplier, string? analogue, int sort)
    {
        _suspended = true;
        SelectFilterItem(_releaseFilter, release);
        SelectFilterItem(_supplierFilter, supplier);
        SelectFilterItem(_analogueFilter, analogue);
        if (sort >= 0 && sort < _sortBox.Items.Count)
        {
            _sortBox.SelectedIndex = sort;
        }

        _suspended = false;
        _search.Text = search;
        ApplyFilter();
    }

    private static void SelectFilterItem(ComboBox combo, string? value)
    {
        combo.SelectedIndex = string.IsNullOrEmpty(value) ? 0 : combo.Items.IndexOf(value);
        if (combo.SelectedIndex < 0)
        {
            combo.SelectedIndex = 0;
        }
    }

    private void ShowDatabaseError(Exception exception)
    {
        MessageBox.Show(this, "Ошибка работы с базой данных.\n\n" + exception.Message,
            "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
