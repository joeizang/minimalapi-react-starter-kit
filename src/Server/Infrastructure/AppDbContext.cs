using Microsoft.EntityFrameworkCore;
using Server.Domain;

namespace Server.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<TodoItem> Todos => Set<TodoItem>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(b =>
        {
            b.HasIndex(u => u.Email).IsUnique();
            b.Property(u => u.Email).IsRequired().HasMaxLength(256);
            b.Property(u => u.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<TodoItem>(b =>
        {
            b.Property(t => t.Title).IsRequired().HasMaxLength(200);
            b.Property(t => t.UpdatedAtUtc).IsRequired();
            b.HasOne(t => t.User).WithMany(u => u.Todos).HasForeignKey(t => t.UserId);
        });

        modelBuilder.Entity<RefreshToken>(b =>
        {
            b.HasIndex(x => x.Token).IsUnique();
            b.Property(x => x.Token).IsRequired().HasMaxLength(200);
            b.Property(x => x.ExpiresAtUtc).IsRequired();
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });
    }
}
