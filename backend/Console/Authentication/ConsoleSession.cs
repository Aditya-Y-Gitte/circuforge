namespace backend.ConsoleApp.Authentication;

/// <summary>Holds the authenticated CLI session without persisting secrets.</summary>
public sealed class ConsoleSession
{
    public string AccessToken { get; private set; } = string.Empty;
    public string RefreshToken { get; private set; } = string.Empty;
    public DateTime AccessTokenExpiresAt { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? IndustryId { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;
    public bool IsAuthenticated => UserId != Guid.Empty;

    public void Start(
        string accessToken,
        string refreshToken,
        int expiresInSeconds,
        Guid userId,
        Guid? industryId,
        string fullName,
        string email,
        string role)
    {
        AccessToken = accessToken;
        RefreshToken = refreshToken;
        AccessTokenExpiresAt = DateTime.UtcNow.AddSeconds(expiresInSeconds);
        UserId = userId;
        IndustryId = industryId;
        FullName = fullName;
        Email = email;
        Role = role;
    }

    public void Clear()
    {
        AccessToken = string.Empty;
        RefreshToken = string.Empty;
        AccessTokenExpiresAt = default;
        UserId = Guid.Empty;
        IndustryId = null;
        FullName = string.Empty;
        Email = string.Empty;
        Role = string.Empty;
    }
}
