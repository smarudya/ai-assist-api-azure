using AiAssist.Api.Configuration;

namespace AiAssist.Api.Middleware;

/// <summary>
/// Rejects declared oversized bodies with 413 before model binding or any AI call happens.
/// Kestrel's MaxRequestBodySize still bounds chunked bodies that declare no Content-Length.
/// </summary>
public sealed class RequestBodyLimitMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, IProblemDetailsService problemDetails)
    {
        if (context.Request.ContentLength > AssistLimits.MaxRequestBodyBytes)
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            await problemDetails.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails =
                {
                    Status = StatusCodes.Status413PayloadTooLarge,
                    Title = "Request body too large",
                    Detail = $"Maximum request body is {AssistLimits.MaxRequestBodyBytes} bytes."
                }
            });
            return;
        }

        await next(context);
    }
}
