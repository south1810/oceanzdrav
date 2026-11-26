using OceanZdrav.Data;
using OceanZdrav.Services;
using OceanZdrav.UI;

namespace OceanZdrav.Forms;

/// <summary>Окно входа — первый экран приложения. Доступен режим гостя.</summary>
internal sealed class LoginForm : Form
{
    private readonly TextBox _email = Theme.Input(464);
    private readonly TextBox _password = Theme.Input(464);
    private readonly Label _error = new();
    private readonly Button _submit = Theme.PrimaryButton("Войти");

    public LoginForm()
    {
        Theme.ApplyChrome(this, "ОкеанЗдрав — вход в систему");
        ClientSize = new Size(880, 660);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6,
            BackColor = Theme.Background,
            Padding = new Padding(0, 16, 0, 10)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var i = 0; i < 6; i++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        var logo = new PictureBox
        {
            Size = new Size(300, 120),
            SizeMode = PictureBoxSizeMode.Zoom,
            Anchor = AnchorStyles.None,
            BackColor = Color.Transparent
        };
        var image = Theme.LoadLogo();
        if (image is not null)
        {
            logo.Image = image;
        }

        var title = new Label
        {
            Text = "ОкеанЗдрав",
            Font = Theme.Display,
            ForeColor = Color.FromArgb(38, 120, 24),
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 4, 0, 0)
        };

        var subtitle = new Label
        {
            Text = "Аптека · информационная система для сотрудников",
            Font = Theme.Body,
            ForeColor = Theme.Muted,
            AutoSize = true,
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 2, 0, 14)
        };

        _error.AutoSize = false;
        _error.Size = new Size(560, 28);
        _error.Font = Theme.BodyBold;
        _error.ForeColor = Color.FromArgb(190, 55, 55);
        _error.TextAlign = ContentAlignment.MiddleCenter;
        _error.Anchor = AnchorStyles.None;
        _error.Margin = new Padding(0, 8, 0, 0);

        layout.Controls.Add(logo, 0, 0);
        layout.Controls.Add(title, 0, 1);
        layout.Controls.Add(subtitle, 0, 2);
        layout.Controls.Add(BuildCard(), 0, 3);
        layout.Controls.Add(_error, 0, 4);
        Controls.Add(layout);

        AcceptButton = _submit;
        _submit.Click += (_, _) => Submit();
        Shown += (_, _) => _email.Focus();
    }

    private Panel BuildCard()
    {
        var card = new Panel
        {
            Size = new Size(520, 288),
            BackColor = Theme.Secondary,
            Anchor = AnchorStyles.None,
            Margin = new Padding(0, 2, 0, 0)
        };

        var emailCaption = Theme.Caption("Логин (адрес электронной почты)");
        emailCaption.Location = new Point(28, 18);

        _email.Location = new Point(28, 42);
        _email.TabIndex = 0;

        var passwordCaption = Theme.Caption("Пароль");
        passwordCaption.Location = new Point(28, 84);

        _password.Location = new Point(28, 108);
        _password.UseSystemPasswordChar = true;
        _password.TabIndex = 1;

        _submit.Location = new Point(28, 156);
        _submit.Size = new Size(464, 44);
        _submit.TabIndex = 2;

        var guest = Theme.HeaderButton("Продолжить как гость");
        guest.Location = new Point(28, 212);
        guest.Size = new Size(464, 44);
        guest.TabIndex = 3;
        guest.Click += (_, _) => OpenGuest();

        card.Controls.Add(emailCaption);
        card.Controls.Add(_email);
        card.Controls.Add(passwordCaption);
        card.Controls.Add(_password);
        card.Controls.Add(_submit);
        card.Controls.Add(guest);
        return card;
    }

    /// <summary>Служебный метод для иллюстраций руководства.</summary>
    internal void SetCredentials(string email, string password)
    {
        _email.Text = email;
        _password.Text = password;
    }

    private void Submit()
    {
        var email = _email.Text.Trim();
        var password = _password.Text;

        if (email.Length == 0 || password.Length == 0)
        {
            _error.Text = "Введите логин и пароль.";
            return;
        }

        _error.Text = string.Empty;
        _submit.Enabled = false;
        UseWaitCursor = true;
        try
        {
            var employee = AuthService.Authenticate(email, password);
            if (employee is null)
            {
                _error.Text = "Неверный логин или пароль.";
                _password.SelectAll();
                _password.Focus();
                return;
            }

            Session.SignIn(employee);
            OpenMain();
        }
        catch (Exception exception)
        {
            _error.Text = "Не удалось подключиться к базе данных.";
            MessageBox.Show(this,
                "Не удалось подключиться к базе данных.\n\n" + exception.Message,
                "Ошибка подключения", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UseWaitCursor = false;
            _submit.Enabled = true;
        }
    }

    private void OpenGuest()
    {
        Session.SignInAsGuest();
        OpenMain();
    }

    private void OpenMain()
    {
        Hide();
        using var main = new MainForm();
        main.ShowDialog();

        var logout = main.LogoutRequested;
        Session.SignOut();
        _password.Clear();

        if (logout)
        {
            Show();
            Activate();
            _email.Focus();
            _email.SelectAll();
        }
        else
        {
            Close();
        }
    }
}
