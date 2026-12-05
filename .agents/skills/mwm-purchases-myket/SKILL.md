---
name: mwm-purchases-myket
description: Use when using the Myket adapter for Unity in-app checkout, SKU pricing, restore, or consumable purchases.
---

# MWM Myket Billing

## How to use

Install MWM Purchases and this adapter. Select the Myket build preset or set `STORE_MYKET` for an ordinary Android build. Use the app's Myket public billing key. The adapter resolves Myket Billing Unity and supplies the Android build integration.

## Implementation

Call `MyketPaymentProvider.Create` once on the Unity main thread. Connect it, map stable game product IDs to actual Myket SKUs, and inject the provider into `PurchaseService`. Run `RestoreAsync` from the billing owner and disconnect at teardown. Use in-app products without subscription or offer-token flows.

## Best practices

Use one callback receiver. Treat missing SKU metadata as unavailable and disable checkout until the price lookup succeeds. On `MyketRestartRequiredException`, guide the player to restart, then restore and reconcile inventory. Reusing the timed-out session can leave callbacks ambiguous. Preserve Myket's ownership and reward token namespace when migrating.

## Verify

On a Myket Android build, check resolved Gradle dependencies, SKU prices, canceled checkout, restore, consumption, and recovery after an interrupted checkout.

For exact dependencies and supported versions, check the installed package's README and package.json and match them to the project's manifest and lockfile.
