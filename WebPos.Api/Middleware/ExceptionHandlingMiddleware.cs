using FluentValidation;
using WebPos.Application.Common;

namespace WebPos.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ValidationException ex)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, ApiResponse<object>.Fail("Validasyon hatası.", ex.Errors.Select(x => x.ErrorMessage).ToList()));
        }
        catch (AppException ex)
        {
            await WriteAsync(context, ex.StatusCode, ApiResponse<object>.Fail(ex.Message, ex.Errors));
        }
        catch (UnauthorizedAccessException ex)
        {
            await WriteAsync(context, StatusCodes.Status401Unauthorized, ApiResponse<object>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception");
            await WriteAsync(context, StatusCodes.Status500InternalServerError, ApiResponse<object>.Fail("Beklenmeyen bir hata oluştu."));
        }
    }

    private static async Task WriteAsync(HttpContext context, int statusCode, ApiResponse<object> response)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(response);
    }
}
