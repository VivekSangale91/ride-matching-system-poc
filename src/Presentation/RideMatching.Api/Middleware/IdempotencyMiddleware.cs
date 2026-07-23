using System.Text;
using System.Text.Json;
using RideMatching.Application.Common.Interfaces;

namespace RideMatching.Api.Middleware;

public class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;
    private const string IdempotencyHeaderName = "X-Idempotency-Key";

    public IdempotencyMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IIdempotencyService idempotencyService)
    {
        if (!HttpMethods.IsPost(context.Request.Method) && !HttpMethods.IsPatch(context.Request.Method))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(IdempotencyHeaderName, out var keyValues) ||
            string.IsNullOrWhiteSpace(keyValues.FirstOrDefault()))
        {
            await _next(context);
            return;
        }

        var idempotencyKey = keyValues.First()!.Trim();

        if (await idempotencyService.HasBeenProcessedAsync(idempotencyKey, context.RequestAborted))
        {
            var cachedJson = await idempotencyService.GetCachedResponseAsync<string>(idempotencyKey, context.RequestAborted);
            if (!string.IsNullOrEmpty(cachedJson))
            {
                context.Response.StatusCode = StatusCodes.Status200OK;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(cachedJson);
                return;
            }
        }

        var originalResponseBodyStream = context.Response.Body;
        using var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        try
        {
            await _next(context);

            if (context.Response.StatusCode >= 200 && context.Response.StatusCode < 300)
            {
                responseBodyStream.Seek(0, SeekOrigin.Begin);
                using var reader = new StreamReader(responseBodyStream, Encoding.UTF8, leaveOpen: true);
                var responseBodyText = await reader.ReadToEndAsync();

                if (!string.IsNullOrWhiteSpace(responseBodyText))
                {
                    await idempotencyService.MarkAsProcessedAsync(idempotencyKey, responseBodyText, context.RequestAborted);
                }
            }

            responseBodyStream.Seek(0, SeekOrigin.Begin);
            await responseBodyStream.CopyToAsync(originalResponseBodyStream);
        }
        finally
        {
            context.Response.Body = originalResponseBodyStream;
        }
    }
}
