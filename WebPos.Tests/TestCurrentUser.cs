using WebPos.Application.Contracts;

namespace WebPos.Tests;

public sealed class TestCurrentUser(int userId = 1) : ICurrentUser
{
    public int UserId { get; } = userId;
}
