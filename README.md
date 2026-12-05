# MWM Myket Billing

Install alongside MWM Purchases. Call `MyketPaymentProvider.Create(billingPublicKey)` from `Mwm.Purchases.Myket` once on the Unity main thread. Connect the provider and inject it into `PurchaseService`. Disconnect it when billing shuts down.

```csharp
IPaymentProvider provider = MyketPaymentProvider.Create(billingPublicKey);
if (await provider.ConnectAsync(cancellationToken))
{
    var purchases = new PurchaseService(provider, gameFulfillment, products);
    RestoreResult restored = await purchases.RestoreAsync(cancellationToken);
    // Apply restored.OwnedProducts to the game's permanent entitlements.
}
```

The package resolves `ir.myket:billing-unity:2.2` from Myket Maven and supplies the Android manifest placeholders and shrinker rules. Use an MWM Myket preset or set the `STORE_MYKET` Android scripting symbol for an ordinary Android build. Billing Unity 2.2 supports in-app products. Configure the game's Myket SKU mapping through `StoreProduct`.

The Android Gradle setup adds the Aliyun Google Maven mirror alongside Google's repository. It preserves existing project repository settings.

## Adoption guide

Use a single Myket callback receiver. If checkout raises `MyketRestartRequiredException`, restart and restore inventory before trying again.

See the [package skill](.agents/skills/mwm-purchases-myket/SKILL.md) for implementation, migration, and verification guidance.
