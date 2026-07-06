using Microsoft.EntityFrameworkCore;
using WebPos.Application.Common;
using WebPos.Application.Contracts;
using WebPos.Application.Dtos;
using WebPos.Domain.Entities;

namespace WebPos.Application.Services;

public sealed class CategoryService(IAppDbContext db)
{
    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await db.Categories
            .OrderBy(x => x.Name)
            .Select(x => new CategoryDto(x.Id, x.Name, x.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new AppException("Kategori adı boş olamaz.");
        }

        var exists = await db.Categories.AnyAsync(x => x.Name == request.Name.Trim(), cancellationToken);
        if (exists)
        {
            throw new AppException("Kategori zaten kayıtlı.");
        }

        var category = new Category { Name = request.Name.Trim(), IsActive = true };
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        return new CategoryDto(category.Id, category.Name, category.IsActive);
    }

    public async Task<CategoryDto> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await db.Categories.FindAsync([id], cancellationToken) ?? throw new AppException("Kategori bulunamadı.", 404);
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new AppException("Kategori adı boş olamaz.");
        }

        category.Name = request.Name.Trim();
        category.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        return new CategoryDto(category.Id, category.Name, category.IsActive);
    }
}
