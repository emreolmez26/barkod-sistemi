namespace WebPos.Application.Dtos;

public sealed record CategoryDto(int Id, string Name, bool IsActive);
public sealed record CreateCategoryRequest(string Name);
public sealed record UpdateCategoryRequest(string Name, bool IsActive);
