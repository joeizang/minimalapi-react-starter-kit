public static class CsrfExtensions
{
    public static IApplicationBuilder UseSpaCsrfProtection(this IApplicationBuilder app)
    {
        return app.Use(async (ctx, next) =>
        {
            if (HttpMethods.IsPost(ctx.Request.Method) ||
                HttpMethods.IsPut(ctx.Request.Method) ||
                HttpMethods.IsDelete(ctx.Request.Method) ||
                HttpMethods.IsPatch(ctx.Request.Method))
            {
                if (ctx.Request.Cookies.ContainsKey("access_token"))
                {
                    var cookie = ctx.Request.Cookies["XSRF-TOKEN"];
                    ctx.Request.Headers.TryGetValue("X-CSRF-TOKEN", out var header);
                    if (string.IsNullOrEmpty(cookie) || header.Count == 0 || header[0] != cookie)
                    {
                        ctx.Response.StatusCode = StatusCodes.Status400BadRequest;
                        await ctx.Response.WriteAsync("CSRF validation failed");
                        return;
                    }
                }
            }
            await next();
        });
    }
}
