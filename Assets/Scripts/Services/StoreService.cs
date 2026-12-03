using System;
using PipHop.Core;

namespace PipHop
{
    /// <summary>
    /// Real-money products (see <see cref="Catalog.Products"/>): three non-consumables and three leaf packs.
    /// Implementations must credit through <see cref="Wallet.Deliver"/> / <see cref="Wallet.GrantPermanent"/>
    /// and finish a transaction only after those returned true.
    /// </summary>
    public abstract class StoreService
    {
        protected readonly GameApp App;

        protected StoreService(GameApp app) { App = app; }

        /// <summary>One line for the diagnostics window.</summary>
        public virtual string Status { get { return "store " + GetType().Name; } }

        /// <summary>Localised price text for a buy button.</summary>
        public abstract string Price(string productId);

        public abstract void Buy(string productId);

        /// <summary>Re-reads owned non-consumables. userAction is true when the player pressed "Restore purchases".</summary>
        public abstract void Restore(bool userAction);
    }

    /// <summary>QA mode: no store is contacted and no money is charged; dialogs simulate the outcomes.</summary>
    public sealed class SimulatedStore : StoreService
    {
        public SimulatedStore(GameApp app) : base(app) { }

        public override string Price(string productId)
        {
            if (AppConfig.Showcase)
            {
                // Store pictures show what a player sees; these are the reference prices of the catalogue.
                int leaves = Catalog.LeavesFor(productId);
                return leaves >= 1400 ? "$11.99" : leaves >= 550 ? "$5.99" : leaves > 0 ? "$1.49" : "$4.99";
            }
            return App.L.Custom("Тест · без оплаты", "Test · no charge");
        }

        public override void Buy(string productId)
        {
            App.Dialogs.Alert(
                App.L.Custom("ТЕСТ ПОКУПКИ — деньги не списываются", "TEST PURCHASE — no money charged"),
                productId + "\n" + App.L.Custom("Эта сборка проверяет магазин без App Store и Google Play. Настоящую оплату проверяем отдельно.", "This build tests the shop without the App Store or Google Play. Real checkout needs a separate test."),
                null,
                new DialogButton(App.L.Custom("Успешная покупка", "Successful purchase"), () =>
                {
                    bool ok = Catalog.LeavesFor(productId) > 0
                        ? App.Wallet.Deliver(productId, "qa:" + Guid.NewGuid().ToString("N"), 1)
                        : App.Wallet.GrantPermanent(productId);
                    App.Dialogs.Toast(ok ? App.L.Custom("Тестовая покупка выполнена", "Test purchase delivered") : App.L.Custom("Не удалось сохранить", "Could not save"));
                    App.Invalidate();
                }, true),
                new DialogButton(App.L.Custom("Ожидание (Pending)", "Pending"), () => App.Dialogs.Toast(App.L.T("Покупка ожидает подтверждения"))),
                new DialogButton(App.L.T("Отмена"), null));
        }

        public override void Restore(bool userAction)
        {
            if (userAction) App.Dialogs.Toast(App.L.Custom("Тестовые покупки сохранены на этом устройстве", "Test purchases are stored on this device"));
        }
    }

    /// <summary>Release build without Unity IAP: the shop is visible but checkout is switched off.</summary>
    public sealed class DisabledStore : StoreService
    {
        public DisabledStore(GameApp app) : base(app) { }

        public override string Price(string productId) { return App.L.T("Недоступно"); }

        public override void Buy(string productId)
        {
            App.Dialogs.Toast(App.L.T("Оплата ещё не включена в этой сборке."));
        }

        public override void Restore(bool userAction) { }
    }
}
