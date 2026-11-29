# com.mwm.purchases.myket

## Use in a game

Install Purchases 0.1.0 and use a Myket preset or `STORE_MYKET`. Call `MyketPaymentProvider.Create(publicKey)` once on the main thread, await `ConnectAsync`, inject it into `PurchaseService`, and disconnect during teardown. Pass the game's Myket SKUs and retain one persistent callback owner. See [README.md](README.md) and [package.json](package.json) for installation and dependencies.

## Current game implementations

Cobal has its own `MyketPaymentProvider` and selects the platform from `StoreChannel`. No Myket provider was found in Deck-Fleet's game scripts.

Source review of the Deck-Fleet checkout (Unity 6000.4.11f1) and the Cobal checkout (Unity 6000.0.25f1). Neither game lists this package in its UPM manifest or lockfile. Runtime behavior in those projects was not exercised.

## Functional gaps and adoption work

The adapter supports Myket in-app products without subscriptions or dynamic-price offers. After its callback timeout the provider rejects future operations with a restart message, so reconnecting the existing provider does not recover billing.

## Verify changes

Verify Android manifest/Gradle integration and test pricing, purchase, cancellation, restore, consume and timeout on a Myket build.
