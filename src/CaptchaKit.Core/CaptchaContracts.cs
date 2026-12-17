namespace CaptchaKit;

public enum CaptchaChallengeType
{
    TextImage,
    MathImage,
    Selection,
    OneClick
}

public sealed record CaptchaChoice(string Id, string Label);

public sealed record CaptchaChallenge(
    string Id,
    CaptchaChallengeType Type,
    DateTimeOffset ExpiresAt,
    string? Prompt = null,
    IReadOnlyList<CaptchaChoice>? Choices = null,
    string? ContentType = null,
    byte[]? ImageBytes = null);

public sealed record CaptchaGenerationRequest(
    string Id,
    DateTimeOffset ExpiresAt,
    int CodeLength);

public sealed record GeneratedCaptcha(
    CaptchaChallenge Challenge,
    string Answer);

/// <summary>Opaque, client-generated browser evidence for binding a challenge to its requester.</summary>
public sealed record CaptchaRequestContext(string? BrowserProof = null);

public interface ICaptchaGenerator
{
    GeneratedCaptcha Generate(CaptchaGenerationRequest request);
}

public interface ICaptchaChallengeStore
{
    /// <summary>Stores an opaque verification value rather than the human-readable answer.</summary>
    Task StoreAsync(string id, string verificationValue, DateTimeOffset expiresAt, CancellationToken cancellationToken = default);
    /// <summary>Atomically retrieves and consumes a challenge, including across instances sharing the store.</summary>
    Task<string?> TakeAsync(string id, CancellationToken cancellationToken = default);
}
