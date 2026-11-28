using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PipHop
{
    public struct DialogButton
    {
        public string Label;
        public Action Action;
        public bool Primary;

        public DialogButton(string label, Action action, bool primary = false)
        {
            Label = label;
            Action = action;
            Primary = primary;
        }
    }

    /// <summary>Modal alerts, the settings list and toasts (replacements for AlertDialog and Toast).</summary>
    public sealed class Dialogs
    {
        private sealed class Open
        {
            public GameObject Root;
            public Action Dismissed;
        }

        private readonly RectTransform layer;
        private readonly List<Open> stack = new List<Open>();
        private const float ToastTime = 3.5f;
        private GameObject toast;
        private CanvasGroup toastGroup;
        private float toastLeft;

        public Dialogs(RectTransform layer) { this.layer = layer; }

        public bool IsOpen { get { return stack.Count > 0; } }

        private float Height { get { return layer.rect.height > 0 ? layer.rect.height : 844; } }

        /// <summary>Title, text and a column of buttons. Any button (or Back) closes the dialog, then runs its action.</summary>
        public void Alert(string title, string message, Action dismissed, params DialogButton[] buttons)
        {
            const float width = 330, left = 30, inner = width - 48;
            Open open = Begin(dismissed);
            RectTransform card = Ui.Box("Card", open.Root.transform, left, 0, width, 100);
            RectTransform panel = Ui.Panel(card, 0, 0, width, 100, Ui.Paper, 28).rectTransform;
            float y = 24;
            if (!string.IsNullOrEmpty(title)) y = Ui.Paragraph(card, title, 24, y + 20, inner, 19, Ui.Ink, false, true) + 2;
            if (!string.IsNullOrEmpty(message)) y = Ui.Paragraph(card, message, 24, y + 15, inner, 15, Ui.Ink, false) + 4;
            foreach (DialogButton button in buttons)
            {
                Action action = button.Action;
                Ui.MakeButton(card, button.Label, 20, y, width - 40, 46, button.Primary, () => Close(open, action));
                y += 54;
            }
            y += 12;
            float top = Mathf.Max(20, (Height - y) / 2);
            Ui.Place(card, left, top, width, y);
            panel.sizeDelta = new Vector2(width, y);
            Present(open, card, panel.GetComponent<Image>());
        }

        /// <summary>A list of choices (the settings sheet). Picking a row closes the dialog and reports its index.</summary>
        public void Choose(string title, string[] items, Action<int> picked, string closeLabel)
        {
            const float width = 340, left = 25;
            Open open = Begin(null);
            float total = 64 + items.Length * 46 + 66, top = Mathf.Max(16, (Height - total) / 2);
            RectTransform card = Ui.Box("Card", open.Root.transform, left, top, width, total);
            Image panel = Ui.Panel(card, 0, 0, width, total, Ui.Paper, 28);
            Ui.Label(card, title, 26, 42, 22, Ui.Ink, true, false);
            float y = 64;
            for (int i = 0; i < items.Length; i++)
            {
                int index = i;
                Ui.MakeButton(card, items[i], 16, y, width - 32, 40, false, () => Close(open, () => picked(index)), null, 15, 14, true);
                y += 46;
            }
            Ui.MakeButton(card, closeLabel, 16, y + 6, width - 32, 46, true, () => Close(open, null));
            Present(open, card, panel);
        }

        /// <summary>
        /// Finishes a dialog: the card swallows taps, a tap on the dimmed area outside it cancels the dialog
        /// exactly like Back, and the whole thing fades in.
        /// </summary>
        private void Present(Open open, RectTransform card, Image panel)
        {
            panel.raycastTarget = true;
            Button outside = open.Root.AddComponent<Button>();
            outside.transition = Selectable.Transition.None;
            outside.onClick.AddListener(() => Close(open, null));
            Ui.CenterPivot(card);
            open.Root.AddComponent<PopIn>().Card = card;
        }

        private Open Begin(Action dismissed)
        {
            Open open = new Open();
            RectTransform root = Ui.Stretch("Dialog", layer);
            Image scrim = root.gameObject.AddComponent<Image>();
            scrim.color = new Color(0, 0, 0, .45f);
            open.Root = root.gameObject;
            open.Dismissed = dismissed;
            stack.Add(open);
            return open;
        }

        private void Close(Open open, Action then)
        {
            if (!stack.Remove(open)) return;
            UnityEngine.Object.Destroy(open.Root);
            if (then != null) then();
            if (open.Dismissed != null) open.Dismissed();
            GameApp.Instance.Invalidate();
        }

        /// <summary>Closes the top dialog as if it had been cancelled. Returns false when none is open.</summary>
        public bool Back()
        {
            if (stack.Count == 0) return false;
            Close(stack[stack.Count - 1], null);
            return true;
        }

        public void Toast(string message)
        {
            if (toast != null) UnityEngine.Object.Destroy(toast);
            const float width = 330, left = 30;
            RectTransform root = Ui.Box("Toast", layer, left, 0, width, 60);
            Image panel = Ui.Panel(root, 0, 0, width, 60, new Color(.12f, .2f, .14f, .94f), 18);
            float bottom = Ui.Paragraph(root, message, 18, 27, width - 36, 14, Color.white, true) - 4;
            panel.rectTransform.sizeDelta = new Vector2(width, bottom);
            Ui.Place(root, left, Height - bottom - 120, width, bottom);
            toast = root.gameObject;
            toastGroup = toast.AddComponent<CanvasGroup>();
            toastGroup.blocksRaycasts = false;
            toastGroup.alpha = GameApp.ReducedMotion ? 1 : 0;
            toastLeft = ToastTime;
        }

        public void Tick(float dt)
        {
            if (toast == null) return;
            toastLeft -= dt;
            if (!GameApp.ReducedMotion) toastGroup.alpha = Mathf.Clamp01(Mathf.Min((ToastTime - toastLeft) / .18f, toastLeft / .3f));
            if (toastLeft <= 0)
            {
                UnityEngine.Object.Destroy(toast);
                toast = null;
            }
        }
    }
}
