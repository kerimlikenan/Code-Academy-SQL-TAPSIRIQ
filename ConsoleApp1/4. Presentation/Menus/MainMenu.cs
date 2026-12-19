using _1._Domain.Entities;
using _1._Domain.Enums;
using _2._Application.Services;
using _3._Infrastructure.Persistence;
using _3._Infrastructure.Repositories;
using _4._Presentation.UI;

namespace _4._Presentation.Menus;

public class MainMenu(TourDbContext context)
{
    private readonly AuthService auth = new(context);

    public void Show()
    {
        string[] options = ["Hesaba daxil ol", "İstifadəçi qeydiyyatı", "Admin qeydiyyatı"];
        while (true)
        {
            Profile = "";
            context.ChangeTracker.Clear();
            int choice = Menu("Səyahətinizi planlayın", "Çıxış", options, true);
            switch (choice)
            {
                case 0: return;
                case 1: Login(); break;
                case 2: Run(options[1], () => Register(false)); break;
                case 3: Run(options[2], () => Register(true)); break;
            }
        }
    }

    private void Register(bool admin)
    {
        Line("Esc  geri    /    Şifrə ən azı 8 simvol olmalıdır.");
        var name = Ask("Ad və soyad", NameValidator.Validate);
        var email = Ask("E-poçt", auth.ValidateEmail);
        Line("Böyük və kiçik hərf, rəqəm və xüsusi simvol istifadə edin.");
        var pass = Ask("Şifrə", AuthService.ValidatePassword, true);
        var confirm = Ask("Şifrəni təkrarlayın", s => AuthService.ValidateConfirmation(pass, s), true);
        Line(admin ? auth.RegisterAdmin(name, email, pass, confirm) : auth.Register(name, email, pass, confirm), ConsoleColor.Yellow);
    }

    private void Login()
    {
        Page("Hesaba giriş   /   Esc  geri");
        try
        {
            var email = Ask("E-poçt", s => s == "" ? "E-poçt boş ola bilməz." : null);
            var password = Ask("Şifrə", s => string.IsNullOrWhiteSpace(s) ? "Şifrə boş ola bilməz." : null, true);
            User? user = auth.Login(email, password);
            if (user == null)
            {
                Error("E-poçt və ya şifrə yanlışdır");
                Pause();
                return;
            }
            ShowDashboard(user);
        }
        catch (Back) { return; }
    }

    private void ShowDashboard(User user)
    {
        bool admin = user.Role == UserRole.Admin;
        Profile = $"{user.FullName ?? user.Email}  /  {(admin ? "Admin" : "İstifadəçi")}";
        var tourRepository = new TourRepository(context);
        var bookingRepository = new BookingRepository(context);
        var tours = new TourService(tourRepository, bookingRepository, user);
        var bookings = new BookingService(tourRepository, bookingRepository, user);
        var routes = new TourMenu(tours);
        var tickets = new BookingMenu(bookings, tours, user.FullName);
        while (true)
        {
            context.ChangeTracker.Clear();
            int upcoming = context.Tours.Count(t => t.StartDate >= DateTime.Today);
            int active = context.Bookings.Count(b => (admin || b.UserId == user.Id) && b.Status == BookingStatus.Active);
            int section = Menu("Səyahət paneli", "Hesabdan çıx", ["Turlar", "Rezervasiyalar"], true,
                $"{upcoming} qarşıdakı tur    /    {active} aktiv rezervasiya");
            if (section == 0) break;
            if (section == 1) routes.Show(); else tickets.Show();
        }
    }
}
