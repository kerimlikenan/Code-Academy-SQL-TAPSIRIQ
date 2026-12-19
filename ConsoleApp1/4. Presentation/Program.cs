using _3._Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using _4._Presentation.Menus;


Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8;
string connectionString = @"Server=(localdb)\MSSQLLocalDB;Database=TourApp;Trusted_Connection=True;TrustServerCertificate=True;";
DbContextOptionsBuilder<TourDbContext> builder = new DbContextOptionsBuilder<TourDbContext>();
builder.UseSqlServer(connectionString);
using TourDbContext context = new TourDbContext(builder.Options);
Db = context;
try
{
    context.PrepareDatabase();
    var menu = new MainMenu(context);
    menu.Show();
}
catch (EndOfStreamException) { }
catch (Microsoft.Data.SqlClient.SqlException)
{
    Error("TourApp bazasına müraciət alınmadı. LocalDB bağlantısını yoxlayın.");
    Pause();
}
finally
{
    if (!Console.IsOutputRedirected)
    {
        Console.CursorVisible = true;
        Console.ResetColor();
    }
}




