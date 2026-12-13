using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TourReservation.Application.DTOs;
using TourReservation.Application.Validators;
using TourReservation.Domain.Entities;
using TourReservation.Domain.Enums;
using TourReservation.Infrastructure.Data;
using TourReservation.Infrastructure.Repositories;

namespace TourReservation.Presentation.Menus;

public static class MainMenu
{
	public static async Task RunAsync()
	{
		var options = new DbContextOptionsBuilder<AppDbContext>()
			.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=TourReservationDb;Trusted_Connection=True;TrustServerCertificate=True")
			.Options;

		await using var context = new AppDbContext(options);
		await context.Database.EnsureCreatedAsync();

		var tourRepository = new TourRepository(context);
		var bookingRepository = new BookingRepository(context);
		var userRepository = new UserRepository(context);

		while (true)
		{
			Console.WriteLine("\n1. Tours  2. Bookings  3. Register  4. Login  0. Exit");
			Console.Write("Seçim: ");

			switch (Console.ReadLine()?.Trim())
			{
				case "1":
					await ShowToursAsync(tourRepository);
					break;
				case "2":
					await ShowBookingsAsync(tourRepository, bookingRepository);
					break;
				case "3":
					await RegisterAsync(userRepository);
					break;
				case "4":
					await LoginAsync(userRepository);
					break;
				case "0":
					return;
				default:
					Console.WriteLine("Yanlış seçim.");
					break;
			}
		}
	}

	private static async Task ShowToursAsync(TourRepository repository)
	{
		Console.WriteLine("\n1. Yarat  2. Siyahı  3. Axtar  4. Sil");
		Console.Write("Seçim: ");

		switch (Console.ReadLine()?.Trim())
		{
			case "1":
				var tour = ReadTour();
				await repository.AddAsync(tour);
				Console.WriteLine("Tur yaradıldı.");
				break;
			case "2":
				foreach (var item in await repository.GetAllAsync())
					PrintTour(item);
				break;
			case "3":
				Console.Write("Açar söz: ");
				foreach (var item in await repository.SearchAsync(Console.ReadLine() ?? string.Empty))
					PrintTour(item);
				break;
			case "4":
				Console.Write("ID: ");
				if (int.TryParse(Console.ReadLine(), out var id))
				{
					await repository.DeleteAsync(id);
					Console.WriteLine("Silindi.");
				}
				break;
		}
	}

	private static async Task ShowBookingsAsync(TourRepository tourRepository, BookingRepository repository)
	{
		Console.WriteLine("\n1. Yarat  2. Siyahı  3. Ləğv et");
		Console.Write("Seçim: ");

		switch (Console.ReadLine()?.Trim())
		{
			case "1":
				Console.Write("Tour ID: ");
				if (!int.TryParse(Console.ReadLine(), out var tourId)) return;

				var tour = await tourRepository.GetByIdAsync(tourId);
				if (tour is null)
				{
					Console.WriteLine("Tur tapılmadı.");
					return;
				}

				Console.Write("Müştərinin adı: ");
				var customerName = Console.ReadLine()?.Trim() ?? string.Empty;
				Console.Write("Yer sayı: ");
				if (!int.TryParse(Console.ReadLine(), out var seatCount) || seatCount <= 0)
				{
					Console.WriteLine("Yer sayı müsbət tam ədəd olmalıdır.");
					return;
				}

				var activeSeats = (await repository.GetByTourAsync(tourId))
					.Where(x => x.Status == BookingStatus.Active)
					.Sum(x => x.SeatCount);

				if (activeSeats + seatCount > tour.Capacity)
				{
					Console.WriteLine("Aktiv rezervasiya yerləri tur tutumunu keçir.");
					return;
				}

				await repository.AddAsync(new Booking
				{
					TourId = tourId,
					CustomerName = customerName,
					SeatCount = seatCount,
					Status = BookingStatus.Active,
					CreatedAt = DateTime.UtcNow
				});
				Console.WriteLine("Rezervasiya yaradıldı.");
				break;
			case "2":
				foreach (var item in await repository.GetAllAsync())
					Console.WriteLine($"#{item.Id} | Tour {item.TourId} | {item.CustomerName} | {item.SeatCount} yer | {item.Status}");
				break;
			case "3":
				Console.Write("Booking ID: ");
				if (int.TryParse(Console.ReadLine(), out var bookingId))
				{
					var booking = await repository.GetByIdAsync(bookingId);
					if (booking is null)
						Console.WriteLine("Rezervasiya tapılmadı.");
					else if (booking.Status == BookingStatus.Cancelled)
						Console.WriteLine("Rezervasiya artıq ləğv olunub.");
					else
					{
						booking.Status = BookingStatus.Cancelled;
						await repository.UpdateAsync(booking);
						Console.WriteLine("Rezervasiya ləğv edildi.");
					}
				}
				break;
		}
	}

	private static async Task RegisterAsync(UserRepository repository)
	{
		Console.Write("FullName: ");
		var fullName = Console.ReadLine()?.Trim() ?? string.Empty;
		Console.Write("Email: ");
		var email = Console.ReadLine()?.Trim().ToLowerInvariant() ?? string.Empty;
		Console.Write("Password: ");
		var password = Console.ReadLine() ?? string.Empty;
		Console.Write("ConfirmPassword: ");
		var confirmPassword = Console.ReadLine() ?? string.Empty;

		var dto = new RegisterDto(fullName, email, password, confirmPassword);
		var errors = RegistrationValidator.Validate(dto);
		if (errors.Count > 0)
		{
			foreach (var error in errors) Console.WriteLine(error);
			return;
		}

		if (await repository.GetByEmailAsync(email) is not null)
		{
			Console.WriteLine("Bu e-poçt ilə artıq hesab mövcuddur.");
			return;
		}

		await repository.AddAsync(new User
		{
			FullName = fullName,
			Email = email,
			PasswordHash = HashPassword(password)
		});
		Console.WriteLine("Hesab yaradıldı.");
	}

	private static async Task LoginAsync(UserRepository repository)
	{
		Console.Write("Email: ");
		var email = Console.ReadLine()?.Trim().ToLowerInvariant() ?? string.Empty;
		Console.Write("Password: ");
		var password = Console.ReadLine() ?? string.Empty;

		var user = await repository.GetByEmailAsync(email);
		if (user is null || user.PasswordHash != HashPassword(password))
		{
			Console.WriteLine("E-poçt və ya şifrə yanlışdır");
			return;
		}

		Console.WriteLine($"Xoş gəldiniz, {user.FullName}");
	}

	private static Tour ReadTour()
	{
		Console.Write("Ad: ");
		var name = Console.ReadLine()?.Trim() ?? string.Empty;
		Console.Write("İstiqamət: ");
		var destination = Console.ReadLine()?.Trim() ?? string.Empty;
		Console.Write("Başlama tarixi (yyyy-MM-dd): ");
		DateTime.TryParse(Console.ReadLine(), out var startDate);
		Console.Write("Qiymət: ");
		decimal.TryParse(Console.ReadLine(), out var price);
		Console.Write("Tutum: ");
		int.TryParse(Console.ReadLine(), out var capacity);

		return new Tour
		{
			Name = name,
			Destination = destination,
			StartDate = startDate,
			Price = price,
			Capacity = capacity
		};
	}

	private static void PrintTour(Tour tour) =>
		Console.WriteLine($"#{tour.Id} | {tour.Name} | {tour.Destination} | {tour.StartDate:yyyy-MM-dd} | {tour.Price:0.00} AZN | {tour.Capacity} yer");

	private static string HashPassword(string password)
	{
		var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
		return Convert.ToHexString(bytes);
	}
}
