using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BCrypt.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Server.Domain;
using Server.Infrastructure;

namespace Server.Features.Auth;

public static class AuthEndpoints
{
    public static RouteGroupBuilder UseAuthApi(this RouteGroupBuilder api, SymmetricSecurityKey signingKey, string issuer)
    {
        var group = api.MapGroup("/auth");
        group.MapPost("/register", Register);
        group.MapPost("/login", (LoginRequest req, AppDbContext db, HttpContext http) => Login(req, db, signingKey, issuer, http));
        group.MapGet("/me", [Authorize] async (ClaimsPrincipal user, AppDbContext db) =>
        {
            var idClaim = user.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (idClaim is null) return Results.Unauthorized();
            var id = Guid.Parse(idClaim);
            var me = await db.Users.Where(u => u.Id == id).Select(u => new { u.Id, u.Email }).FirstOrDefaultAsync();
            return me is null ? Results.NotFound() : Results.Ok(me);
        });
        group.MapPost("/refresh", (HttpContext ctx, AppDbContext db) => Refresh(ctx, db, signingKey, issuer));
        group.MapPost("/logout", (HttpContext ctx, AppDbContext db) => Logout(ctx, db));
        group.MapGet("/csrf", (HttpContext ctx) => IssueCsrfCookie(ctx));
        return api;
    }

    static async Task<IResult> Register(RegisterRequest req, AppDbContext db)
    {
        if (!MiniValidator.TryValidate(req, out var errors))
            return Results.ValidationProblem(errors);

        var exists = await db.Users.AnyAsync(u => u.Email == req.Email);
        if (exists) return Results.Problem(statusCode: 409, title: "Email already registered");

        var hash = BCrypt.Net.BCrypt.HashPassword(req.Password);
        var user = new User { Id = Guid.NewGuid(), Email = req.Email, PasswordHash = hash };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return Results.Created($"/api/v1/auth/me", new { user.Id, user.Email });
    }

    static async Task<IResult> Login(LoginRequest req, AppDbContext db, SymmetricSecurityKey signingKey, string issuer, HttpContext http)
    {
        if (!MiniValidator.TryValidate(req, out var errors))
            return Results.ValidationProblem(errors);

        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == req.Email);
        if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Results.Problem(statusCode: 401, title: "Invalid credentials");

        var access = JwtTokenHelper.CreateAccessToken(user, signingKey, issuer, TimeSpan.FromMinutes(20));
        var refreshToken = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
        var rt = new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = refreshToken,
            UserId = user.Id,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
            Device = http.Request.Headers.UserAgent.ToString(),
            Ip = http.Connection.RemoteIpAddress?.ToString()
        };
        db.RefreshTokens.Add(rt);
        await db.SaveChangesAsync();

        SetAuthCookies(http, access, refreshToken, rt.ExpiresAtUtc);
        return Results.Ok();
    }

    static IResult IssueCsrfCookie(HttpContext ctx)
    {
        var xsrf = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
        ctx.Response.Cookies.Append("XSRF-TOKEN", xsrf, new CookieOptions
        {
            HttpOnly = false,
            Secure = ctx.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });
        return Results.NoContent();
    }

    static void SetAuthCookies(HttpContext ctx, string accessToken, string refreshToken, DateTime refreshExpiresUtc)
    {
        var secure = ctx.Request.IsHttps;
        ctx.Response.Cookies.Append("access_token", accessToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddMinutes(20)
        });
        ctx.Response.Cookies.Append("refresh_token", refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = secure,
            SameSite = SameSiteMode.Strict,
            Path = "/api/v1/auth",
            Expires = new DateTimeOffset(refreshExpiresUtc)
        });
    }

    static void ClearAuthCookies(HttpContext ctx)
    {
        foreach (var name in new[] { "access_token", "refresh_token" })
        {
            ctx.Response.Cookies.Delete(name, new CookieOptions { Path = "/" });
            ctx.Response.Cookies.Delete(name, new CookieOptions { Path = "/api/v1/auth" });
        }
    }

    static async Task<IResult> Refresh(HttpContext ctx, AppDbContext db, SymmetricSecurityKey signingKey, string issuer)
    {
        if (!ctx.Request.Cookies.TryGetValue("refresh_token", out var token))
            return Results.Unauthorized();

        var now = DateTime.UtcNow;
        var rt = await db.RefreshTokens.Include(x => x.User).SingleOrDefaultAsync(x => x.Token == token);
        if (rt is null || rt.RevokedAtUtc != null || rt.ExpiresAtUtc <= now || rt.User is null)
        {
            ClearAuthCookies(ctx);
            return Results.Unauthorized();
        }

        rt.RevokedAtUtc = now;
        var newToken = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
        var newRt = new RefreshToken
        {
            Id = Guid.NewGuid(),
            Token = newToken,
            UserId = rt.UserId,
            ExpiresAtUtc = now.AddDays(7),
            Device = ctx.Request.Headers.UserAgent.ToString(),
            Ip = ctx.Connection.RemoteIpAddress?.ToString()
        };
        db.RefreshTokens.Add(newRt);
        await db.SaveChangesAsync();

        var newAccess = JwtTokenHelper.CreateAccessToken(rt.User, signingKey, issuer, TimeSpan.FromMinutes(20));
        SetAuthCookies(ctx, newAccess, newToken, newRt.ExpiresAtUtc);
        return Results.Ok();
    }

    static async Task<IResult> Logout(HttpContext ctx, AppDbContext db)
    {
        if (ctx.Request.Cookies.TryGetValue("refresh_token", out var token))
        {
            var rt = await db.RefreshTokens.SingleOrDefaultAsync(x => x.Token == token);
            if (rt is not null) { rt.RevokedAtUtc = DateTime.UtcNow; await db.SaveChangesAsync(); }
        }
        ClearAuthCookies(ctx);
        return Results.NoContent();
    }
}

file static class MiniValidator
{
    public static bool TryValidate<T>(T obj, out Dictionary<string, string[]> errors)
    {
        var ctx = new ValidationContext(obj!, null, null);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(obj!, ctx, results, true);
        errors = results
            .SelectMany(r => r.MemberNames.DefaultIfEmpty(string.Empty), (r, m) => new { r, m })
            .GroupBy(x => x.m ?? string.Empty)
            .ToDictionary(g => g.Key, g => g.Select(x => x.r.ErrorMessage ?? "Invalid").ToArray());
        return isValid;
    }
}
