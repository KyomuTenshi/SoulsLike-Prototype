using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AshenMenu
{
    /// <summary>A vertical (or horizontal) list of <see cref="MenuItem"/>s with keyboard/gamepad/mouse navigation.</summary>
    public class MenuList : MonoBehaviour
    {
        public List<MenuItem> items = new List<MenuItem>();
        public bool horizontal;
        public bool wrap = true;
        [Tooltip("Delay between items when the list plays its intro.")]
        public float introStagger = 0.07f;
        public float introSlide = 26f;

        public int Index { get; private set; } = -1;
        public bool IsActive { get; private set; }
        public MenuItem Current => Index >= 0 && Index < items.Count ? items[Index] : null;

        public event Action<MenuItem> SelectionChanged;
        public Action onCancel;

        readonly Dictionary<MenuItem, Vector2> home = new Dictionary<MenuItem, Vector2>();
        readonly List<Coroutine> introRoutines = new List<Coroutine>();

        Coroutine introMaster;

        /// <summary>Starts (or restarts) the staggered intro.</summary>
        public void Intro(float delay = 0f)
        {
            if (introMaster != null) StopCoroutine(introMaster);
            introMaster = StartCoroutine(PlayIntro(delay));
        }

        void StopIntro()
        {
            foreach (var c in introRoutines) if (c != null) StopCoroutine(c);
            introRoutines.Clear();
            foreach (var it in items) if (it != null) ((RectTransform)it.transform).anchoredPosition = Home(it);
        }

        void Awake()
        {
            foreach (var it in items)
            {
                if (it == null) continue;
                it.owner = this;
                home[it] = ((RectTransform)it.transform).anchoredPosition;
            }
        }

        /// <summary>Moves an item and records the new position as its resting place for intro animations.</summary>
        public void SetHome(MenuItem it, Vector2 position)
        {
            home[it] = position;
            ((RectTransform)it.transform).anchoredPosition = position;
        }

        public void SetHomeX(MenuItem it, float x)
        {
            var p = Home(it); p.x = x; SetHome(it, p);
        }

        Vector2 Home(MenuItem it)
        {
            if (!home.TryGetValue(it, out var p)) { p = ((RectTransform)it.transform).anchoredPosition; home[it] = p; }
            return p;
        }

        public MenuItem Find(string id) => items.Find(i => i != null && i.id == id);

        public void Activate(int index = -1)
        {
            foreach (var it in items) if (it != null) it.owner = this;
            IsActive = true;
            int target = index >= 0 ? index : (Index >= 0 ? Index : FirstInteractable());
            Select(target, false, true);
        }

        public void Deactivate()
        {
            IsActive = false;
        }

        public void ClearSelection()
        {
            foreach (var it in items) if (it != null) it.SetSelected(false);
        }

        int FirstInteractable()
        {
            for (int i = 0; i < items.Count; i++) if (items[i] != null && items[i].Interactable) return i;
            return 0;
        }

        public void Select(int index, bool playSound = true, bool force = false)
        {
            if (items.Count == 0) return;
            index = Mathf.Clamp(index, 0, items.Count - 1);
            if (index == Index && !force)
            {
                if (Current != null && !Current.Selected) Current.SetSelected(true);
                return;
            }
            for (int i = 0; i < items.Count; i++)
                if (items[i] != null) items[i].SetSelected(i == index);
            bool changed = index != Index;
            Index = index;
            if (playSound && changed) MenuAudio.Play(Sfx.Move, 0.8f);
            SelectionChanged?.Invoke(Current);
        }

        public void SelectItem(MenuItem item, bool playSound)
        {
            int i = items.IndexOf(item);
            if (i >= 0 && i != Index) Select(i, playSound);
        }

        void Step(int delta)
        {
            if (items.Count == 0) return;
            int i = Index;
            for (int guard = 0; guard < items.Count; guard++)
            {
                i += delta;
                if (i < 0) { if (!wrap) return; i = items.Count - 1; }
                if (i >= items.Count) { if (!wrap) return; i = 0; }
                if (items[i] != null && items[i].Interactable && items[i].gameObject.activeInHierarchy) { Select(i); return; }
            }
        }

        public void SubmitCurrent()
        {
            var cur = Current;
            if (cur == null || !cur.Interactable) return;
            if (cur.onSubmit != null) cur.onSubmit();
        }

        /// <summary>Processes this frame's input. Returns true if something was consumed.</summary>
        public bool HandleInput()
        {
            if (!IsActive) return false;
            var nav = MenuInput.Navigate;
            if (horizontal)
            {
                if (nav.x != 0) { Step(nav.x); return true; }
            }
            else
            {
                if (nav.y != 0) { Step(-nav.y); return true; }
                if (nav.x != 0 && Current != null && Current.onAdjust != null)
                {
                    Current.onAdjust(nav.x);
                    MenuAudio.Play(Sfx.Tick, 0.9f);
                    return true;
                }
            }
            if (MenuInput.Submit)
            {
                MenuInput.Consume();
                if (Current != null && Current.onSubmit != null) SubmitCurrent();
                else if (Current != null && Current.onAdjust != null) { Current.onAdjust(1); MenuAudio.Play(Sfx.Tick, 0.9f); }
                return true;
            }
            if (MenuInput.Cancel && onCancel != null)
            {
                MenuInput.Consume();
                onCancel();
                return true;
            }
            return false;
        }

        /// <summary>Fades the items in one after another with a short slide from the left.</summary>
        public IEnumerator PlayIntro(float delay = 0f)
        {
            StopIntro();
            var groups = new List<CanvasGroup>();
            var bases = new List<Vector2>();
            foreach (var it in items)
            {
                if (it == null) continue;
                var cg = it.GetComponent<CanvasGroup>();
                if (cg == null) cg = it.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                cg.blocksRaycasts = true;
                groups.Add(cg);
                bases.Add(Home(it));
            }
            if (delay > 0f) yield return Tween.Wait(delay);
            for (int i = 0; i < groups.Count; i++)
            {
                var cg = groups[i];
                var rt = (RectTransform)cg.transform;
                var basePos = bases[i];
                var from = basePos + new Vector2(horizontal ? 0f : -introSlide, horizontal ? -introSlide * 0.5f : 0f);
                introRoutines.Add(StartCoroutine(Tween.Run(0.55f, k =>
                {
                    cg.alpha = k;
                    rt.anchoredPosition = Vector2.LerpUnclamped(from, basePos, k);
                })));
                yield return Tween.Wait(introStagger);
            }
        }

        public IEnumerator PlayOutro(float duration = 0.25f)
        {
            if (introMaster != null) { StopCoroutine(introMaster); introMaster = null; }
            StopIntro();
            var groups = new List<CanvasGroup>();
            foreach (var it in items)
            {
                if (it == null) continue;
                var cg = it.GetComponent<CanvasGroup>();
                if (cg == null) cg = it.gameObject.AddComponent<CanvasGroup>();
                groups.Add(cg);
            }
            float[] from = new float[groups.Count];
            for (int i = 0; i < groups.Count; i++) { from[i] = groups[i].alpha; groups[i].blocksRaycasts = false; }
            yield return Tween.Run(duration, k => { for (int i = 0; i < groups.Count; i++) groups[i].alpha = from[i] * (1f - k); }, Tween.EaseInOutSine);
        }

        public void SetVisibleInstant(bool visible)
        {
            if (introMaster != null) { StopCoroutine(introMaster); introMaster = null; }
            StopIntro();
            foreach (var it in items)
            {
                if (it == null) continue;
                var cg = it.GetComponent<CanvasGroup>();
                if (cg == null) cg = it.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = visible ? 1f : 0f;
                cg.blocksRaycasts = visible;
            }
        }
    }
}
