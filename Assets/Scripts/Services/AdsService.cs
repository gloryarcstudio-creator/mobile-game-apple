using System;
using UnityEngine;

namespace PipHop
{
    /// <summary>
    /// Advertising rules of 1.7. There are no banners. An interstitial may appear only between attempts and only
    /// when both limits are met: five finished attempts and 120 seconds since the previous ad. Rewarded videos
    /// are started by the player (continue, or double the leaves) and pay out after the video was watched.
    /// </summary>
    public abstract class AdsService
    {
        public const int RoundsBetweenAds = 5;
        public const float SecondsBetweenAds = 120;

        protected readonly GameApp App;
        protected bool busy;
        private float lastAd;
        private int rounds;

        protected AdsService(GameApp app)
        {
            App = app;
            lastAd = Time.realtimeSinceStartup;
        }

        /// <summary>True while an ad (or its QA stand-in) covers the game; taps must not reach the game then.</summary>
        public bool Busy { get { return busy; } }

        /// <summary>Called once after launch: consent, SDK start, first ad requests.</summary>
        public virtual void Prepare() { }

        /// <summary>One line for the diagnostics window: consent, SDK state, the last error.</summary>
        public virtual string Status { get { return "ads " + GetType().Name; } }

        /// <summary>Opens the ad privacy options (settings entry).</summary>
        public virtual void ShowPrivacyOptions() { }

        /// <summary>An attempt has ended (not counted again after a continue).</summary>
        public void Completed() { rounds++; }

        protected bool InterstitialDue
        {
            get { return !App.Wallet.NoAds() && rounds >= RoundsBetweenAds && Time.realtimeSinceStartup - lastAd >= SecondsBetweenAds; }
        }

        protected void MarkShown()
        {
            lastAd = Time.realtimeSinceStartup;
            rounds = 0;
        }

        /// <summary>Rewarded video; grant runs only after a completed view (immediately for No Ads owners).</summary>
        public abstract void Reward(Action grant);

        /// <summary>Called between attempts; next always runs, after an interstitial when one is due.</summary>
        public abstract void Between(Action next);
    }

    /// <summary>QA mode: dialogs stand in for ads so that reward delivery and the frequency rules can be tested.</summary>
    public sealed class SimulatedAds : AdsService
    {
        public SimulatedAds(GameApp app) : base(app) { }

        public override void ShowPrivacyOptions()
        {
            App.Dialogs.Toast(App.L.Custom("В QA-сборке реклама имитируется, рекламных запросов нет.", "QA simulates ads and makes no ad requests."));
        }

        public override void Reward(Action grant)
        {
            if (busy) return;
            if (App.Wallet.NoAds()) { grant(); return; }
            busy = true;
            App.Dialogs.Alert(
                App.L.Custom("ТЕСТ НАГРАДНОГО ВИДЕО", "REWARDED VIDEO TEST"),
                App.L.Custom("Проверяем выдачу награды. Настоящее видео в этой QA-сборке не загружается.", "This tests reward delivery. This QA build does not load a real video."),
                () => { busy = false; App.Invalidate(); },
                new DialogButton(App.L.Custom("Видео досмотрено", "Video completed"), () => { MarkShown(); grant(); }, true),
                new DialogButton(App.L.Custom("Закрыть без награды", "Close without reward"), null));
        }

        public override void Between(Action next)
        {
            if (busy) return;
            if (!InterstitialDue) { next(); return; }
            busy = true;
            App.Dialogs.Alert(
                App.L.Custom("ТЕСТ РЕКЛАМЫ МЕЖДУ ПОПЫТКАМИ", "INTERSTITIAL TEST"),
                App.L.Custom("Сработали ограничения: 5 попыток и 120 секунд.", "Both limits reached: 5 rounds and 120 seconds."),
                () => { busy = false; MarkShown(); next(); App.Invalidate(); },
                new DialogButton(App.L.Custom("Продолжить", "Continue"), null, true));
        }
    }

    /// <summary>Release build without an ad SDK: the game stays fully playable and never shows an ad.</summary>
    public sealed class DisabledAds : AdsService
    {
        public DisabledAds(GameApp app) : base(app) { }

        public override void Reward(Action grant)
        {
            if (App.Wallet.NoAds()) { grant(); return; }
            App.Dialogs.Toast(App.L.T("Видео пока недоступно. Можно продолжить играть без него."));
        }

        public override void Between(Action next) { next(); }
    }
}
