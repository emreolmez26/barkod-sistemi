using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;

namespace WebPos.Application.Services;

public sealed class AuthService(IAppDbContext db, IPasswordHasher passwordHasher, ITokenService tokenService)
{
    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.FirstOrDefaultAsync(x => x.Email == request.Email && x.IsActive, cancellationToken)
            ?? throw new AppException("E-posta veya şifre hatalı.", 401);

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new AppException("E-posta veya şifre hatalı.", 401);
        }

        var token = tokenService.CreateToken(user);
        return new AuthResponse(token.Token, token.ExpiresAt, new UserDto(user.Id, user.FullName, user.Email, user.Role, user.IsActive));
    }
}
