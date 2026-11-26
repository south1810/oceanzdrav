using OceanZdrav.Models;
using OceanZdrav.Services;
using OceanZdrav.UI;
using MySqlConnector;

namespace OceanZdrav.Forms;

/// <summary>Бонусные карты клиентов: просмотр и оформление новой карты.</summary>
internal sealed class BonusCardForm : Form
{
    private readonly DataGridView _grid = new();
    private readonly TextBox _name = Theme.Input(280);
    private readonly TextBox _phone = Theme.Input(280);
    private readonly TextBox _email = Theme.Input(280);
    private readonly NumericUpDown _discount = new();
    private readonly Label _hint = new();

    public BonusCardForm()
    {
        Theme.ApplyChrome(this, "ОкеанЗдрав — бонусные карты");
        ClientSize = new Size(1140, 720);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Theme.Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        root.Controls.Add(Theme.Header("Бонусные карты клиентов"), 0, 0);
        root.Controls.Add(BuildBody(), 0, 1);
        Controls.Add(root);

        LoadCards();
    }

    private Control BuildBody()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Theme.Background,
            Padding = new Padding(14, 8, 14, 10)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360F));

        layout.Controls.Add(BuildGrid(), 0, 0);
        layout.Controls.Add(BuildEditor(), 1, 0);
        return layout;
    }

    private Control BuildGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.FixedSingle;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.ReadOnly = true;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.RowHeadersVisible = false;
        _grid.Font = Theme.Body;
        _grid.ColumnHeadersDefaultCellStyle.Font = Theme.BodyBold;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Theme.Secondary;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Secondary;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersHeight = 40;

        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "№", FillWeight = 40 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ФИО клиента", FillWeight = 240 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Телефон", FillWeight = 110 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Почта", FillWeight = 170 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Скидка", FillWeight = 70 });
        return _grid;
    }

    private Control BuildEditor()
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Secondary, Margin = new Padding(12, 0, 0, 0) };

        panel.Controls.Add(new Label
        {
            Text = "Новая бонусная карта",
            Font = Theme.Subtitle,
            ForeColor = Theme.Ink,
            AutoSize = true,
            Location = new Point(16, 12)
        });

        var nameCaption = Theme.Caption("ФИО клиента");
        nameCaption.Location = new Point(16, 50);
        _name.Location = new Point(16, 72);
        _name.Width = 320;

        var phoneCaption = Theme.Caption("Телефон");
        phoneCaption.Location = new Point(16, 108);
        _phone.Location = new Point(16, 130);
        _phone.Width = 320;

        var emailCaption = Theme.Caption("Почта");
        emailCaption.Location = new Point(16, 166);
        _email.Location = new Point(16, 188);
        _email.Width = 320;

        var discountCaption = Theme.Caption("Скидка, %");
        discountCaption.Location = new Point(16, 224);

        _discount.Font = Theme.Body;
        _discount.Location = new Point(16, 246);
        _discount.Size = new Size(120, 28);
        _discount.Minimum = 0;
        _discount.Maximum = 100;
        _discount.DecimalPlaces = 0;
        _discount.Increment = 5;

        var add = Theme.PrimaryButton("Завести карту");
        add.Location = new Point(16, 292);
        add.Size = new Size(320, 44);
        add.Click += (_, _) => AddCard();

        var close = Theme.HeaderButton("Закрыть");
        close.Location = new Point(16, 346);
        close.Size = new Size(320, 40);
        close.Click += (_, _) => Close();

        _hint.AutoSize = false;
        _hint.Size = new Size(320, 60);
        _hint.Font = Theme.Small;
        _hint.ForeColor = Theme.Muted;
        _hint.Location = new Point(16, 396);

        panel.Controls.Add(nameCaption);
        panel.Controls.Add(_name);
        panel.Controls.Add(phoneCaption);
        panel.Controls.Add(_phone);
        panel.Controls.Add(emailCaption);
        panel.Controls.Add(_email);
        panel.Controls.Add(discountCaption);
        panel.Controls.Add(_discount);
        panel.Controls.Add(add);
        panel.Controls.Add(close);
        panel.Controls.Add(_hint);
        return panel;
    }

    private void LoadCards()
    {
        try
        {
            _grid.Rows.Clear();
            foreach (var card in BonusCardService.GetAll())
            {
                _grid.Rows.Add(card.Id, card.FullName, card.Phone, card.Email,
                    card.Discount > 0 ? card.Discount.ToString("P0") : "0%");
            }
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось загрузить карты.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AddCard()
    {
        var name = _name.Text.Trim();
        var phone = _phone.Text.Trim();
        var email = _email.Text.Trim();

        if (name.Length == 0 || phone.Length == 0 || email.Length == 0)
        {
            _hint.Text = "Заполните ФИО, телефон и почту клиента.";
            return;
        }

        if (!email.Contains('@'))
        {
            _hint.Text = "Адрес почты указан неверно.";
            return;
        }

        try
        {
            if (BonusCardService.Exists(phone))
            {
                _hint.Text = "Карта с таким телефоном уже существует.";
                return;
            }

            BonusCardService.Insert(name, phone, email, Math.Round(_discount.Value / 100m, 4));
            _name.Clear();
            _phone.Clear();
            _email.Clear();
            _discount.Value = 0;
            _hint.Text = "Карта оформлена.";
            LoadCards();
        }
        catch (MySqlException exception) when (exception.Number == 1062)
        {
            _hint.Text = "Карта с таким телефоном или почтой уже существует.";
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, "Не удалось сохранить карту.\n\n" + exception.Message,
                "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
