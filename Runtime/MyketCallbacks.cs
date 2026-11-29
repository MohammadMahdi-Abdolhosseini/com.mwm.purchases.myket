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
    public sealed partial class MyketPaymentProvider
    {
        private async Task<string> Request(string callback, Action start, CancellationToken cancellationToken, int timeoutSeconds = 30)
        {
            pendingCallback = callback;
            pending = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            try
            {
                start();
                if (await Task.WhenAny(pending.Task, Task.Delay(TimeSpan.FromSeconds(timeoutSeconds), timeout.Token))
                    != pending.Task)
                {
                    // SDK callbacks carry no request ID. Do not start another operation after a timeout.
                    timedOut = true;
                    IsConnected = false;
                    cancellationToken.ThrowIfCancellationRequested();
                    throw new TimeoutException("Myket billing did not respond.");
                }

                return await pending.Task;
            }
            finally
            {
                timeout.Cancel();
                pending = null;
                pendingCallback = null;
            }
        }

        private void Complete(string callback, string value, bool failed = false)
        {
            if (pendingCallback != callback || pending == null)
                return;
            if (!failed)
                pending.TrySetResult(value);
            else if (callback == "purchase" && value.IndexOf("cancel", StringComparison.OrdinalIgnoreCase) >= 0)
                pending.TrySetCanceled();
            else
                pending.TrySetException(new InvalidOperationException(value));
        }

        [Preserve] public void billingSupported(string value) => Complete("billing", value);
        [Preserve] public void billingNotSupported(string value) => Complete("billing", value, true);
        [Preserve] public void querySkuDetailsSucceeded(string value) => Complete("sku", value);
        [Preserve] public void querySkuDetailsFailed(string value) => Complete("sku", value, true);
        [Preserve] public void queryPurchasesSucceeded(string value) => Complete("inventory", value);
        [Preserve] public void queryPurchasesFailed(string value) => Complete("inventory", value, true);
        [Preserve] public void purchaseSucceeded(string value) => Complete("purchase", value);
        [Preserve] public void purchaseFailed(string value) => Complete("purchase", value, true);
        [Preserve] public void consumePurchaseSucceeded(string value) => Complete("consume", value);
        [Preserve] public void consumePurchaseFailed(string value) => Complete("consume", value, true);
    }
}
