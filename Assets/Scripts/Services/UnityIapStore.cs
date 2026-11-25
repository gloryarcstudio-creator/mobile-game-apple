// Unity IAP (App Store + Google Play). Compiled only when the scripting define PIPHOP_UNITY_IAP is set, which
// PipHop > Release > "Enable Unity IAP" does after the In-App Purchasing package has been installed.
// Written against the classic IStoreListener API of com.unity.purchasing 4.x (still available, marked
// obsolete, in 5.x); it could not be compiled in the environment that produced this port, so build once
// after enabling and fix whatever the installed package version reports.
#if PIPHOP_UNITY_IAP
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using PipHop.Core;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace PipHop
{
    public sealed class UnityIapStore : StoreService, IDetailedStoreListener
    {
        private IStoreController controller;
        private IExtensionProvider extensions;
        private bool starting;

        public UnityIapStore(GameApp app) : base(app) { Start(); }

        private async void Start()
        {
            if (starting || controller != null) return;
            starting = true;
            try { await UnityServices.InitializeAsync(); }
            catch (Exception e) { Debug.LogWarning("PipHop: Unity Services did not start. " + e.Message); }
            ConfigurationBuilder builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            foreach (string id in Catalog.Products)
                builder.AddProduct(id, Catalog.LeavesFor(id) > 0 ? ProductType.Consumable : ProductType.NonConsumable);
            UnityPurchasing.Initialize(this, builder);
        }

        public void OnInitialized(IStoreController storeController, IExtensionProvider extensionProvider)
        {
            starting = false;
            controller = storeController;
            extensions = extensionProvider;
            SyncEntitlements();
            App.Invalidate();
        }

        public void OnInitializeFailed(InitializationFailureReason error) { OnInitializeFailed(error, null); }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            starting = false;
            Debug.LogWarning("PipHop: store unavailable: " + error + " " + message);
        }

        public override string Price(string productId)
        {
            Product product = controller != null ? controller.products.WithID(productId) : null;
            if (product == null || !product.availableToPurchase) return App.L.Custom("Загрузить цену", "Load price");
            string price = product.metadata.localizedPriceString;
            return string.IsNullOrEmpty(price) ? App.L.Custom("Нет цены", "No price") : price;
        }

        public override void Buy(string productId)
        {
            Product product = controller != null ? controller.products.WithID(productId) : null;
            if (product == null || !product.availableToPurchase)
            {
                App.Dialogs.Toast(App.L.Custom("Магазин не вернул товар. Повторяем загрузку.", "The store did not return this product. Reloading."));
                Start();
                return;
            }
            controller.InitiatePurchase(product);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            Product product = args.purchasedProduct;
            string id = product.definition.id;
            if (Application.platform == RuntimePlatform.Android && extensions != null)
            {
                IGooglePlayStoreExtensions google = extensions.GetExtension<IGooglePlayStoreExtensions>();
                if (google != null && google.IsPurchasedProductDeferred(product))
                {
                    App.Dialogs.Toast(App.L.Custom("Покупка ожидает подтверждения", "Purchase pending"));
                    return PurchaseProcessingResult.Pending;
                }
            }
            bool stored;
            if (Catalog.LeavesFor(id) > 0)
            {
                // One credit per store transaction: the hashed transaction id is the wallet's delivery token.
                stored = App.Wallet.Deliver(id, Hash(product.transactionID), 1);
                if (!stored) App.Dialogs.Toast(App.L.Custom("Ошибка сохранения. Покупка будет повторно проверена.", "Save failed. Purchase delivery will retry."));
            }
            else stored = Catalog.IsPermanent(id) && App.Wallet.GrantPermanent(id);
            App.Invalidate();
            // Pending keeps the transaction open, so the store offers it again on the next launch.
            return stored ? PurchaseProcessingResult.Complete : PurchaseProcessingResult.Pending;
        }

        private static string Hash(string value)
        {
            using (SHA256 sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value ?? "")));
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason reason)
        {
            if (reason != PurchaseFailureReason.UserCancelled) App.Dialogs.Toast(reason.ToString());
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription description)
        {
            if (description.reason != PurchaseFailureReason.UserCancelled) App.Dialogs.Toast(description.message);
        }

        /// <summary>Non-consumables follow the store receipts: a refunded bundle disappears, a restored one returns.</summary>
        private void SyncEntitlements()
        {
            if (controller == null) return;
            List<string> active = new List<string>();
            foreach (string id in Catalog.Permanent)
            {
                Product product = controller.products.WithID(id);
                if (product != null && product.hasReceipt) active.Add(id);
            }
            // Google Play reports every owned product on start, so its answer replaces the stored set (as in the
            // Android 1.7 build). On iOS receipts can be missing until the player restores, so there we only add.
            if (Application.platform == RuntimePlatform.Android) App.Wallet.ReplaceEntitlements(active);
            else foreach (string id in active) App.Wallet.GrantPermanent(id);
        }

        public override void Restore(bool userAction)
        {
            if (controller == null) { Start(); return; }
            if (Application.platform == RuntimePlatform.IPhonePlayer && userAction)
            {
                // Apple requires a visible "Restore purchases" action; it may ask for the Apple ID password.
                extensions.GetExtension<IAppleExtensions>().RestoreTransactions((ok, error) =>
                {
                    SyncEntitlements();
                    App.Invalidate();
                });
                return;
            }
            SyncEntitlements();
            App.Invalidate();
        }
    }
}
#endif
