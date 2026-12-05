using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace REAL_ESTATE_CLEAN.Infrastructure.Auth;

public sealed class MatchAccessExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not UnauthorizedAccessException)
            return;

        context.Result = new ObjectResult(new
        {
            message = "Bu islem icin yetkiniz bulunmuyor."
        })
        {
            StatusCode = 403
        };

        context.ExceptionHandled = true;
    }
}
