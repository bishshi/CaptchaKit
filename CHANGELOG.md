# Changelog

## 1.0.0

- Support .NET 10 and .NET 11.
- Use atomic single-process or Redis challenge consumption; configure Redis explicitly for multi-instance deployments.
- Consume invalid attempts, including empty answers, and document store and localization contracts.
- Correct quick-start examples and document deployment requirements.

This release changes the default store from distributed cache to process-local memory. Applications using multiple instances must configure `AddCaptchaKitRedisStore` or supply their own atomic shared store.
