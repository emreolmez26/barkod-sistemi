using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;

namespace WebPos.Application.Services;

public sealed class UserService(IAppDbContext db, IPasswordHasher passwordHasher)
{
    public async Task<IReadOnlyList<UserDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await db.Users.OrderBy(x => x.FullName)
            .Select(x => new UserDto(x.Id, x.FullName, x.Email, x.Role, x.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
        {
            throw new AppException("Kullanıcı bilgileri eksik.");
        }

        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(x => x.Email == email, cancellationToken))
        {
            throw new AppException("E-posta zaten kayıtlı.");
        }

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = passwordHasher.Hash(request.Password),
            Role = request.Role,
            IsActive = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return new UserDto(user.Id, user.FullName, user.Email, user.Role, user.IsActive);
    }

    public async Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.FindAsync([id], cancellationToken) ?? throw new AppException("Kullanıcı bulunamadı.", 404);
        user.FullName = request.FullName.Trim();
        user.Role = request.Role;
        user.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return new UserDto(user.Id, user.FullName, user.Email, user.Role, user.IsActive);
    }
}
