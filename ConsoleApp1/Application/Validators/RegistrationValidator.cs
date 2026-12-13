using System.Net.Mail;
using System.Text.RegularExpressions;
using TourReservation.Application.DTOs;

namespace TourReservation.Application.Validators;

public static class RegistrationValidator
{
	public static IReadOnlyList<string> Validate(RegisterDto dto)
	{
		var errors = new List<string>();
		var fullName = dto.FullName.Trim();

		if (fullName.Length == 0)
			errors.Add("FullName sahəsi boş ola bilməz.");
		else if (fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length < 2)
			errors.Add("FullName ən azı ad və soyad daxil edilməlidir.");
		else if (!Regex.IsMatch(fullName, @"^[\p{L}\s'-]+$"))
			errors.Add("FullName yalnız hərflər, boşluq, defis və apostrof ehtiva edə bilər.");

		var email = dto.Email.Trim();
		if (email.Length == 0)
			errors.Add("Email sahəsi boş ola bilməz.");
		else
		{
			try { _ = new MailAddress(email); }
			catch { errors.Add("Email formatı yanlışdır."); }
		}

		if (dto.Password.Length < 8)
			errors.Add("Şifrə ən azı 8 simvol olmalıdır.");
		else
		{
			if (!dto.Password.Any(char.IsUpper)) errors.Add("Şifrədə böyük hərf olmalıdır.");
			if (!dto.Password.Any(char.IsLower)) errors.Add("Şifrədə kiçik hərf olmalıdır.");
			if (!dto.Password.Any(char.IsDigit)) errors.Add("Şifrədə rəqəm olmalıdır.");
			if (!dto.Password.Any(ch => !char.IsLetterOrDigit(ch))) errors.Add("Şifrədə xüsusi simvol olmalıdır.");
		}

		if (!string.Equals(dto.Password, dto.ConfirmPassword, StringComparison.Ordinal))
			errors.Add("Şifrə təsdiqi eyni olmalıdır.");

		return errors;
	}
}
