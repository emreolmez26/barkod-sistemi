using WebPos.Domain.Entities;

namespace WebPos.Application.Contracts;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(User user);
}
