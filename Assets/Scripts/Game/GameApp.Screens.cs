using PipHop.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PipHop
{
    /// <summary>
    /// Menu, HUD, pause, results and the world gallery. Layout numbers are the ones of GameView.java, in the
    /// 390-wide reference space with y measured from the top of the screen.
    /// </summary>
    public sealed partial class GameApp
    {
        private Text hudScore, hudHint, hudLeaves, hudStreak;
        private int hudScoreValue, hudLeavesValue, hudStreakValue;
        private float scorePop, leafPop;
        private string shownScreen;

        /// <summary>Throws the current screen away and builds the one for the present route and phase.</summary>
        private void Rebuild()
        {
            if (uiRoot != null)
            {
                RememberShopScroll();
                uiRoot.gameObject.SetActive(false);
                Destroy(uiRoot.gameObject);
            }
            hudScore = hudHint = hudLeaves = hudStreak = null;
            uiRoot = Ui.Stretch("Screen", uiLayer);
            // A screen that was not on display a moment ago slides in; a rebuild of the same screen does not,
            // and the flight HUD never does.
            string screen = route == RouteShop ? "shop" : route == RouteGallery ? "gallery"
                : Engine.Phase == Phase.Ready ? "menu" : Engine.Phase == Phase.Over ? "over"
                : Engine.Phase == Phase.Paused && !resumeArmed ? "paused" : "flight";
            if (screen != shownScreen && screen != "flight" && shownScreen != null) uiRoot.gameObject.AddComponent<ScreenIn>();
            shownScreen = screen;
            if (route == RouteShop) { BuildShop(); return; }
            if (route == RouteGallery) { BuildGallery(); return; }
            switch (Engine.Phase)
            {
                case Phase.Ready: BuildMenu(); break;
                case Phase.Waiting: BuildHud(true); BuildWaiting(); break;
                case Phase.Playing: BuildHud(true); break;
                case Phase.Paused:
                    if (resumeArmed) { BuildHud(true); BuildResumeHint(); }
                    else { BuildHud(false); BuildPaused(); }
                    break;
                // The results card repeats the score and leaves, so the HUD is not drawn behind it.
                case Phase.Over: BuildResults(); break;
            }
        }

        private string Selected(int categoryIndex) { return Wallet.Selected(Catalog.Categories[categoryIndex]); }

        private PipView Pip(Transform parent, float cx, float cy, float width, string apple, string hat, string trail, string wings, bool flap)
        {
            PipView pip = PipView.Create(Ui.Box("Pip", parent, cx, cy, 0, 0), Art);
            pip.Dress(Art, width, apple, hat, trail, wings, flap);
            return pip;
        }

        /// <summary>The pill with a golden leaf and a number (wallet balance or leaves of this run).</summary>
        private Text LeafBalance(Transform parent, int value, float x, float y, float w, float h, System.Action action)
        {
            RectTransform box = Ui.Box("Leaves", parent, x, y, w, h);
            Image pill = Ui.Panel(box, 0, 0, w, h, Ui.Smoke, 25);
            Ui.Picture(box, "GoldenLeaf", 20, h / 2, 21, 22);
            Text text = Ui.Fitted(box, value.ToString(), 29, 0, w - 31, h, 19, Color.white, true);
            if (action != null)
            {
                pill.raycastTarget = true;
                Button button = pill.gameObject.AddComponent<Button>();
                button.targetGraphic = pill;
                button.onClick.AddListener(() => action());
            }
            return text;
        }

        private void Scrim()
        {
            Image scrim = Ui.Stretch("Scrim", uiRoot).gameObject.AddComponent<Image>();
            scrim.color = new Color(0, 0, 0, .25f);
        }

        private void BuildMenu()
        {
            Transform p = uiRoot;
            Ui.MakeButton(p, L.T("Лавка"), 16, top, 96, 46, false, OpenShop, null, 17, -1, false, false, "yellow");
            Ui.MakeButton(p, L.T("Цели") + " " + Goals.Completed + "/" + DailyGoals.Count, 120, top, 118, 46, false, OpenGoals, null, 17, -1, false, false, "blue");
            LeafBalance(p, Wallet.Balance, 246, top, 76, 44, OpenShop);
            Ui.MakeButton(p, "", 332, top, 46, 46, false, OpenSettings, "icon-gear", 17, 16, false, false, "yellow");
            // The logo: three coloured words with a thick dark outline, centred as one line.
            string[] words = { "Pip", "&", "Hop" };
            Color[] tints = { Ui.Rgb(0xFF5A4A), Ui.Rgb(0xFFD23E), Ui.Rgb(0x8BE03A) };
            Text[] logo = new Text[3];
            float logoWidth = 0;
            const float logoGap = 13;
            for (int i = 0; i < 3; i++)
            {
                logo[i] = Ui.Label(p, words[i], 0, top + 122, 60, tints[i], true, false);
                Ui.Stroke(logo[i], Ui.Ink, 3.4f, 4.5f);
                logoWidth += logo[i].preferredWidth + (i > 0 ? logoGap : 0);
            }
            float logoX = (390 - logoWidth) / 2;
            for (int i = 0; i < 3; i++)
            {
                Vector2 at = logo[i].rectTransform.anchoredPosition;
                logo[i].rectTransform.anchoredPosition = new Vector2(logoX, at.y);
                logoX += logo[i].preferredWidth + logoGap;
            }
            Text tagline = Ui.Fitted(p, L.T("Помоги Пипу добраться дальше"), 40, top + 146, 310, 32, 14, Color.white, false);
            float taglineWidth = Mathf.Min(310, tagline.preferredWidth + 34);
            Ui.Panel(p, (390 - taglineWidth) / 2, top + 146, taglineWidth, 32, Ui.Smoke, 16).transform.SetSiblingIndex(tagline.transform.GetSiblingIndex());
            Ui.Picture(p, "fx-glow", 195, H * .52f, 250, 250);
            Pip(p, 195, H * .52f, 132, Selected(Catalog.Apples), Selected(Catalog.Hats), Selected(Catalog.Trails), Selected(Catalog.Wings), true);

            float y = H - bottom - 158;
            Ui.Panel(p, 18, y, 354, 158, Ui.Paper, 30);
            Ui.MakeButton(p, L.T("Играть"), 38, y + 18, 314, 64, true, StartRun, "icon-play", 27, 24).GetComponent<PressScale>().Breathe = true;
            Ui.Panel(p, 38, y + 100, 150, 38, Ui.Smoke, 15);
            Ui.Fitted(p, L.Format("best_format", Wallet.Best), 38, y + 100, 150, 38, 15, Color.white, true);
            Ui.MakeButton(p, L.T(Wallet.NoAds() ? "Без рекламы ✓" : "Без рекламы"), 206, y + 98, 146, 42, false, () => { OpenShop(); shopTab = 2; }, null, 14, 15, false, false, Wallet.NoAds() ? "mint" : "red");
            if (Config.QaMode && !AppConfig.Showcase) Ui.Label(p, "UNITY QA · " + Application.version + " · " + L.Custom("без списаний", "no charges"), 195, H - bottom - 171, 10, Ui.Ink, true, true);
        }

        private static string PaceHint(int score) { return score < 10 ? "Разминка" : score < 30 ? "Разгон" : "Держи ритм"; }

        /// <summary>The line under the score: how far the record is when it is near, otherwise the pace hint.</summary>
        private string HudHint(int score)
        {
            int left = GameEngine.ToRecord(score, bestAtStart);
            return left > 0 ? L.Format("to_record_format", left) : L.T(PaceHint(score));
        }

        private void BuildHud(bool playable)
        {
            Transform p = uiRoot;
            if (playable)
            {
                TapCatcher catcher = Ui.Stretch("Playfield", p).gameObject.AddComponent<TapCatcher>();
                catcher.color = Color.clear;
            }
            Ui.Panel(p, 18, top, 86, 103, Ui.Smoke, 20);
            Ui.Label(p, L.T("ПРОЛЁТЫ"), 30, top + 20, 9, Ui.Rgb(0xFFD23E), true, false);
            hudScoreValue = Engine.Score;
            hudScore = Ui.Label(p, hudScoreValue.ToString(), 30, top + 66, 40, Color.white, true, false);
            Ui.Stroke(hudScore, Ui.Ink, 2f, 2.5f);
            hudHint = Ui.Label(p, HudHint(hudScoreValue), 30, top + 89, 10, Color.white, true, false);
            hudLeavesValue = Engine.Leaves;
            hudLeaves = LeafBalance(p, hudLeavesValue, 252, top, 72, 44, null);
            Ui.Panel(p, 241, top + 52, 85, 23, Ui.Smoke, 11);
            hudStreakValue = Engine.Streak;
            hudStreak = Ui.Label(p, L.Format("streak_format", hudStreakValue), 284, top + 68, 10, Color.white, true, true);
            if (Engine.Phase == Phase.Playing || Engine.Phase == Phase.Waiting)
                Ui.MakeButton(p, "", 334, top, 44, 44, false, () => { Engine.Pause(); dirty = true; }, "icon-pause", 17, 15, false, false, "yellow");
        }

        /// <summary>Updates the HUD numbers in place while flying, without rebuilding the screen.</summary>
        private void RefreshHud()
        {
            if (hudScore == null) return;
            if (Engine.Score != hudScoreValue)
            {
                hudScoreValue = Engine.Score;
                hudScore.text = hudScoreValue.ToString();
                hudHint.text = HudHint(hudScoreValue);
                if (!Wallet.ReducedMotion) scorePop = 1;
            }
            // The score swells briefly with every gate and settles back.
            if (scorePop > 0)
            {
                scorePop = Mathf.Max(0, scorePop - Time.unscaledDeltaTime * 5);
                float scale = 1 + .2f * scorePop * scorePop;
                hudScore.rectTransform.localScale = new Vector3(scale, scale, 1);
            }
            if (Engine.Leaves != hudLeavesValue)
            {
                hudLeavesValue = Engine.Leaves;
                hudLeaves.text = hudLeavesValue.ToString();
                if (!Wallet.ReducedMotion) leafPop = 1;
            }
            if (leafPop > 0)
            {
                leafPop = Mathf.Max(0, leafPop - Time.unscaledDeltaTime * 5);
                float scale = 1 + .25f * leafPop * leafPop;
                hudLeaves.rectTransform.localScale = new Vector3(scale, scale, 1);
            }
            if (Engine.Streak != hudStreakValue)
            {
                hudStreakValue = Engine.Streak;
                hudStreak.text = L.Format("streak_format", hudStreakValue);
            }
        }

        private void BuildWaiting()
        {
            Transform p = uiRoot;
            float y = top + 157;
            Ui.Panel(p, 68, y, 254, 94, Ui.Paper, 22);
            Ui.Paragraph(p, L.T(Engine.Continued ? "Продолжим? Коснись экрана" : "Коснись экрана"), 78, y + 34, 234, 20, Ui.Ink, true);
            Ui.Label(p, L.T("Каждое касание — прыжок вверх"), 195, y + 94 - 18, 12, Ui.Ink, false, true);
            // Something to fly for: the daily goal that is closest to done.
            DailyGoals.Goal goal = Engine.Continued ? null : Goals.Nearest;
            if (goal != null)
            {
                Ui.Panel(p, 68, y + 104, 254, 34, Ui.Paper, 17);
                Ui.Fitted(p, GoalLine(goal), 80, y + 104, 230, 34, 12, Ui.Ink, true);
            }
        }

        /// <summary>Shown between the pause screen and the flight: the game is still frozen and waits for a tap.</summary>
        private void BuildResumeHint()
        {
            Transform p = uiRoot;
            float y = top + 157;
            Ui.Panel(p, 68, y, 254, 74, Ui.Paper, 22);
            Ui.Paragraph(p, L.T("Продолжим? Коснись экрана"), 78, y + 34, 234, 20, Ui.Ink, true);
        }

        private void BuildPaused()
        {
            Transform p = uiRoot;
            Scrim();
            float y = H * .38f;
            Ui.Panel(p, 35, y - 45, 320, 255, Ui.Paper, 28);
            Ui.Label(p, L.T("Пауза"), 195, y, 29, Ui.Ink, true, true);
            Ui.MakeButton(p, L.T("Продолжить"), 57, y + 20, 276, 55, true, ResumeRun);
            Ui.MakeButton(p, L.T("Настройки"), 57, y + 85, 276, 48, false, OpenSettings);
            Ui.MakeButton(p, L.T("В главное меню"), 57, y + 143, 276, 48, false, OpenMenu);
        }

        private void BuildResults()
        {
            Transform p = uiRoot;
            Scrim();
            float y = Mathf.Max(top + 145, H * .25f);
            // The card is as tall as its buttons need: the two video offers are not always there.
            bool offerContinue = !Engine.Continued && !Engine.Doubled, offerDouble = Engine.Leaves > 0 && !Engine.Doubled;
            float cardBottom = y + 100 + (offerContinue ? 58 : 0) + (offerDouble ? 58 : 0) + 62 + 43 + 20;
            Ui.Panel(p, 26, y - 50, 338, Mathf.Min(H - bottom, cardBottom) - (y - 50), Ui.Paper, 28);
            // The header carries the best news of the attempt: a paid daily goal, a new record, or the usual line.
            if (unlockedLook != null) Ui.Fitted(p, L.T("НОВЫЙ ОБЛИК ОТКРЫТ!") + " · " + L.T(unlockedLook), 36, y - 32, 318, 20, 12, Ui.Coral, true);
            else if (goalReward > 0) Ui.Label(p, L.T("ЦЕЛЬ ДНЯ ВЫПОЛНЕНА") + " · +" + (goalReward + milestoneReward), 195, y - 17, 12, Ui.Coral, true, true);
            else if (milestoneReward > 0) Ui.Label(p, L.T("ДОСТИЖЕНИЕ!") + " · +" + milestoneReward, 195, y - 17, 12, Ui.Coral, true, true);
            else if (recordShown) Ui.Label(p, L.T("НОВЫЙ РЕКОРД!"), 195, y - 17, 12, Ui.Coral, true, true);
            else Ui.Label(p, L.T("ЕЩЁ ОДИН ПРЫЖОК?"), 195, y - 17, 12, Ui.Ink, true, true);
            Text final = Ui.Label(p, Engine.Score.ToString(), 195, y + 50, 62, Ui.Rgb(0xFFD23E), true, true);
            Ui.Stroke(final, Ui.Ink, 3.2f, 4f);
            Ui.Label(p, L.Format("best_format", Wallet.Best), 50, y + 81, 14, Ui.Ink, true, false);
            // Leaves of the run sit in a pill on the right, mirroring the record on the left.
            LeafBalance(p, Engine.Leaves * (Engine.Doubled ? 2 : 1), 268, y + 60, 72, 30, null);

            float cursor = y + 100;
            if (offerContinue)
            {
                // One continue per attempt, paid for with a rewarded video (free for No Ads owners).
                Ui.MakeButton(p, L.T(Wallet.NoAds() ? "Продолжить бесплатно" : "Продолжить · видео"), 48, cursor, 294, 48, false,
                    () => Ads.Reward(() => { Engine.ContinueRun(); dirty = true; }), null, 17, -1, false, false, "blue");
                cursor += 58;
            }
            if (offerDouble)
            {
                Ui.MakeButton(p, L.T(Wallet.NoAds() ? "Забрать ×2 листиков" : "Листики ×2 · видео"), 48, cursor, 294, 48, false,
                    () => Ads.Reward(() => { Wallet.Earn(Engine.DoubleRun()); dirty = true; }), "GoldenLeaf", 17, -1, false, false, "yellow");
                cursor += 58;
            }
            Ui.MakeButton(p, L.T("Ещё раз"), 48, cursor, 294, 52, true, () => Ads.Between(StartRun), null, 20).GetComponent<PressScale>().Breathe = true;
            cursor += 62;
            Ui.MakeButton(p, L.T("В главное меню"), 48, cursor, 294, 43, false, OpenMenu);
        }

        private void BuildGallery()
        {
            Transform p = uiRoot;
            Ui.Panel(p, 14, top, 362, 110, Ui.Paper, 22);
            Ui.Fitted(p, (galleryIndex + 1) + " / 14 · " + WorldName(GalleryWorld(galleryIndex)), 26, top + 8, 338, 34, 19, Ui.Ink, true);
            Ui.MakeButton(p, "", 26, top + 45, 65, 49, false, () => { galleryIndex = (galleryIndex + 13) % 14; dirty = true; }, "icon-prev", 17, -1, false, false, "yellow");
            Ui.MakeButton(p, L.T("Готово"), 119, top + 45, 152, 49, true, OpenMenu);
            Ui.MakeButton(p, "", 299, top + 45, 65, 49, false, () => { galleryIndex = (galleryIndex + 1) % 14; dirty = true; }, "icon-next", 17, -1, false, false, "yellow");
        }
    }
}
