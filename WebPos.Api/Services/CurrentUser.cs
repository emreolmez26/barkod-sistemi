using System.Security.Claims;
using WebPos.Application.Contracts;

namespace WebPos.Api.Services;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public int UserId
    {
        get
        {
            var value = httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(value, out var id) ? id : throw new UnauthorizedAccessException("Kullanıcı doğrulanmadı.");
        }
    }
}
