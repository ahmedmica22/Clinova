using System.Data.Common;
using Clinova.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace Clinova.Presentation.Controllers;

// Maps application and database failures to ProblemDetails for every API controller.
public sealed class ApiExceptionFilter(IStringLocalizer<SharedText> text) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var status = DatabaseStatus(context.Exception) ?? context.Exception switch
        {
            UnauthorizedAccessException => 403,
            KeyNotFoundException => 404,
            ArgumentException => 400,
            InvalidOperationException => 409,
            _ => 0
        };
        if (status == 0) return;
        if (status >= 409)
            context.HttpContext.RequestServices.GetRequiredService<ILogger<ApiExceptionFilter>>()
                .LogWarning(context.Exception, "Request failed with status {Status}.", status);
        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = status,
            Detail = context.Exception.HasSafeMessage() ? text[context.Exception.Message].Value : null,
            Title = status switch
            {
                403 => "Forbidden", 404 => "Not found", 400 => "Invalid request",
                503 => "Busy, please retry", _ => "Conflict"
            }
        }) { StatusCode = status };
        context.ExceptionHandled = true;
    }

    // EF can wrap provider errors, so inspect the whole chain.
    private static int? DatabaseStatus(Exception exception)
    {
        for (Exception? e = exception; e is not null; e = e.InnerException)
        {
            // Scheduling lock timeout, deadlock victim and command timeout.
            if (e is SqlException { Number: 51000 or 1205 or -2 }) return 503;
            // Unique index and foreign key conflicts.
            if (e is SqlException { Number: 2601 or 2627 or 547 }) return 409;
        }
        if (exception is DbUpdateConcurrencyException) return 409;
        return exception is DbException or DbUpdateException ? 503 : null;
    }
}
