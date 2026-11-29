---
name: mwm-purchases-myket
description: Use when using the com.mwm.purchases.myket adapter for Unity Myket billing, in-app purchases, or restore.
---

# MWM purchases myket

## Implementations

Install the Purchases dependency. Use a Myket preset or `STORE_MYKET`, create one `MyketPaymentProvider` on the main thread, connect, and inject it into `PurchaseService`. Disconnect during teardown.

## Best practices

Preserve the game-owned SKU and ownership namespace mapping. The reviewed adapter covers in-app products without subscriptions or offer tokens. Preserve the callback isolation after a timeout because callbacks lack a request ID.

## Verify the integration

Verify the manifest and Gradle settings and test timeout, restore, and consume on a Myket device.

## Use cases

Restore a nonconsumable from Myket inventory. Show recovery instructions after a restart-required callback failure.

For complete setup and dependency details, read README.md and package.json from the installed package or its matching Git tag. Check the project manifest and lockfile for the revision actually in use.
