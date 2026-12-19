using _4._Presentation.UI;
using _3._Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using _2._Application.Services;
using _3._Infrastructure.Repositories;
using _4._Presentation.Menus;
using _1._Domain.Entities;


Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8;
string connectionString = @"Server=(localdb)\MSSQLLocalDB;Database=TourApp;Trusted_Connection=True;TrustServerCertificate=True;";
DbContextOptionsBuilder<TourDbContext> builder = new DbContextOptionsBuilder<TourDbContext>();
builder.UseSqlServer(connectionString);
using TourDbContext context = new TourDbContext(builder.Options);
Db = context;
try
{
    context.Database.EnsureCreated();
    context.EnsureBookingPrices();
    context.Database.ExecuteSqlRaw("IF OBJECT_ID(N'dbo.Users', N'U') IS NULL BEGIN CREATE TABLE dbo.Users (Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, UserName nvarchar(128) NOT NULL, PasswordHash nvarchar(max) NOT NULL); CREATE UNIQUE INDEX IX_Users_UserName ON dbo.Users(UserName); END");
    context.Database.ExecuteSqlRaw("IF COL_LENGTH(N'dbo.Users', N'Role') IS NULL ALTER TABLE dbo.Users ADD [Role] int NOT NULL DEFAULT (0);");
    context.Database.ExecuteSqlRaw("IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Users') AND name=N'IX_Users_Role' AND is_unique=1 AND has_filter=1) DROP INDEX IX_Users_Role ON dbo.Users;");
    context.Database.ExecuteSqlRaw("IF COL_LENGTH(N'dbo.Bookings', N'UserId') IS NULL ALTER TABLE dbo.Bookings ADD UserId int NULL;");
    context.Database.ExecuteSqlRaw("IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Bookings') AND name = N'FK_Bookings_Users_UserId') ALTER TABLE dbo.Bookings ADD CONSTRAINT FK_Bookings_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users(Id);");
    context.Database.ExecuteSqlRaw("IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Bookings') AND name = N'IX_Bookings_UserId') CREATE INDEX IX_Bookings_UserId ON dbo.Bookings(UserId);");
    context.Database.ExecuteSqlRaw("IF COL_LENGTH(N'dbo.Users', N'FullName') IS NULL ALTER TABLE dbo.Users ADD FullName nvarchar(200) NULL;");
    context.Database.ExecuteSqlRaw("IF COL_LENGTH(N'dbo.Users', N'Email') IS NULL ALTER TABLE dbo.Users ADD Email nvarchar(254) COLLATE Latin1_General_100_CI_AS NULL;");
    context.Database.ExecuteSqlRaw("IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = N'IX_Users_Email') CREATE UNIQUE INDEX IX_Users_Email ON dbo.Users(Email) WHERE Email IS NOT NULL;");
    AuthService auth = new(context);
    void Register(bool admin)
    {
        Line("Esc  geri    /    Şifrə ən azı 8 simvol olmalıdır.");
        var name = Ask("Ad və soyad", NameValidator.Validate);
        var email = Ask("E-poçt", auth.ValidateEmail);
        Line("Böyük və kiçik hərf, rəqəm və xüsusi simvol istifadə edin.");
        var pass = Ask("Şifrə", AuthService.ValidatePassword, true);
        var confirm = Ask("Şifrəni təkrarlayın", s => AuthService.ValidateConfirmation(pass, s), true);
        Line(admin ? auth.RegisterAdmin(name, email, pass, confirm) : auth.Register(name, email, pass, confirm), ConsoleColor.Yellow);
    }
    while (true)
    {
        Profile = "";
        context.ChangeTracker.Clear();
        int choice = Menu("Səyahətinizi planlayın", "Çıxış", ["Hesaba daxil ol", "İstifadəçi qeydiyyatı", "Admin qeydiyyatı"], true);
        if (choice == 0) return;
        if (choice is 2 or 3) { Run(choice == 3 ? "Admin qeydiyyatı" : "İstifadəçi qeydiyyatı", () => Register(choice == 3)); continue; }
        Page("Hesaba giriş   /   Esc  geri");
        User? user;
        try
        {
            var email = Ask("E-poçt", s => s == "" ? "E-poçt boş ola bilməz." : null);
            var password = Ask("Şifrə", s => string.IsNullOrWhiteSpace(s) ? "Şifrə boş ola bilməz." : null, true);
            user = auth.Login(email, password);
        }
        catch (Back) { continue; }
        if (user == null) { Error("E-poçt və ya şifrə yanlışdır"); Pause(); continue; }
        bool admin = user.Role == UserRole.Admin;
        Profile = $"{user.FullName ?? user.Email}  /  {(admin ? "Admin" : "İstifadəçi")}";
        var tr = new TourRepository(context);
        var br = new BookingRepository(context);
        var tours = new TourService(tr, br, user);
        var bookings = new BookingService(tr, br, user);
        var routes = new TourMenu(tours);
        var tickets = new BookingMenu(bookings, tours, user.FullName);
        while (true)
        {
            context.ChangeTracker.Clear();
            int upcoming = context.Tours.Count(t => t.StartDate >= DateTime.Today);
            int active = context.Bookings.Count(b => (admin || b.UserId == user.Id) && b.Status == _1._Domain.Enums.BookingStatus.Active);
            int section = Menu("Səyahət paneli", "Hesabdan çıx", ["Turlar", "Rezervasiyalar"], true,
                $"{upcoming} qarşıdakı tur    /    {active} aktiv rezervasiya");
            if (section == 0) break;
            if (section == 1) routes.Show(); else tickets.Show();
        }
    }
}
catch (EndOfStreamException) { }
catch (Microsoft.Data.SqlClient.SqlException) { Error("TourApp bazasına müraciət alınmadı. LocalDB bağlantısını yoxlayın."); Pause(); }
finally { if (!Console.IsOutputRedirected) { Console.CursorVisible = true; Console.ResetColor(); } }









