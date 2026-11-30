using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Handles unscaled pop-up emergence animation, button selection hover/keyboard navigation
/// (W/S, Up/Down, R/Enter/Space/T/Esc) and subtle crimson vignette pulse for GameOverUI.
/// Kept in its own matching .cs file so Unity generates a valid MonoScript GUID.
/// </summary>
public class DeathOverlayController : MonoBehaviour
{
    public class DeathButtonEntry
    {
        public int Index;
        public RectTransform Rt;
        public Image BgImg;
        public Image IconImg;
        public Text TitleTxt;
        public Text SubtitleTxt;
        public Text KeyTxt;
        public Sprite NormalSpr;
        public Sprite HoverSpr;
        public Vector2 BaseAnchorMin;
        public Vector2 BaseAnchorMax;
        public float CurrentSlide;
        public float CurrentScale = 1f;
        public Action OnActivate;
    }

    private static readonly Color ColInkDark = new Color32(18, 8, 12, 255);
    private static readonly Color ColCyan = new Color32(0, 217, 255, 255);

    public RectTransform cardRt;
    public CanvasGroup canvasGroup;
    public Image shadeImg;

    private readonly List<DeathButtonEntry> _buttons = new List<DeathButtonEntry>();
    private int _selectedIndex;

    public void RegisterButton(DeathButtonEntry entry)
    {
        if (entry != null) _buttons.Add(entry);
    }

    public void SelectIndex(int index, bool playSound)
    {
        if (_buttons.Count == 0) return;
        int clamped = Mathf.Clamp(index, 0, _buttons.Count - 1);
        bool changed = _selectedIndex != clamped;
        _selectedIndex = clamped;

        if (playSound && changed && Application.isPlaying)
        {
            AudioManager.PlayUIClick();
        }

        ApplyAllButtonVisuals(instant: false);
    }

    public void ApplyAllButtonVisuals(bool instant)
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            if (b == null || b.BgImg == null) continue;
            bool selected = (i == _selectedIndex);

            b.BgImg.sprite = selected ? (b.HoverSpr ?? b.NormalSpr) : b.NormalSpr;
            if (b.TitleTxt != null) b.TitleTxt.color = selected ? Color.white : ColInkDark;
            if (b.SubtitleTxt != null) b.SubtitleTxt.color = selected ? new Color(1f, 0.92f, 0.94f, 0.95f) : new Color32(70, 22, 34, 235);
            if (b.KeyTxt != null) b.KeyTxt.color = selected ? ColCyan : new Color32(185, 0, 48, 255);
            if (b.IconImg != null) b.IconImg.color = selected ? Color.white : new Color32(215, 0, 56, 255);

            if (instant && b.Rt != null)
            {
                b.CurrentSlide = selected ? -0.012f : 0f;
                b.CurrentScale = selected ? 1.03f : 1f;
                b.Rt.anchorMin = b.BaseAnchorMin + new Vector2(b.CurrentSlide, 0f);
                b.Rt.anchorMax = b.BaseAnchorMax + new Vector2(b.CurrentSlide, 0f);
                b.Rt.localScale = new Vector3(b.CurrentScale, b.CurrentScale, 1f);
            }
        }
    }

    private void Start()
    {
        if (!Application.isPlaying)
        {
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (cardRt != null) cardRt.localScale = Vector3.one;
            ApplyAllButtonVisuals(instant: true);
            return;
        }

        ApplyAllButtonVisuals(instant: true);
        if (cardRt != null && canvasGroup != null)
        {
            StartCoroutine(AnimatePopUp());
        }
    }

    private IEnumerator AnimatePopUp()
    {
        float duration = 0.24f;
        float elapsed = 0f;
        canvasGroup.alpha = 0f;
        cardRt.localScale = new Vector3(0.68f, 0.68f, 1f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Ease-out back curve with punchy pop-in
            float c1 = 1.70158f;
            float c3 = c1 + 1f;
            float scale = 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);

            canvasGroup.alpha = Mathf.Lerp(0f, 1f, t * 1.6f);
            cardRt.localScale = new Vector3(scale, scale, 1f);
            yield return null;
        }

        canvasGroup.alpha = 1f;
        cardRt.localScale = Vector3.one;
    }

    private void Update()
    {
        if (!Application.isPlaying) return;

        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        // Subtle crimson backdrop breath
        if (shadeImg != null)
        {
            Color c = shadeImg.color;
            c.a = 0.76f + 0.04f * Mathf.Sin(t * 2.8f);
            shadeImg.color = c;
        }

        // Smooth hover/selection slide & scale
        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            if (b == null || b.Rt == null) continue;
            bool selected = (i == _selectedIndex);
            b.CurrentSlide = Mathf.Lerp(b.CurrentSlide, selected ? -0.012f : 0f, 18f * dt);
            b.CurrentScale = Mathf.Lerp(b.CurrentScale, selected ? 1.03f : 1.0f, 18f * dt);
            b.Rt.anchorMin = b.BaseAnchorMin + new Vector2(b.CurrentSlide, 0f);
            b.Rt.anchorMax = b.BaseAnchorMax + new Vector2(b.CurrentSlide, 0f);
            b.Rt.localScale = new Vector3(b.CurrentScale, b.CurrentScale, 1f);
        }

        // Keyboard navigation + hotkeys running during Time.timeScale == 0
        if (_buttons.Count > 0)
        {
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            {
                SelectIndex((_selectedIndex + 1) % _buttons.Count, playSound: true);
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                SelectIndex((_selectedIndex - 1 + _buttons.Count) % _buttons.Count, playSound: true);
            }
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            GameOverUI.Retry();
        }
        else if (Input.GetKeyDown(KeyCode.T))
        {
            GameOverUI.Restart();
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            GameOverUI.ReturnToMenu();
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            if (_selectedIndex >= 0 && _selectedIndex < _buttons.Count)
            {
                _buttons[_selectedIndex].OnActivate?.Invoke();
            }
            else
            {
                GameOverUI.Retry();
            }
        }
    }
}
