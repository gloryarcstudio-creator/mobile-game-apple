using System;
using System.Collections.Generic;
using PipHop.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// The whole game in one object: it owns the wallet, the simulation and the services, builds the canvas and
    /// runs the frame loop. It is the Unity counterpart of MainActivity + GameView of the Android 1.7 project;
    /// the screens live in GameApp.Screens.cs and GameApp.Shop.cs.
    /// </summary>
    public sealed partial class GameApp : MonoBehaviour, IGameEvents
    {
        public static GameApp Instance { get; private set; }
        /// <summary>Animation clock of backgrounds and wardrobe; stops while the game is paused.</summary>
        public static double BgTime;
        public static bool ReducedMotion;

        public Wallet Wallet { get; private set; }
        public L10n L { get; private set; }
        public AppConfig Config { get; private set; }
        public ArtStore Art { get; private set; }
        public Dialogs Dialogs { get; private set; }
        public AdsService Ads { get; private set; }
        public StoreService Store { get; private set; }
        public readonly GameEngine Engine = new GameEngine();

        private const int RouteGame = 0, RouteShop = 1, RouteGallery = 2;
        /// <summary>Smallest supported screen height in reference units (a 9:16 phone).</summary>
        private const float MinHeight = 693;

        public DailyGoals Goals { get; private set; }

        public Achievements Milestones { get; private set; }

        public DayStreak Visits { get; private set; }
        public PlayerStats Stats { get; private set; }

        private FileWalletStorage storage, goalsStorage, progressStorage, streakStorage, statsStorage;
        private int closeReported;
        /// <summary>Leaves paid for achievement steps when the current attempt ended.</summary>
        private int milestoneReward;
        /// <summary>Title of the reward look unlocked when the current attempt ended, or null.</summary>
        private string unlockedLook;
        // Feedback of the current attempt: the record to beat, and what the daily goals paid when it ended.
        private int bestAtStart, goalReward;
        private bool recordShown;
        /// <summary>After "Continue" on the pause screen the flight waits for a tap instead of starting under the finger.</summary>
        private bool resumeArmed;
        private BackgroundView background;
        private FlightView flight;
        private RectTransform stageRoot, uiLayer, uiRoot, feedbackLayer;
        /// <summary>1 at the moment of a crash, falling to 0 while the picture shakes.</summary>
        private float shake;
        private RectMask2D stageMask;
        private AudioSource speaker;
        private AudioClip liftCue, ringCue, endCue;
        private readonly System.Random seeds = new System.Random();
        private readonly List<Action> posted = new List<Action>();

        // H is the screen height in reference units (the width is always 390); top/bottom are safe-area margins.
        private float H = 844, top = 12, bottom = 16;
        private int route, shopTab, category, galleryIndex;
        private string menuWorld;
        private string announcedWorld;
        private double menuTime;
        private bool dirty = true, legacyInput = true;
        private Phase shownPhase = Phase.Ready;
        private GameObject feedbackBox;
        private float feedbackLeft;

        private void Awake()
        {
            Instance = this;
            BgTime = 0;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), 60, 120);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Config = AppConfig.Load();
            string directory = WalletDirectory();
            storage = new FileWalletStorage(directory, "wallet-v1.json");
            Wallet = new Wallet(storage);
            goalsStorage = new FileWalletStorage(directory, "goals-v1.json");
            Goals = new DailyGoals(goalsStorage, Today());
            progressStorage = new FileWalletStorage(directory, "progress-v1.json");
            Milestones = new Achievements(progressStorage, Wallet.Best);
            // A record brought from 1.7 already covers some steps; they are paid on the first launch.
            Wallet.Earn(Milestones.Claim());
            Wallet.GrantRewards(Milestones);
            streakStorage = new FileWalletStorage(directory, "streak-v1.json");
            Visits = new DayStreak(streakStorage);
            statsStorage = new FileWalletStorage(directory, "stats-v1.json");
            Stats = new PlayerStats(statsStorage);
            Stats.NoteDays(Visits.Days);
            if (!Wallet.StorageHealthy) Debug.LogError("PipHop: wallet unreadable; paid delivery disabled. " + Wallet.LoadError);
            ReducedMotion = Wallet.ReducedMotion;
            TextAsset translations = Resources.Load<TextAsset>("Data/translations");
            L = new L10n(translations != null ? translations.text : null, LanguageCode(Application.systemLanguage));
            Art = new ArtStore(this, Invalidate);
            // The bundled font covers Latin and Cyrillic; Chinese stays on the system font.
            Ui.Init(Art, L.Language != "zh-Hans");
            BuildCanvas();
            Engine.Events = this;

            speaker = gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            liftCue = Resources.Load<AudioClip>("Audio/lift");
            ringCue = Resources.Load<AudioClip>("Audio/ring");
            endCue = Resources.Load<AudioClip>("Audio/end");

            Store = CreateStore();
            Ads = CreateAds();
            MeasureScreen();
            Engine.Resize(H);
            PickMenu(null);
            Art.PreloadCosmetics();
        }

        private void Start()
        {
            Ads.Prepare();
            GreetVisit();
        }

        /// <summary>The gift for the first visit of the day, shown on the menu only (never over a flight).</summary>
        private void GreetVisit()
        {
            if (route != RouteGame || Engine.Phase != Phase.Ready || Dialogs.IsOpen) return;
            int gift = Visits.Visit(Today());
            Stats.NoteDays(Visits.Days);
            if (gift <= 0) return;
            Wallet.Earn(gift);
            Dialogs.Alert(L.Format("visit_title_format", Visits.Days), L.Format("visit_gift_format", gift) + "\n" + L.T("Заходи каждый день, чтобы награда росла."), null, new DialogButton("OK", null, true));
            dirty = true;
        }

        private StoreService CreateStore()
        {
            if (Config.QaMode) return new SimulatedStore(this);
#if PIPHOP_UNITY_IAP
            return new UnityIapStore(this);
#else
            Debug.LogWarning("PipHop: release mode without PIPHOP_UNITY_IAP; checkout is disabled.");
            return new DisabledStore(this);
#endif
        }

        private AdsService CreateAds()
        {
            if (Config.QaMode) return new SimulatedAds(this);
#if PIPHOP_ADMOB
            return new AdMobAds(this);
#else
            Debug.LogWarning("PipHop: release mode without PIPHOP_ADMOB; ads are disabled.");
            return new DisabledAds(this);
#endif
        }

        /// <summary>
        /// Android keeps the wallet in the app's internal files directory, the same place as the native 1.7 app,
        /// so an update over that app keeps the balance. Elsewhere it is Unity's persistent data path.
        /// </summary>
        private static string WalletDirectory()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (AndroidJavaObject files = activity.Call<AndroidJavaObject>("getFilesDir"))
                {
                    string path = files.Call<string>("getAbsolutePath");
                    if (!string.IsNullOrEmpty(path)) return path;
                }
            }
            catch (Exception e) { Debug.LogWarning("PipHop: internal files directory unavailable. " + e.Message); }
#endif
            return Application.persistentDataPath;
        }

        private static int Today() { return DailyGoals.DayOf(DateTime.Now); }

        private static string LanguageCode(SystemLanguage language)
        {
            switch (language)
            {
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Czech: return "cs";
                case SystemLanguage.German: return "de";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Portuguese: return "pt-BR";
                case SystemLanguage.Polish: return "pl";
                case SystemLanguage.Ukrainian: return "uk";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional: return "zh-Hans";
                default: return "en";
            }
        }

        private void BuildCanvas()
        {
            GameObject go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // The game is a 390-unit-wide column. On phones the column fills the width; on screens wider than
            // 390:693 (tablets, foldables, a landscape editor window) it keeps that minimum height and is centred.
            scaler.referenceResolution = new Vector2(390, MinHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            if (EventSystem.current == null)
            {
                GameObject events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }

            RectTransform stage = Ui.Node("Stage", go.transform);
            stage.anchorMin = new Vector2(.5f, 0);
            stage.anchorMax = new Vector2(.5f, 1);
            stage.pivot = new Vector2(.5f, .5f);
            stage.anchoredPosition = Vector2.zero;
            stage.sizeDelta = new Vector2(390, 0);
            stageMask = stage.gameObject.AddComponent<RectMask2D>();
            stageRoot = stage;

            background = BackgroundView.Create(stage, Art, FoliagePoses.Load());
            flight = FlightView.Create(stage, Art);
            uiLayer = Ui.Stretch("Screens", stage);
            feedbackLayer = Ui.Stretch("Feedback", stage);
            Dialogs = new Dialogs(Ui.Stretch("Dialogs", stage));
        }

        // ---------- frame loop ----------

        private void MeasureScreen()
        {
            float scale = Mathf.Min(ScreenWidth / 390f, ScreenHeight / MinHeight);
            if (scale <= 0) return;
            float height = ScreenHeight / scale;
            bool pillarboxed = ScreenWidth / scale > 390.5f;
            if (stageMask.enabled != pillarboxed) stageMask.enabled = pillarboxed;
            Rect safe = SafeArea;
            float newTop = Mathf.Max(12, (ScreenHeight - safe.yMax) / scale + 8), newBottom = Mathf.Max(16, safe.yMin / scale + 8);
            if (Mathf.Abs(height - H) > .01f || Mathf.Abs(newTop - top) > .01f || Mathf.Abs(newBottom - bottom) > .01f)
            {
                H = height;
                top = newTop;
                bottom = newBottom;
                Engine.Resize(H);
                dirty = true;
            }
        }

        private void Update()
        {
            RunPosted();
            MeasureScreen();
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0, .1f);
            bool paused = Engine.Phase == Phase.Paused;
            if (!paused) BgTime += dt;
            Engine.Frame(Time.unscaledTimeAsDouble, Wallet.ReducedMotion);
            if (route == RouteGame && Engine.Phase == Phase.Ready)
            {
                menuTime += dt;
                if (menuTime >= 8) PickMenu(null);
            }
            ReadKeys();

            string desired = DesiredWorld();
            string next = route == RouteGame && Engine.Phase != Phase.Ready ? Engine.NextWorld() : null;
            Art.Pin(desired, next, menuWorld, background.Displayed, background.Fading);
            Art.Request(next);
            background.Tick(desired, Wallet.Selected(Catalog.Categories[Catalog.Weather]), H, BgTime, paused ? 0 : dt, false, Wallet.ReducedMotion);
            flight.Render(Engine, Wallet, H, route == RouteGame && Engine.Phase != Phase.Ready);

            if (resumeArmed && Engine.Phase != Phase.Paused) resumeArmed = false;
            if (Engine.Phase != shownPhase) dirty = true;
            if (dirty)
            {
                dirty = false;
                shownPhase = Engine.Phase;
                Rebuild();
            }
            RefreshHud();
            if (feedbackBox != null)
            {
                feedbackLeft -= dt;
                if (feedbackLeft <= 0) { Destroy(feedbackBox); feedbackBox = null; }
            }
            Dialogs.Tick(dt);
            Shake(dt);
        }

        /// <summary>
        /// A short jolt of the whole picture after a crash. The stage is enlarged a little while it moves so
        /// that its edges never come into view.
        /// </summary>
        private void Shake(float dt)
        {
            if (shake <= 0) return;
            shake = Mathf.Max(0, shake - dt * 3.2f);
            float strength = shake * shake, t = Time.unscaledTime;
            stageRoot.anchoredPosition = new Vector2(Mathf.Sin(t * 71) * 5 * strength, Mathf.Cos(t * 53) * 4 * strength);
            float scale = 1 + .035f * strength;
            stageRoot.localScale = new Vector3(scale, scale, 1);
        }

        private string DesiredWorld()
        {
            if (route == RouteGallery) return GalleryWorld(galleryIndex);
            return route == RouteShop || Engine.Phase == Phase.Ready ? menuWorld : Engine.World();
        }

        /// <summary>The player-facing name of a world ("bamboo" → "Bamboo Grove").</summary>
        private string WorldName(string world)
        {
            // The key is built outside the call: the test that scans literal keys must not read "world_" as one.
            string key = "world_" + world;
            return L.T(key);
        }

        private static string GalleryWorld(int index) { return index < GameEngine.Worlds.Length ? GameEngine.Worlds[index] : "golden"; }

        private void ReadKeys()
        {
            if (!legacyInput) return;
            try
            {
                if (Input.GetKeyDown(KeyCode.Escape)) Back();          // Android back button
                if (Input.GetKeyDown(KeyCode.Space)) Tap();            // desktop testing
            }
            catch (InvalidOperationException)
            {
                // The project was switched to the new Input System only; touch still works through the EventSystem.
                legacyInput = false;
            }
        }

        /// <summary>Runs an action on the main thread during the next frame (for SDK callbacks).</summary>
        public void Post(Action action)
        {
            if (action == null) return;
            lock (posted) posted.Add(action);
        }

        private void RunPosted()
        {
            Action[] batch;
            lock (posted)
            {
                if (posted.Count == 0) return;
                batch = posted.ToArray();
                posted.Clear();
            }
            foreach (Action action in batch)
            {
                try { action(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }

        /// <summary>Marks the screen for rebuilding on the next frame (the Unity counterpart of View.invalidate).</summary>
        public void Invalidate() { dirty = true; }

        private void OnApplicationPause(bool pausing)
        {
            if (Wallet == null) return;
            if (pausing)
            {
                Engine.Pause();
                resumeArmed = false;
                Wallet.Save();
                storage.Flush();
                goalsStorage.Flush();
                progressStorage.Flush();
                streakStorage.Flush();
                statsStorage.Flush();
            }
            else
            {
                Engine.ResetClock();
                Goals.Refresh(Today());
                GreetVisit();
                if (!Config.QaMode) Store.Restore(false);
            }
            dirty = true;
        }

        private void OnApplicationQuit()
        {
            if (Wallet == null) return;
            Wallet.Save();
            storage.Flush();
            goalsStorage.Flush();
            progressStorage.Flush();
            streakStorage.Flush();
            statsStorage.Flush();
        }

        // ---------- sound, haptics, messages ----------

        private void Cue(AudioClip clip, float pitch = 1)
        {
            if (!Wallet.Sound || clip == null) return;
            speaker.pitch = pitch;
            speaker.PlayOneShot(clip, .32f);
        }

        private void Haptic()
        {
            if (Wallet.Haptics) Haptics.Tap();
        }

        /// <summary>The short banner below the score ("Streak +2!", "25 gates").</summary>
        private void Feedback(string message)
        {
            if (feedbackBox != null) Destroy(feedbackBox);
            if (message.EndsWith("✓", StringComparison.Ordinal)) message = message.Substring(0, message.Length - 1).TrimEnd();
            RectTransform box = Ui.Box("Feedback", feedbackLayer, 52, H * .23f, 286, 48);
            Ui.Panel(box, 0, 0, 286, 48, Ui.Paper, 20);
            Ui.Fitted(box, message, 0, 0, 286, 48, 17, Ui.Ink, true);
            feedbackBox = box.gameObject;
            feedbackLeft = 1.4f;
        }

        // ---------- simulation events ----------

        void IGameEvents.Leaf(int amount)
        {
            Wallet.Earn(amount);
            // The chime climbs with the streak and peaks on the bonus that ends it.
            Cue(ringCue, amount > 1 ? 1.35f : 1 + .07f * Mathf.Min(Engine.Streak, 4));
            Haptic();
            if (amount > 1) Feedback(L.T("Серия +2!"));
        }

        void IGameEvents.Missed() { }

        void IGameEvents.Score(int score)
        {
            if (score > Wallet.Best)
            {
                Wallet.Best = score;
                Wallet.Save();
            }
            // A gate scraped past gets its own cheer; a milestone or a new record on the same gate replaces it.
            if (Engine.LastClearance < GameEngine.CloseMargin)
            {
                Feedback(L.T("Впритирку!"));
                Haptic();
            }
            if (score > 0 && score % 25 == 0) Feedback(L.Format("milestone_format", score));
            // Every 29 gates the scenery changes: the new place is named once, as Pip flies into it.
            string world = Engine.World();
            if (world != announcedWorld)
            {
                announcedWorld = world;
                Feedback(WorldName(world));
            }
            // Said once per attempt, at the moment the old record falls (not on a first-ever attempt).
            if (!recordShown && bestAtStart > 0 && score > bestAtStart)
            {
                recordShown = true;
                Feedback(L.T("Новый рекорд!"));
                Haptic();
            }
        }

        void IGameEvents.Finished()
        {
            Cue(endCue);
            Haptic();
            if (!Wallet.ReducedMotion) shake = 1;
            if (!Engine.Continued) Ads.Completed();
            int goalsPaid = Goals.PaidCount;
            int reward = Goals.Report(Today(), Engine.Score, Engine.Leaves);
            if (reward > 0)
            {
                goalReward += reward;
                Wallet.Earn(reward);
            }
            int steps = Milestones.Report(Engine.Score, Engine.Leaves, Goals.PaidCount - goalsPaid);
            // A continued run crashes twice; only the close calls since the last report are new.
            Stats.Report(Engine.CloseCalls - closeReported);
            closeReported = Engine.CloseCalls;
            if (steps > 0)
            {
                milestoneReward += steps;
                Wallet.Earn(steps);
                List<Catalog.Item> looks = Wallet.GrantRewards(Milestones);
                if (looks.Count > 0) unlockedLook = looks[looks.Count - 1].Title;
            }
            Wallet.Save();
        }

        // ---------- navigation ----------

        /// <summary>A touch on the playfield (anywhere that is not a button) while waiting or flying.</summary>
        public void Tap()
        {
            if (route != RouteGame || Ads.Busy || Dialogs.IsOpen) return;
            if (Engine.Phase == Phase.Paused && resumeArmed)
            {
                // The tap that ends the pause is also the first hop, so Pip does not drop while the player reacts.
                resumeArmed = false;
                Engine.Resume();
                Engine.Hop();
                dirty = true;
            }
            else if (Engine.Phase == Phase.Waiting) Engine.Begin();
            else if (Engine.Phase == Phase.Playing) Engine.Hop();
            else return;
            Cue(liftCue);
        }

        private void PickMenu(string current)
        {
            List<string> options = new List<string>();
            foreach (string name in GameEngine.Worlds)
                if (name != Wallet.LastMenuWorld && name != current) options.Add(name);
            menuWorld = options[seeds.Next(options.Count)];
            Wallet.LastMenuWorld = menuWorld;
            Wallet.Save();
            menuTime = 0;
            Art.Request(menuWorld);
            dirty = true;
        }

        private void OpenShop()
        {
            Art.PreloadCosmetics();
            route = RouteShop;
            shopTab = 0;
            ResetShopScroll();
            Engine.Menu();
            dirty = true;
        }

        private void ShowShopTab(int tab)
        {
            shopTab = tab;
            ResetShopScroll();
            dirty = true;
        }

        private void OpenMenu()
        {
            string played = Engine.Phase == Phase.Ready ? null : Engine.World();
            route = RouteGame;
            Engine.Menu();
            Goals.Refresh(Today());
            PickMenu(played);
            ResetShopScroll();
            dirty = true;
            GreetVisit();
        }

        private void StartRun()
        {
            route = RouteGame;
            byte[] bytes = new byte[8];
            seeds.NextBytes(bytes);
            Engine.Start(BitConverter.ToInt64(bytes, 0), Wallet.LastWorld);
            Goals.BeginRun();
            Milestones.BeginRun();
            milestoneReward = 0;
            unlockedLook = null;
            bestAtStart = Wallet.Best;
            closeReported = 0;
            goalReward = 0;
            recordShown = false;
            announcedWorld = Engine.StartWorld();
            Wallet.LastWorld = Engine.StartWorld();
            Wallet.Save();
            Cue(liftCue);
            dirty = true;
        }

        /// <summary>
        /// Leaves the pause screen. A flight does not start at once: the screen asks for a tap first, and that
        /// tap is the first hop. A game paused before its first hop simply goes back to waiting.
        /// </summary>
        private void ResumeRun()
        {
            if (Engine.Phase != Phase.Paused) return;
            if (Engine.PausedFrom == Phase.Playing) resumeArmed = true;
            else Engine.Resume();
            dirty = true;
        }

        /// <summary>Android back button / Escape.</summary>
        public void Back()
        {
            if (Dialogs.Back()) return;
            if (Ads.Busy) return;
            if (route != RouteGame) { OpenMenu(); return; }
            switch (Engine.Phase)
            {
                case Phase.Playing:
                case Phase.Waiting: Engine.Pause(); break;
                case Phase.Paused: ResumeRun(); break;
                case Phase.Over: OpenMenu(); break;
                default:
                    Dialogs.Alert(null, L.T("Выйти из игры?"), null,
                        new DialogButton(L.T("Выйти"), Application.Quit, true),
                        new DialogButton(L.T("Остаться"), null));
                    break;
            }
            dirty = true;
        }

        private string GoalLine(DailyGoals.Goal goal)
        {
            string name;
            switch (goal.Kind)
            {
                case DailyGoals.Gates: name = L.T("Пролёты за день"); break;
                case DailyGoals.SingleRun: name = L.T("Пролёты за одну попытку"); break;
                case DailyGoals.Leaves: name = L.T("Листики за день"); break;
                default: name = L.T("Попытки за день"); break;
            }
            string state = goal.Done ? L.T("готово") : goal.Progress + " / " + goal.Target;
            return name + ": " + state + "  ·  +" + goal.Reward;
        }

        private void OpenGoals()
        {
            Goals.Refresh(Today());
            string text = "";
            foreach (DailyGoals.Goal goal in Goals.Goals) text += (text.Length > 0 ? "\n" : "") + GoalLine(goal);
            text += "\n\n" + L.T("Награда листиками начисляется сразу. Завтра будут новые цели.");
            Dialogs.Alert(L.T("Цели дня"), text, null,
                new DialogButton("OK", null, true),
                new DialogButton(L.T("Достижения") + " " + Milestones.Earned + "/" + Achievements.TotalSteps, OpenAchievements));
            dirty = true;
        }

        private static readonly string[] TrackNames = { "Всего пролётов", "Лучшая попытка", "Всего листиков", "Всего попыток", "Выполнено целей дня" };

        private void OpenAchievements()
        {
            string text = "";
            for (int track = 0; track < Achievements.Tracks; track++)
            {
                int target = Milestones.NextTarget(track);
                string state = target == 0 ? L.T("все этапы пройдены") : Milestones.Value(track) + " / " + target + "  ·  +" + Milestones.NextReward(track);
                text += (text.Length > 0 ? "\n" : "") + L.T(TrackNames[track]) + ": " + state;
            }
            text += "\n\n" + L.T("Листики за этапы начисляются сразу.");
            Dialogs.Alert(L.T("Достижения") + " " + Milestones.Earned + "/" + Achievements.TotalSteps, text, null,
                new DialogButton("OK", null, true),
                new DialogButton(L.T("Статистика"), OpenStats));
        }

        private void OpenStats()
        {
            long gates = Milestones.Value(Achievements.TotalGates), runs = Milestones.Value(Achievements.TotalRuns);
            string text = L.Format("best_format", Wallet.Best)
                + "\n" + L.T("Всего пролётов") + ": " + gates
                + "\n" + L.T("Всего листиков") + ": " + Milestones.Value(Achievements.TotalLeaves)
                + "\n" + L.T("Всего попыток") + ": " + runs
                + "\n" + L.T("В среднем за попытку") + ": " + PlayerStats.Average(gates, runs)
                + "\n" + L.T("Пролётов впритирку") + ": " + Stats.CloseCalls
                + "\n" + L.T("Дней подряд") + ": " + Visits.Days
                + "\n" + L.T("Лучшая серия дней") + ": " + Stats.LongestDays;
            Dialogs.Alert(L.T("Статистика"), text, null, new DialogButton("OK", null, true));
        }

        private void OpenSettings()
        {
            string on = L.T("вкл"), off = L.T("выкл");
            string[] labels =
            {
                L.T("Звуки") + ": " + (Wallet.Sound ? on : off),
                L.T("Вибрация") + ": " + (Wallet.Haptics ? on : off),
                L.T("Меньше движения") + ": " + (Wallet.ReducedMotion ? on : off),
                L.T("Как играть"),
                L.T("Все 14 окружений"),
                L.T("Настройки рекламной конфиденциальности"),
                L.T("Восстановить покупки"),
                L.T("Политика конфиденциальности"),
                "Pip & Hop · " + Application.version
            };
            Dialogs.Choose(L.T("Настройки"), labels, index =>
            {
                switch (index)
                {
                    case 0: Wallet.Sound = !Wallet.Sound; break;
                    case 1: Wallet.Haptics = !Wallet.Haptics; break;
                    case 2: Wallet.ReducedMotion = !Wallet.ReducedMotion; ReducedMotion = Wallet.ReducedMotion; break;
                    case 3: OpenHowToPlay(); break;
                    case 4: Engine.Menu(); route = RouteGallery; galleryIndex = 0; break;
                    case 5: Ads.ShowPrivacyOptions(); break;
                    case 6: Store.Restore(true); break;
                    case 7:
                        if (Config.HasPrivacyUrl) Application.OpenURL(Config.PrivacyUrl);
                        else Dialogs.Alert(null, L.T("Адрес политики будет подключён перед публикацией."), null, new DialogButton("OK", null, true));
                        break;
                    case 8: OpenDiagnostics(); break;
                }
                Wallet.Save();
                dirty = true;
            }, L.T("Закрыть"));
        }

        /// <summary>
        /// The version row of the settings: build, consent and SDK state, also copied to the clipboard so a
        /// tester can paste it into a message. It works in store builds too and shows no personal data.
        /// </summary>
        private void OpenDiagnostics()
        {
            string text = Application.identifier + " " + Application.version + (Config.QaMode ? " QA" : "") + (Debug.isDebugBuild ? " dev" : "")
                + "\n" + Ads.Status + "\n" + Store.Status + "\n" + SystemInfo.operatingSystem + " · " + L.Language;
            GUIUtility.systemCopyBuffer = text;
            Dialogs.Alert("Pip & Hop · " + Application.version, text, null, new DialogButton("OK", null, true));
        }

        private void OpenHowToPlay()
        {
            string text = L.T("Коснись экрана — яблочко подпрыгнет. Пролетай между стволами и собирай золотые листики.")
                + "\n\n" + L.T("Пролёт = 1 очко. Золотой листик = 1 листик в кошельке. За 5 листиков подряд — ещё 2. Пропущенный листик сбрасывает только серию. Размер яблочка не зависит от его оформления.")
                + "\n\n" + L.T("Фон меняется каждые 29 очков; с 500 — золотой сад.");
            Dialogs.Alert(L.T("Как играть"), text, null, new DialogButton(L.T("Понятно"), null, true));
        }
    }
}
