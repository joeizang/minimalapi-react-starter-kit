namespace Server.Domain;

public class RefreshToken
{
    public Guid Id { get; set; }
    public required string Token { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public string? Device { get; set; }
    public string? Ip { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
