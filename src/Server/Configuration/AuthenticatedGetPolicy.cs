using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Primitives;

public sealed class AuthenticatedGetPolicy : IOutputCachePolicy
{
    public static readonly AuthenticatedGetPolicy Instance = new();

    public ValueTask CacheRequestAsync(OutputCacheContext ctx, CancellationToken _)
    {
        var req = ctx.HttpContext.Request;
        var allow = HttpMethods.IsGet(req.Method) || HttpMethods.IsHead(req.Method);

        ctx.EnableOutputCaching = true;
        ctx.AllowCacheLookup = allow;
        ctx.AllowCacheStorage = allow;
        ctx.AllowLocking = true;

        var uid = ctx.HttpContext.User?.FindFirst("uid")?.Value
               ?? ctx.HttpContext.User?.FindFirst("sub")?.Value
               ?? "anon";
        ctx.CacheVaryByRules.VaryByValues["uid"] = uid;

        return ValueTask.CompletedTask;
    }

    public ValueTask ServeFromCacheAsync(OutputCacheContext _, CancellationToken __) => ValueTask.CompletedTask;

    public ValueTask ServeResponseAsync(OutputCacheContext ctx, CancellationToken _)
    {
        if (ctx.HttpContext.Response.StatusCode != StatusCodes.Status200OK ||
            !StringValues.IsNullOrEmpty(ctx.HttpContext.Response.Headers.SetCookie))
        {
            ctx.AllowCacheStorage = false;
        }
        return ValueTask.CompletedTask;
    }
}
