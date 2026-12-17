using CaptchaKit;
using CaptchaKit.AspNetCore;
using Microsoft.Extensions.DependencyInjection;

public class ChallengeTests
{
    private static ServiceProvider CreateProvider(bool proof = false)
    {
        var services = new ServiceCollection();
        services.AddCaptchaKit(o => o.RequireBrowserProof = proof);
        services.AddSingleton<ICaptchaGenerator, KnownGenerator>();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Concurrent_attempts_can_succeed_only_once()
    {
        using var provider = CreateProvider();
        var captcha = provider.GetRequiredService<ICaptchaKitService>();
        var challenge = await captcha.CreateAsync();
        var tasks = Enumerable.Range(0, 100).Select(_ => Task.Run(() => captcha.VerifyAsync(challenge.Id, "answer")));
        Assert.Equal(1, (await Task.WhenAll(tasks)).Count(success => success));
    }

    [Theory]
    [InlineData("")]
    [InlineData("wrong")]
    public async Task Invalid_attempt_consumes_challenge(string answer)
    {
        using var provider = CreateProvider();
        var captcha = provider.GetRequiredService<ICaptchaKitService>();
        var challenge = await captcha.CreateAsync();
        Assert.False(await captcha.VerifyAsync(challenge.Id, answer));
        Assert.False(await captcha.VerifyAsync(challenge.Id, "answer"));
    }

    [Fact]
    public async Task Browser_binding_mismatch_consumes_challenge()
    {
        using var provider = CreateProvider(true);
        var captcha = provider.GetRequiredService<ICaptchaKitService>();
        var context = new CaptchaRequestContext("one");
        var challenge = await captcha.CreateAsync(context);
        Assert.False(await captcha.VerifyAsync(challenge.Id, "answer", new CaptchaRequestContext("two")));
        Assert.False(await captcha.VerifyAsync(challenge.Id, "answer", context));
    }

    [Fact]
    public async Task Store_does_not_return_expired_entries()
    {
        using var store = new MemoryCaptchaChallengeStore();
        await store.StoreAsync("id", "value", DateTimeOffset.UtcNow.AddSeconds(-1));
        Assert.Null(await store.TakeAsync("id"));
    }

    [Fact]
    public void Rejects_invalid_configuration() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ServiceCollection().AddCaptchaKit(o => o.CodeLength = 3));

    private sealed class KnownGenerator : ICaptchaGenerator
    {
        public GeneratedCaptcha Generate(CaptchaGenerationRequest request) =>
            new(new CaptchaChallenge(request.Id, CaptchaChallengeType.TextImage, request.ExpiresAt), "answer");
    }
}
