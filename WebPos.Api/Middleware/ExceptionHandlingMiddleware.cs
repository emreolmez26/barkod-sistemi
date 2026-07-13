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
            logger.LogWarning("Validation failure. CorrelationId={CorrelationId}", context.Items[CorrelationIdMiddleware.HeaderName]);
            await WriteAsync(context, StatusCodes.Status400BadRequest, ApiResponse<object>.Fail("Validasyon hatası.", ex.Errors.Select(x => x.ErrorMessage).ToList()));
        }
        catch (AppException ex)
        {
            logger.LogWarning("Business error {StatusCode}. CorrelationId={CorrelationId} Message={Message}", ex.StatusCode, context.Items[CorrelationIdMiddleware.HeaderName], ex.Message);
            await WriteAsync(context, ex.StatusCode, ApiResponse<object>.Fail(ex.Message, ex.Errors));
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Unauthorized access. CorrelationId={CorrelationId}", context.Items[CorrelationIdMiddleware.HeaderName]);
            await WriteAsync(context, StatusCodes.Status401Unauthorized, ApiResponse<object>.Fail(ex.Message));
        }
        catch (Exception ex)
        {
            var correlationId = context.Items[CorrelationIdMiddleware.HeaderName]?.ToString();
            logger.LogError(ex, "Unhandled exception. CorrelationId={CorrelationId}", correlationId);
            await WriteAsync(context, StatusCodes.Status500InternalServerError, ApiResponse<object>.Fail($"Beklenmeyen bir hata oluştu. Hata Referansı: {correlationId}"));
        }
    }

    private static async Task WriteAsync(HttpContext context, int statusCode, ApiResponse<object> response)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(response);
    }
}
