using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Server.Domain;
using Server.Infrastructure;
using ZiggyCreatures.Caching.Fusion;

namespace Server.Features.Todos;

public static class TodoEndpoints
{
    public static RouteGroupBuilder MapTodosApi(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/todos")
                       .RequireAuthorization()
                       .CacheOutput("AuthGetCache");

        group.MapGet("/", GetAll);
        group.MapPost("/", Create);
        group.MapPut("/{id:guid}", Update);
        group.MapDelete("/{id:guid}", Delete);

        return api;
    }

    static async Task<IResult> GetAll(AppDbContext db, HttpContext ctx, IFusionCache cache)
    {
        var userId = GetUserId(ctx);
        var key = $"todos:{userId}";

        var items = await cache.GetOrSetAsync(key, async _ =>
            await db.Todos.Where(t => t.UserId == userId)
                          .OrderByDescending(t => t.CreatedAtUtc)
                          .ToListAsync());

        var last = items.Count == 0 ? DateTime.MinValue : items.Max(t => t.UpdatedAtUtc);
        var etag = $"W/\"{userId}-{last.Ticks}-{items.Count}\"";
        ctx.Response.Headers.ETag = etag;

        return TypedResults.Ok(items);
    }

    static async Task<IResult> Create(TodoCreateRequest req, AppDbContext db, HttpContext ctx)
    {
        if (!MiniValidator.TryValidate(req, out var errors)) return Results.ValidationProblem(errors);
        var userId = GetUserId(ctx);
        var todo = new TodoItem { Id = Guid.NewGuid(), Title = req.Title, UserId = userId };
        db.Todos.Add(todo);
        await db.SaveChangesAsync();
        await InvalidateCaches(ctx);
        return Results.Created($"/api/v1/todos/{todo.Id}", todo);
    }

    static async Task<IResult> Update(Guid id, TodoUpdateRequest req, AppDbContext db, HttpContext ctx)
    {
        if (!MiniValidator.TryValidate(req, out var errors)) return Results.ValidationProblem(errors);
        var userId = GetUserId(ctx);
        var todo = await db.Todos.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
        if (todo is null) return Results.NotFound();
        todo.Title = req.Title;
        todo.IsDone = req.IsDone;
        todo.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await InvalidateCaches(ctx);
        return Results.NoContent();
    }

    static async Task<IResult> Delete(Guid id, AppDbContext db, HttpContext ctx)
    {
        var userId = GetUserId(ctx);
        var todo = await db.Todos.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);
        if (todo is null) return Results.NotFound();
        db.Todos.Remove(todo);
        await db.SaveChangesAsync();
        await InvalidateCaches(ctx);
        return Results.NoContent();
    }

    static Guid GetUserId(HttpContext ctx)
    {
        var sub = ctx.User.FindFirst("uid")?.Value ?? throw new UnauthorizedAccessException();
        return Guid.Parse(sub);
    }

    static async Task InvalidateCaches(HttpContext ctx)
    {
        var userId = GetUserId(ctx);
        var fusion = ctx.RequestServices.GetRequiredService<IFusionCache>();
        await fusion.RemoveAsync($"todos:{userId}");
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
