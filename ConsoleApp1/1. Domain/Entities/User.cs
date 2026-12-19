using _1._Domain.Enums;
namespace _1._Domain.Entities;

public enum UserRole { User = 0, Admin = 1 }

public class User
{
	public UserRole Role { get; set; } = UserRole.User;
	public int Id { get; set; }
	public string UserName { get; set; } = string.Empty;
	public string? FullName { get; set; }
	public string? Email { get; set; }
	public string PasswordHash { get; set; } = string.Empty;
}