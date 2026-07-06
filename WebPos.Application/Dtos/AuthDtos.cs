using WebPos.Domain.Enums;

namespace WebPos.Application.Dtos;

public sealed record LoginRequest(string Email, string Password);
public sealed record AuthResponse(string Token, DateTime ExpiresAt, UserDto User);
public sealed record UserDto(int Id, string FullName, string Email, UserRole Role, bool IsActive);

public sealed record CreateUserRequest(string FullName, string Email, string Password, UserRole Role);
public sealed record UpdateUserRequest(string FullName, UserRole Role, bool IsActive);
