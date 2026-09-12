namespace CaptchaKit;

public sealed record CaptchaChallenge(
    string Id,
    string ContentType,
    byte[] ImageBytes,
    DateTimeOffset ExpiresAt);

public sealed record CaptchaGenerationRequest(
    string Id,
    DateTimeOffset ExpiresAt,
    int CodeLength);

public sealed record GeneratedCaptcha(
    CaptchaChallenge Challenge,
    string Answer);

public interface ICaptchaGenerator
{
    GeneratedCaptcha Generate(CaptchaGenerationRequest request);
}

public interface ICaptchaChallengeStore
{
    /// <summary>Stores an opaque verification value rather than the human-readable answer.</summary>
    Task StoreAsync(string id, string verificationValue, DateTimeOffset expiresAt, CancellationToken cancellationToken = default);
    Task<string?> TakeAsync(string id, CancellationToken cancellationToken = default);
}
