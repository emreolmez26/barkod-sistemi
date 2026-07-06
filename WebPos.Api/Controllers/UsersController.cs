using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebPos.Application.Common;
using WebPos.Application.Dtos;
using WebPos.Application.Services;

namespace WebPos.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/[controller]")]
public sealed class UsersController(UserService userService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserDto>>>> Get(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<IReadOnlyList<UserDto>>.Ok(await userService.GetAllAsync(cancellationToken)));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<UserDto>>> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<UserDto>.Ok(await userService.CreateAsync(request, cancellationToken)));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<UserDto>>> Update(int id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<UserDto>.Ok(await userService.UpdateAsync(id, request, cancellationToken)));
    }
}
