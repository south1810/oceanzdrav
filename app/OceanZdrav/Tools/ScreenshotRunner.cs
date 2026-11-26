using System.Runtime.InteropServices;
using OceanZdrav.Data;
using OceanZdrav.Forms;
using OceanZdrav.Services;

namespace OceanZdrav.Tools;

/// <summary>
/// Служебный режим формирования иллюстраций для документации.
/// Запуск: OceanZdrav.exe --screenshots &lt;папка&gt;
/// </summary>
internal static class ScreenshotRunner
{
    private const string PharmacistEmail = "we3l08z5@gmail.com";
    private const string PharmacistPassword = "rA19Gu";
    private const string AdminEmail = "2de17h@mail.ru";
    private const string AdminPassword = "tYS7a7";

    private const uint PwRenderFullContent = 0x00000002;
    private const uint SwShow = 5;

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, uint command);

    public static void Run(string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);

        var login = new LoginForm();
        Capture(login, Path.Combine(outputDirectory, "01-login.png"));

        var filled = new LoginForm();
        filled.SetCredentials(PharmacistEmail, PharmacistPassword);
        Capture(filled, Path.Combine(outputDirectory, "02-login-filled.png"));

        var pharmacist = AuthService.Authenticate(PharmacistEmail, PharmacistPassword)
                         ?? throw new InvalidOperationException("Не найден демонстрационный фармацевт.");
        var admin = AuthService.Authenticate(AdminEmail, AdminPassword)
                    ?? throw new InvalidOperationException("Не найден демонстрационный администратор.");

        Session.SignInAsGuest();
        var guestForm = new MainForm();
        guestForm.DemoApply("", null, null, null, 1);
        Capture(guestForm, Path.Combine(outputDirectory, "03-main-guest.png"));

        Session.SignIn(pharmacist);
        var pharmacistForm = new MainForm();
        pharmacistForm.DemoApply("", null, null, null, 1);
        Capture(pharmacistForm, Path.Combine(outputDirectory, "04-main-pharmacist.png"));

        Session.SignIn(admin);
        var adminForm = new MainForm();
        adminForm.DemoApply("", null, null, null, 1);
        Capture(adminForm, Path.Combine(outputDirectory, "05-main-admin.png"));

        var filtered = new MainForm();
        filtered.DemoApply("рецепт", "По рецепту", null, "Да", 4);
        Capture(filtered, Path.Combine(outputDirectory, "06-main-search.png"));

        var medicines = MedicineService.GetAll();
        var orderMedicines = medicines.Where(m => m.Id is 1 or 6 or 9).ToList();

        Session.SignIn(pharmacist);
        var order = new OrderFormPreview(orderMedicines);
        Capture(order.Form, Path.Combine(outputDirectory, "07-order-form.png"));

        Session.SignIn(admin);
        Capture(new MedicineEditForm(medicines.First(m => m.Id == 6)),
            Path.Combine(outputDirectory, "08-medicine-edit.png"));
        Capture(new MedicineEditForm(null), Path.Combine(outputDirectory, "09-medicine-add.png"));
        Capture(new OrdersForm(), Path.Combine(outputDirectory, "10-orders.png"));
        Session.SignIn(pharmacist);
        Capture(new BonusCardForm(), Path.Combine(outputDirectory, "11-bonus-cards.png"));

        Console.WriteLine("Скриншоты сформированы: " + outputDirectory);
        Application.Exit();
    }

    /// <summary>Обёртка, чтобы создать окно заказа и заполнить его демонстрационными данными.</summary>
    private sealed class OrderFormPreview
    {
        public OrderForm Form { get; }

        public OrderFormPreview(IReadOnlyList<Models.Medicine> medicines)
        {
            Form = OrderForm.CreateForDemo(medicines);
            Form.DemoFill(2, 3, "Покупатель просил упаковать отдельно", "778102");
        }
    }

    private static void Capture(Form form, string path)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(60, 60);
        form.Show();
        form.BringToFront();
        form.Activate();
        Application.DoEvents();
        ShowWindow(form.Handle, SwShow);
        Thread.Sleep(350);
        Application.DoEvents();

        using var full = new Bitmap(form.Width, form.Height);
        using (var graphics = Graphics.FromImage(full))
        {
            var hdc = graphics.GetHdc();
            try
            {
                PrintWindow(form.Handle, hdc, PwRenderFullContent);
            }
            finally
            {
                graphics.ReleaseHdc(hdc);
            }
        }

        var client = form.RectangleToScreen(form.ClientRectangle);
        var crop = new Rectangle(client.X - form.Left, client.Y - form.Top, client.Width, client.Height);
        crop.Intersect(new Rectangle(Point.Empty, form.Size));

        using var bitmap = crop.Width > 0 && crop.Height > 0
            ? full.Clone(crop, full.PixelFormat)
            : (Bitmap)full.Clone();
        bitmap.Save(path);

        form.Hide();
        form.Dispose();
    }
}
