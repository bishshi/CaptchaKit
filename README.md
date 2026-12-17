# CaptchaKit

CaptchaKit provides server-side CAPTCHA challenges for ASP.NET Core. `CaptchaKit.Core` contains contracts; `CaptchaKit.AspNetCore` includes text, arithmetic and selection images. Supported targets are .NET 10 and .NET 11.

```sh
dotnet add package CaptchaKit.AspNetCore --version 1.0.0
```

## Setup

```csharp
using CaptchaKit.AspNetCore;

builder.Services.AddCaptchaKit(options =>
{
    options.CodeLength = 5; // 4–8
    options.Lifetime = TimeSpan.FromMinutes(2); // 30 seconds–10 minutes
    options.CacheKeyPrefix = "myapp:captcha:";
});
```

By default the challenge store is in memory, is atomic within one process, and is lost on restart. For multiple instances configure a shared Redis server after `AddCaptchaKit`:

```csharp
builder.Services.AddCaptchaKitRedisStore(builder.Configuration.GetConnectionString("Redis")!);
```

Use a unique prefix per application. The Redis store uses an atomic read-and-delete script; the Redis account must permit GET, DEL, SET and script execution. Connection failures propagate to the caller. A cancellation after a command has been sent does not guarantee Redis did not execute it.

## Create and verify

```csharp
var challenge = await captcha.CreateAsync(cancellationToken: cancellationToken);
string? imageData = challenge.ImageBytes is not null && challenge.ContentType is not null
    ? $"data:{challenge.ContentType};base64,{Convert.ToBase64String(challenge.ImageBytes)}"
    : null;
// Return the challenge ID, type, prompt, choices and imageData as needed by the UI.

var valid = await captcha.VerifyAsync(request.CaptchaId, request.CaptchaCode,
    cancellationToken: cancellationToken);
```

An attempt with a nonempty challenge ID consumes the challenge, including an incorrect or empty answer. Store implementations must atomically consume an entry across all instances. Register a custom `ICaptchaChallengeStore` after `AddCaptchaKit` or before it; `ICaptchaGenerator` can also be replaced. Never return `GeneratedCaptcha.Answer` to the client.

Default prompts are Chinese. For localized applications, map `challenge.Type` to resources in the request's culture in the host. Alternatively `PromptProvider` can provide prompts when the application can resolve the current culture safely. Custom generators can provide their own prompt and optional image.

`RequireBrowserProof` binds creation and verification to the same opaque client value supplied through `CaptchaRequestContext`. It is not proof that the client is a human, and it must not be treated as authentication. CAPTCHA alone does not defeat determined automation: apply rate limits, account protection and appropriate risk controls.

For Linux deployment, install the appropriate SkiaSharp native assets and verify image generation on the target architecture and container image.

## Publishing

The GitHub Actions workflow `.github/workflows/publish-nuget.yml` runs when a version tag such as `v1.0.0` is pushed, or when manually triggered. For tag-triggered releases, the tag version must match the package version of both projects. The workflow tests and packs both projects, then uses NuGet.org trusted publishing to push Core followed by AspNetCore. Configure a NuGet trusted publishing policy for the GitHub repository and workflow file `publish-nuget.yml`, allowing new versions of both package IDs. Set the GitHub Actions secret `NUGET_USER` to the NuGet.org username that owns the packages (not its email address). No long-lived API key is required. Review the release version and validate deployment environments before triggering a release. The workflow skips package versions that already exist, allowing a failed second push to be retried; existing versions are not replaced.

## Continuous integration

The CI workflow runs on pushes and pull requests on Windows and Linux. It builds and tests both supported target frameworks and checks that both NuGet packages can be packed. It does not publish packages or replace Redis and Linux image-generation integration testing.
