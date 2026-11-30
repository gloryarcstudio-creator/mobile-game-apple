// Purchases through Unity IAP 5 (Google Play Billing 7+ and StoreKit 2).
// Compiled with PIPHOP_UNITY_IAP (Assets/csc.rsp); needs the package com.unity.purchasing 5.x.
// Product ids are Catalog.Products; the same ids must exist in Google Play Console and App Store Connect.
#if PIPHOP_UNITY_IAP
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using PipHop.Core;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;

namespace PipHop
{
    public sealed class UnityIapStore : StoreService
    {
        private StoreController store;
        private readonly List<ProductDefinition> definitions = new List<ProductDefinition>();
        private bool starting, servicesTried, productsReady;
        private string lastError = "";

        public UnityIapStore(GameApp app) : base(app)
        {
            foreach (string id in Catalog.Products)
                definitions.Add(new ProductDefinition(id, Catalog.LeavesFor(id) > 0 ? ProductType.Consumable : ProductType.NonConsumable));
            Start();
        }

        public override string Status
        {
            get { return "iap " + (productsReady ? "ready" : starting ? "connecting" : "offline") + (lastError.Length > 0 ? " | " + lastError : ""); }
        }

        private void Fail(string where, string message)
        {
            lastError = where + ": " + message;
            Debug.LogWarning("PipHop IAP " + lastError);
        }

        private async void Start()
        {
            if (starting || productsReady) return;
            starting = true;
            if (!servicesTried)
            {
                servicesTried = true;
                try { await UnityServices.InitializeAsync(); }
                catch (Exception e) { Debug.LogWarning("PipHop: Unity Services did not start. " + e.Message); }
            }
            if (store == null)
            {
                store = UnityIAPServices.StoreController();
                store.OnStoreConnected += () => store.FetchProducts(definitions);
                store.OnStoreDisconnected += description => { starting = false; Fail("disconnected", description.message); };
                store.OnProductsFetched += products =>
                {
                    starting = false;
                    productsReady = true;
                    lastError = "";
                    App.Invalidate();
                    store.FetchPurchases();
                };
                store.OnProductsFetchFailed += failed => { starting = false; Fail("products", failed.FailureReason); };
                store.OnPurchasesFetched += OnPurchasesFetched;
                store.OnPurchasesFetchFailed += failure => Fail("purchases", failure.message);
                store.OnPurchasePending += OnPurchasePending;
                store.OnPurchaseConfirmed += order =>
                {
                    FailedOrder failed = order as FailedOrder;
                    if (failed != null) Fail("confirm", IdOf(order) + " " + failed.FailureReason + " " + failed.Details);
                };
                store.OnPurchaseFailed += order =>
                {
                    if (order.FailureReason != PurchaseFailureReason.UserCancelled)
                    {
                        Fail("purchase", IdOf(order) + " " + order.FailureReason + " " + order.Details);
                        App.Dialogs.Toast(App.L.T("Покупка не завершена. Попробуй ещё раз позже."));
                    }
                    App.Invalidate();
                };
                // "Ask to buy" and slow payment methods: the product arrives later through OnPurchasePending.
                store.OnPurchaseDeferred += order => { App.Dialogs.Toast(App.L.T("Покупка ожидает подтверждения")); App.Invalidate(); };
            }
            try { await store.Connect(); }
            catch (Exception e)
            {
                starting = false;
                Fail("connect", e.Message);
            }
        }

        private Product Find(string productId)
        {
            return productsReady && store != null ? store.GetProductById(productId) : null;
        }

        public override string Price(string productId)
        {
            Product product = Find(productId);
            if (product == null || !product.availableToPurchase) return App.L.T("Загрузить цену");
            string price = product.metadata.localizedPriceString;
            return string.IsNullOrEmpty(price) ? App.L.T("Нет цены") : price;
        }

        public override void Buy(string productId)
        {
            Product product = Find(productId);
            if (product == null || !product.availableToPurchase)
            {
                App.Dialogs.Toast(App.L.T("Магазин не вернул товар. Повторяем загрузку."));
                if (productsReady) store.FetchProducts(definitions); else Start();
                return;
            }
            store.PurchaseProduct(product);
        }

        /// <summary>
        /// A paid order. It is confirmed (consumed) only after the wallet stored the goods; an unconfirmed
        /// order is offered again on the next launch, so nothing paid for can get lost.
        /// </summary>
        private void OnPurchasePending(PendingOrder order)
        {
            string id = IdOf(order);
            if (id == null) { store.ConfirmPurchase(order); return; }
            bool stored;
            if (Catalog.LeavesFor(id) > 0)
            {
                // One credit per store transaction: the hashed transaction id is the wallet's delivery token.
                stored = App.Wallet.Deliver(id, Hash(order.Info.TransactionID), 1);
                if (!stored) App.Dialogs.Toast(App.L.T("Не удалось сохранить листья. Покупка будет повторно проверена при запуске."));
            }
            else stored = Catalog.IsPermanent(id) && App.Wallet.GrantPermanent(id);
            if (stored) store.ConfirmPurchase(order);
            App.Invalidate();
        }

        /// <summary>Owned non-consumables after a reinstall or "Restore purchases"; granting twice is harmless.</summary>
        private void OnPurchasesFetched(Orders orders)
        {
            foreach (ConfirmedOrder order in orders.ConfirmedOrders)
            {
                string id = IdOf(order);
                if (id != null && Catalog.IsPermanent(id)) App.Wallet.GrantPermanent(id);
            }
            App.Invalidate();
        }

        private static string IdOf(Order order)
        {
            if (order == null || order.CartOrdered == null) return null;
            var items = order.CartOrdered.Items();
            return items != null && items.Count > 0 && items[0].Product != null ? items[0].Product.definition.id : null;
        }

        private static string Hash(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            using (SHA256 sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }

        public override void Restore(bool userAction)
        {
            if (store == null || !productsReady) { Start(); return; }
            if (userAction)
            {
                // Apple requires a visible "Restore purchases" action; restored items arrive in OnPurchasesFetched.
                store.RestoreTransactions((ok, error) =>
                {
                    if (!ok)
                    {
                        Fail("restore", error);
                        App.Dialogs.Toast(App.L.T("Восстановить покупки пока не удалось. Проверь подключение."));
                    }
                    else App.Dialogs.Toast(App.L.T("Покупки восстановлены."));
                    App.Invalidate();
                });
                return;
            }
            store.FetchPurchases();
        }
    }
}
#endif
