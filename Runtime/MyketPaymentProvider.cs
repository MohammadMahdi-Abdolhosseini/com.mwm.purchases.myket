using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Scripting;

namespace Mwm.Purchases.Myket
{
    public sealed class MyketRestartRequiredException : TimeoutException
    {
        internal MyketRestartRequiredException()
            : base("Myket stopped responding. Restart the game and restore purchases.") { }
    }

    [Preserve]
    public sealed partial class MyketPaymentProvider : MonoBehaviour, IPaymentProvider
    {
        private readonly SemaphoreSlim operations = new(1);
        private AndroidJavaObject plugin;
        private string publicKey;
        private string pendingCallback;
        private TaskCompletionSource<string> pending;
        private bool timedOut;

        public bool IsConnected { get; private set; }
        public string StoreId => "myket";
        public bool SupportsDynamicPricing => false;

        public static MyketPaymentProvider Create(string publicKey)
        {
            if (string.IsNullOrWhiteSpace(publicKey))
                throw new ArgumentException("A Myket billing public key is required.", nameof(publicKey));
            if (GameObject.Find("MyketPlugin.IABEventManager") != null)
                throw new InvalidOperationException("A Myket billing receiver already exists.");
            var receiver = new GameObject("MyketPlugin.IABEventManager");
            DontDestroyOnLoad(receiver);
            var provider = receiver.AddComponent<MyketPaymentProvider>();
            provider.publicKey = publicKey.Trim();
            return provider;
        }

        public Task<bool> ConnectAsync(CancellationToken cancellationToken) => Run(async () =>
        {
            if (IsConnected)
                return true;
            if (Application.platform != RuntimePlatform.Android)
                return false;
            using var bridge = new AndroidJavaClass("ir.myket.billingclient.MyketIABPlugin");
            plugin ??= bridge.CallStatic<AndroidJavaObject>("instance");
            await Request("billing", () => plugin.Call("init", publicKey), cancellationToken);
            return IsConnected = true;
        }, cancellationToken);

        public void Disconnect()
        {
            IsConnected = false;
            if (pending != null)
            {
                timedOut = true;
                pending.TrySetException(new InvalidOperationException("Myket disconnected."));
            }
            using var previous = plugin;
            plugin = null;
            previous?.Call("unbindService");
        }

        private void OnDestroy() => Disconnect();

        public Task<IReadOnlyList<StorePrice>> GetPricesAsync(IReadOnlyList<string> skus, ProductKind kind,
            CancellationToken cancellationToken) => Run<IReadOnlyList<StorePrice>>(async () =>
        {
            EnsureConnected();
            var rows = await QueryPrices(skus.ToArray(), cancellationToken);
            string type = kind == ProductKind.Subscription ? "subs" : "inapp";
            return rows.Where(row => (string)row["type"] == type)
                .Select(row => new StorePrice((string)row["productId"], (string)row["price"])).ToArray();
        }, cancellationToken);

        public Task<IReadOnlyList<StoreTransaction>> GetPurchasesAsync(CancellationToken cancellationToken) =>
            Run<IReadOnlyList<StoreTransaction>>(async () =>
            {
                EnsureConnected();
                return (await QueryPurchases(cancellationToken)).Select(ReadPurchase)
                    .Where(item => item.Status == StorePurchaseStatus.Purchased).ToArray();
            }, cancellationToken);

        public async Task<StoreTransaction> PurchaseAsync(string sku, ProductKind kind, string payload, string offerToken,
            CancellationToken cancellationToken)
        {
            try
            {
                return await Run(async () =>
                {
                    EnsureConnected();
                    if (!string.IsNullOrEmpty(offerToken) || kind == ProductKind.Subscription)
                        throw new InvalidOperationException("Myket Billing Unity 2.2 supports in-app products without offer tokens.");
                    var rows = await QueryPrices(new[] { sku }, cancellationToken);
                    if (!rows.Any(row => (string)row["productId"] == sku && (string)row["type"] == "inapp"))
                        return new StoreTransaction(sku, null, null, StorePurchaseStatus.Failed);
                    string json = await Request("purchase",
                        () => plugin.Call("purchaseProduct", sku, payload ?? ""), cancellationToken, 180);
                    return ReadPurchase(JObject.Parse(json));
                }, cancellationToken);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return new StoreTransaction(sku, null, null, StorePurchaseStatus.Canceled);
            }
        }

        public Task<bool> ConsumeAsync(string token, CancellationToken cancellationToken) => Run(async () =>
        {
            EnsureConnected();
            foreach (JToken receipt in await QueryPurchases(cancellationToken))
            {
                StoreTransaction transaction = ReadPurchase(receipt);
                if (transaction.Status != StorePurchaseStatus.Purchased || transaction.Token != token)
                    continue;
                using var purchase = new AndroidJavaObject("ir.myket.billingclient.util.Purchase",
                    (string)receipt["itemType"], (string)receipt["originalJson"], (string)receipt["signature"]);
                string result = await Request("consume",
                    () => plugin.Call("consumeProduct", transaction.Sku, purchase), cancellationToken);
                var resultReceipt = JObject.Parse(result);
                var item = JObject.Parse((string)resultReceipt["originalJson"]);
                return ((string)item["token"] ?? (string)item["purchaseToken"]) == token;
            }
            return false;
        }, cancellationToken);

        private async Task<JArray> QueryPrices(string[] skus, CancellationToken cancellationToken) =>
            JArray.Parse(await Request("sku",
                () => plugin.Call("querySkuDetails", new object[] { skus }), cancellationToken));

        private async Task<JArray> QueryPurchases(CancellationToken cancellationToken) =>
            JArray.Parse(await Request("inventory", () => plugin.Call("queryPurchases"), cancellationToken));

        private StoreTransaction ReadPurchase(JToken receipt)
        {
            string original = (string)receipt["originalJson"];
            if (string.IsNullOrEmpty(original))
                return new StoreTransaction(null, null, null, StorePurchaseStatus.Failed);
            var item = JObject.Parse(original);
            string token = (string)item["token"] ?? (string)item["purchaseToken"];
            string signature = (string)receipt["signature"];
            bool verified = (int?)item["purchaseState"] == 0 &&
                (string)item["packageName"] == Application.identifier &&
                !string.IsNullOrEmpty(token) && !string.IsNullOrEmpty(signature);
            if (verified)
            {
                using var security = new AndroidJavaClass("ir.myket.billingclient.util.Security");
                verified = security.CallStatic<bool>("verifyPurchase", publicKey, original, signature);
            }
            return new StoreTransaction((string)item["productId"], token, (string)item["orderId"],
                verified ? StorePurchaseStatus.Purchased : StorePurchaseStatus.Failed, original, signature);
        }

        private async Task<T> Run<T>(Func<Task<T>> operation, CancellationToken cancellationToken)
        {
            await operations.WaitAsync(cancellationToken);
            try
            {
                if (timedOut)
                    throw new MyketRestartRequiredException();
                return await operation();
            }
            finally
            {
                operations.Release();
            }
        }

        private void EnsureConnected()
        {
            if (!IsConnected)
                throw new InvalidOperationException("Connect to Myket before using billing.");
        }
    }
}
