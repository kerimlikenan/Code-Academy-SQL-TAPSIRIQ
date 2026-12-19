using System.Net.Mail;
using _2._Application.Services;
using System.Security.Cryptography;
using _1._Domain.Entities;
using Microsoft.EntityFrameworkCore;
namespace _3._Infrastructure.Persistence;
public class AuthService
{
	private readonly TourDbContext _context;
	public AuthService(TourDbContext context) { _context = context; }
	private static bool ValidEmail(string email)
	{
		if (email.Length > 254 || email.Any(char.IsWhiteSpace) || !MailAddress.TryCreate(email, out var address)
			|| address.Address != email || address.User.Length > 64 || email.Contains("..")
			|| address.User.StartsWith('.') || address.User.EndsWith('.') || email.Count(c => c == '@') != 1)
			return false;
		var labels = address.Host.Split('.');
		return labels.Length >= 2 && labels[^1].Any(char.IsLetter)
			&& labels.All(label => label.Length is >= 1 and <= 63 && !label.StartsWith('-')
				&& !label.EndsWith('-') && label.All(c => char.IsLetterOrDigit(c) || c == '-'));
	}

	public string? ValidateEmail(string? value)
	{
		if (string.IsNullOrWhiteSpace(value)) return "E-poçt boş ola bilməz.";
		string email = value.Trim();
		if (!ValidEmail(email)) return "E-poçt formatı yanlışdır.";
		return _context.Users.Any(u => u.Email == email) ? "Bu e-poçt artıq qeydiyyatdan keçib." : null;
	}

	public static string? ValidatePassword(string? value)
	{
		if (string.IsNullOrWhiteSpace(value)) return "Şifrə boş ola bilməz.";
		var missing = new List<string>();
		if (value.Length < 8) missing.Add("ən azı 8 simvol");
		if (!value.Any(char.IsUpper)) missing.Add("böyük hərf");
		if (!value.Any(char.IsLower)) missing.Add("kiçik hərf");
		if (!value.Any(char.IsDigit)) missing.Add("rəqəm");
		if (!value.Any(c => char.IsPunctuation(c) || char.IsSymbol(c))) missing.Add("xüsusi simvol");
		return missing.Count == 0 ? null : "Şifrə üçün tələb olunur: " + string.Join(", ", missing) + ".";
	}

	public static string? ValidateConfirmation(string password, string? confirm)
	{
		if (string.IsNullOrWhiteSpace(confirm)) return "Şifrə təsdiqi boş ola bilməz.";
		return password == confirm ? null : "Şifrələr uyğun gəlmir.";
	}


    public string Register(string fullName, string email, string password, string confirmPassword)
        => CreateUser(fullName, email, password, confirmPassword, UserRole.User);

    public string RegisterAdmin(string fullName, string email, string password, string confirmPassword)
        => CreateUser(fullName, email, password, confirmPassword, UserRole.Admin);

    private string CreateUser(string fullName, string email, string password, string confirmPassword, UserRole role)
	{
		string? error = NameValidator.Validate(fullName) ?? ValidateEmail(email) ?? ValidatePassword(password)
			?? ValidateConfirmation(password, confirmPassword);
		if (error != null) return error;
		fullName = NameValidator.Normalize(fullName);
		email = email.Trim();
		byte[] salt = RandomNumberGenerator.GetBytes(16);
		byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210000, HashAlgorithmName.SHA256, 32);
		User user = new User { Role = role, UserName = Guid.NewGuid().ToString("N"), FullName = fullName, Email = email, PasswordHash = Convert.ToBase64String(salt.Concat(hash).ToArray()) };
		_context.Users.Add(user);
		try { _context.SaveChanges(); }
		catch (DbUpdateException ex)
		{
			_context.Entry(user).State = EntityState.Detached;
			if (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
				return ValidateEmail(email) ?? "Bu e-poçt artıq qeydiyyatdan keçib.";
			return "Hesab bazada saxlanmadı. Yenidən cəhd edin.";
		}
		return "Hesab yaradıldı.";
	}
	public User? Login(string email, string password)
	{
		if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return null;
		email = email.Trim();
		if (!ValidEmail(email)) return null;
		return Verify(_context.Users.SingleOrDefault(u => u.Email == email), password);
	}

	private static User? Verify(User? user, string password)
	{
		if (user == null || string.IsNullOrEmpty(password)) return null;
		byte[] data;
		try { data = Convert.FromBase64String(user.PasswordHash); }
		catch (FormatException) { return null; }
		if (data.Length != 48) return null;
		byte[] salt = data[..16];
		byte[] expected = data[16..];
		byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 210000, HashAlgorithmName.SHA256, 32);
		return CryptographicOperations.FixedTimeEquals(expected, actual) ? user : null;
	}
}