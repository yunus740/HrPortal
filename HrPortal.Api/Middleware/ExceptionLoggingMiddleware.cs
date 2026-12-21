using HrPortal.Common.Models;
using HrPortal.Services.Logging;

namespace HrPortal.Api.Middleware;

/// <summary>
/// Controller'lardan taşan beklenmeyen hataları yakalar, loga (Level=Error) yazar ve kullanıcıya
/// iç ayrıntıları göstermeden 500 döner.
/// </summary>
public class ExceptionLoggingMiddleware
{
    private readonly RequestDelegate _next;
    public ExceptionLoggingMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IAuditLogger audit)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // İstemci bağlantıyı kendisi kapattı; hata değil.
        }
        catch (Exception ex)
        {
            await audit.LogAsync(LogActions.Error, LogEntities.System, null,
                $"{context.Request.Method} {context.Request.Path}: {ex.GetType().Name} - {ex.Message}", LogLevels.Error);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new { message = "Beklenmeyen bir hata oluştu." });
            }
        }
    }
}
