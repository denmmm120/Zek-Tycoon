using System;
using System.Collections.Generic;
using UnityEngine;
#if ZEK_IAP
using UnityEngine.Purchasing;
#endif

/// <summary>
/// Покупки за справжні гроші через Unity IAP (Google Play Billing).
///  - Під час запуску підключається до магазину, отримує ціни товарів із ShopConfig і відновлює куплені скіни.
///  - Нагорода видається, коли магазин повідомляє про оплату, після чого покупка підтверджується.
/// У редакторі працює тестовий магазин Unity (без справжньої оплати).
/// </summary>
public static class Store
{
    private static bool initialized;

#pragma warning disable 0414, 0067 // без пакета IAP ці поля не використовуються
    public static event Action Changed;
    private static Action<bool> pendingCallback;
    private static string pendingProductId;
#pragma warning restore 0414, 0067

    public static bool IsReady { get; private set; }

    public static async void Initialize()
    {
        if (initialized) return;
        initialized = true;
#if ZEK_IAP
        try
        {
            await UgsServices.InitializeAsync();

            controller = UnityIAPServices.StoreController();
            controller.OnProductsFetched += OnProductsFetched;
            controller.OnProductsFetchFailed += _ => { };
            controller.OnPurchasePending += OnPurchasePending;
            controller.OnPurchaseFailed += OnPurchaseFailed;
            controller.OnPurchasesFetched += OnPurchasesFetched;
            controller.OnStoreDisconnected += _ => { IsReady = false; Changed?.Invoke(); };
            controller.OnStoreConnected += () => Changed?.Invoke();
            controller.OnPurchasesFetchFailed += _ => { };          // відновлення не вдалося — спробуємо при наступному запуску
            controller.OnPurchaseDeferred += OnPurchaseDeferred;

            await controller.Connect();

            var definitions = new List<ProductDefinition>();
            foreach (ShopProduct product in ShopConfig.Default.products)
            {
                if (product == null || string.IsNullOrEmpty(product.id)) continue;
                ProductType type = product.IsPermanent ? ProductType.NonConsumable : ProductType.Consumable;
                definitions.Add(new ProductDefinition(product.id, type));
            }
            controller.FetchProducts(definitions);
        }
        catch (Exception)
        {
            IsReady = false;
        }
#else
        await System.Threading.Tasks.Task.CompletedTask;
#endif
    }

    /// <summary>Ціна товару з магазину (у валюті гравця) або запасна з ShopConfig.</summary>
    public static string GetPrice(ShopProduct product)
    {
        if (product == null) return string.Empty;
#if ZEK_IAP
        Product storeProduct = controller != null ? controller.GetProductById(product.id) : null;
        if (storeProduct != null && storeProduct.metadata != null && !string.IsNullOrEmpty(storeProduct.metadata.localizedPriceString))
            return storeProduct.metadata.localizedPriceString;
#endif
        return product.fallbackPrice;
    }

    /// <summary>Купити товар. done(true) — оплата пройшла і нагороду видано.</summary>
    public static void Buy(ShopProduct product, Action<bool> done)
    {
#if UNITY_EDITOR
        // У редакторі не звертаємось до тестового магазину Unity IAP: його вікно «Buy / Cancel» не працює з новою
        // системою введення (кнопки не натискаються, вікно не закривається, а дотики проходять крізь нього).
        // Покупка в редакторі одразу вважається успішною — так зручно перевіряти нагороди. На телефоні — справжній Google Play.
        if (product == null)
        {
            done?.Invoke(false);
            return;
        }
        string message = ShopRewards.Grant(product.id, "editor-" + Guid.NewGuid().ToString("N"));
        if (!string.IsNullOrEmpty(message)) MetaUI.Toast(message);
        Debug.Log($"[Store] Тестова покупка в редакторі: {product.id}");
        Changed?.Invoke();
        done?.Invoke(true);
#elif ZEK_IAP
        Product storeProduct = controller != null && product != null ? controller.GetProductById(product.id) : null;
        if (!IsReady || storeProduct == null || !storeProduct.availableToPurchase || pendingCallback != null)
        {
            MetaUI.Toast(LocalizationManager.Get("toast_store_unavailable"));
            done?.Invoke(false);
            return;
        }

        pendingCallback = done;
        pendingProductId = product.id;
        controller.PurchaseProduct(storeProduct);
#else
        MetaUI.Toast(LocalizationManager.Get("toast_store_unavailable"));
        done?.Invoke(false);
#endif
    }

    /// <summary>Відновити покупки «назавжди» (наприклад, після перевстановлення).</summary>
    public static void RestorePurchases()
    {
#if ZEK_IAP
        if (controller == null || !IsReady)
        {
            MetaUI.Toast(LocalizationManager.Get("toast_store_unavailable"));
            return;
        }
        controller.FetchPurchases();
        MetaUI.Toast(LocalizationManager.Get("toast_restore_started"));
#else
        MetaUI.Toast(LocalizationManager.Get("toast_store_unavailable"));
#endif
    }

#if ZEK_IAP
    private static StoreController controller;

    private static void OnProductsFetched(List<Product> products)
    {
        IsReady = true;
        Changed?.Invoke();
        controller.FetchPurchases(); // куплені раніше скіни повертаються самі
    }

    // Оплата пройшла: видаємо нагороду і підтверджуємо покупку в магазині
    private static void OnPurchasePending(PendingOrder order)
    {
        string message = null;
        string productId = null;
        foreach (CartItem item in order.CartOrdered.Items())
        {
            productId = item.Product?.definition?.id;
            string granted = ShopRewards.Grant(productId, order.Info?.TransactionID);
            if (!string.IsNullOrEmpty(granted)) message = granted;
        }

        controller.ConfirmPurchase(order);
        if (!string.IsNullOrEmpty(message)) MetaUI.Toast(message);
        Feedback.Vibrate(40);

        Finish(productId, true);
    }

    // Оплата відкладена (наприклад, готівкою в терміналі або чекає дозволу батьків): нагорода прийде,
    // коли магазин підтвердить оплату (OnPurchasePending), а зараз просто відпускаємо кнопку покупки
    private static void OnPurchaseDeferred(DeferredOrder order)
    {
        MetaUI.Toast(LocalizationManager.Get("toast_purchase_deferred"));
        Finish(pendingProductId, false);
    }

    private static void OnPurchaseFailed(FailedOrder order)
    {
        if (order.FailureReason != PurchaseFailureReason.UserCancelled)
            MetaUI.Toast(LocalizationManager.Get("toast_purchase_failed"));
        Finish(pendingProductId, false);
    }

    // Уже оплачені покупки: скіни повертаються гравцю (наприклад, після перевстановлення)
    private static void OnPurchasesFetched(Orders orders)
    {
        bool restoredAny = false;
        foreach (ConfirmedOrder order in orders.ConfirmedOrders)
        {
            foreach (CartItem item in order.CartOrdered.Items())
            {
                // Повертаються покупки «назавжди»: скіни, «Без реклами», «Дохід x2», стартовий набір
                ShopProduct product = ShopConfig.Default.GetProduct(item.Product?.definition?.id);
                if (product == null || !product.IsPermanent) continue;
                if (product.kind == ShopProductKind.Skin ? ZekSkins.IsOwned(product.skinId) : Monetization.Owns(product.id)) continue;
                if (ShopRewards.Grant(product.id, order.Info?.TransactionID, true) != null) restoredAny = true;
            }
        }

        // Незавершені покупки (оплачено, але не підтверджено) — видаємо зараз
        foreach (PendingOrder pending in orders.PendingOrders) OnPurchasePending(pending);

        if (restoredAny) MetaUI.Toast(LocalizationManager.Get("toast_purchases_restored"));
        Changed?.Invoke();
    }

    private static void Finish(string productId, bool success)
    {
        Action<bool> callback = pendingCallback;
        if (callback != null && (productId == null || productId == pendingProductId))
        {
            pendingCallback = null;
            pendingProductId = null;
            callback(success);
        }
        Changed?.Invoke();
    }
#endif
}
