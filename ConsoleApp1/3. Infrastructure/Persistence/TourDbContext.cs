using Microsoft.EntityFrameworkCore;
using _1._Domain.Entities;

namespace _3._Infrastructure.Persistence;

public class TourDbContext : DbContext
{
    public TourDbContext(DbContextOptions<TourDbContext> options) : base(options) { }

    public DbSet<Tour> Tours => Set<Tour>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<User> Users => Set<User>();

    // İlk açılışda bazanı yaradır, köhnə bazalarda çatışmayan sütunları əlavə edir.
    public void PrepareDatabase()
    {
        Database.EnsureCreated();
        EnsureBookingPrices();
        PrepareUserTable();
        LinkBookingsToUsers();
    }

    private void PrepareUserTable()
    {
        Database.ExecuteSqlRaw("""
            IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Users (
                    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    UserName nvarchar(128) NOT NULL,
                    PasswordHash nvarchar(max) NOT NULL
                );
                CREATE UNIQUE INDEX IX_Users_UserName ON dbo.Users(UserName);
            END
            IF COL_LENGTH(N'dbo.Users', N'Role') IS NULL
                ALTER TABLE dbo.Users ADD [Role] int NOT NULL DEFAULT (0);
            IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Users')
                       AND name=N'IX_Users_Role' AND is_unique=1 AND has_filter=1)
                DROP INDEX IX_Users_Role ON dbo.Users;
            IF COL_LENGTH(N'dbo.Users', N'FullName') IS NULL
                ALTER TABLE dbo.Users ADD FullName nvarchar(200) NULL;
            IF COL_LENGTH(N'dbo.Users', N'Email') IS NULL
                ALTER TABLE dbo.Users ADD Email nvarchar(254) COLLATE Latin1_General_100_CI_AS NULL;
            """);

        Database.ExecuteSqlRaw("""
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Users') AND name = N'IX_Users_Email')
                CREATE UNIQUE INDEX IX_Users_Email ON dbo.Users(Email) WHERE Email IS NOT NULL;
            """);
    }

    private void LinkBookingsToUsers()
    {
        Database.ExecuteSqlRaw("""
            IF COL_LENGTH(N'dbo.Bookings', N'UserId') IS NULL
                ALTER TABLE dbo.Bookings ADD UserId int NULL;
            """);
        Database.ExecuteSqlRaw("""
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.Bookings')
                           AND name = N'FK_Bookings_Users_UserId')
                ALTER TABLE dbo.Bookings ADD CONSTRAINT FK_Bookings_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users(Id);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Bookings') AND name = N'IX_Bookings_UserId')
                CREATE INDEX IX_Bookings_UserId ON dbo.Bookings(UserId);
            """);
    }

    public void EnsureBookingPrices()
    {
        // Köhnə rezervasiyalar üçün qiymət yalnız ilk keçiddə yazılır.
        using var tx = Database.BeginTransaction();
        Database.ExecuteSqlRaw("""
            IF COL_LENGTH(N'dbo.Bookings', N'PriceHistoryJson') IS NULL
                ALTER TABLE dbo.Bookings ADD PriceHistoryJson nvarchar(max) NULL;
            IF COL_LENGTH(N'dbo.Bookings', N'PriceAtBooking') IS NULL
            BEGIN
                ALTER TABLE dbo.Bookings ADD PriceAtBooking decimal(18,2) NULL;
                EXEC(N'UPDATE b SET PriceAtBooking = t.Price
                       FROM dbo.Bookings b JOIN dbo.Tours t ON b.TourId = t.Id');
                EXEC(N'ALTER TABLE dbo.Bookings ALTER COLUMN PriceAtBooking decimal(18,2) NOT NULL');
            END
            """);
        tx.Commit();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Booking>().Property(b => b.PriceAtBooking).HasPrecision(18, 2);
        modelBuilder.Entity<Tour>().Property(t => t.Price).HasPrecision(18, 2);
        modelBuilder.Entity<User>().Property(u => u.UserName).HasMaxLength(128).IsRequired();
        modelBuilder.Entity<User>().HasIndex(u => u.UserName).IsUnique();
        modelBuilder.Entity<User>().Property(u => u.FullName).HasMaxLength(200);
        modelBuilder.Entity<User>().Property(u => u.Email).HasMaxLength(254).UseCollation("Latin1_General_100_CI_AS");
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
        modelBuilder.Entity<Booking>().HasOne(b => b.User).WithMany().HasForeignKey(b => b.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Booking>().HasOne(b => b.Tour).WithMany().HasForeignKey(b => b.TourId).OnDelete(DeleteBehavior.Restrict);
    }
}
