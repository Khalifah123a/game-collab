using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Hand-Drawn Crimson OS Death Screen ("Die Scene") showcasing UI_UX/Death assets:
/// - Death_Box OS window frame with FATAL_ERROR titlebar & clickable X button
/// - UI_Death_1 hatched red header banner with SINYAL TERPUTUS glitch/wave polish
/// - UI_Death_2 hatched red portrait & telemetry panel (animated fallen courier + run stats)
/// - 3 Death_Button / Death_Button_Hover action buttons (RETRY, RESTART, MENU)
/// Preserves Edit Mode preview ([ExecuteAlways]), RebuildUI(), Show(), Retry(), Restart(), ReturnToMenu(), DestroyOverlay().
/// </summary>
[ExecuteAlways]
public class GameOverUI : MonoBehaviour
{
    private static GameObject activeOverlay;

    private static readonly Color ColInkDark = new Color32(18, 8, 12, 255);
    private static readonly Color ColElectricCyan = new Color32(0, 217, 255, 255);
    private static readonly Color ColCrimson = new Color32(255, 0, 66, 255);
    private static readonly Color ColNeonMint = new Color32(54, 245, 155, 255);

    private void OnEnable()
    {
        if (!Application.isPlaying)
        {
            Show();
        }
    }

    private void OnDisable()
    {
        if (!Application.isPlaying)
        {
            DestroyOverlay();
        }
    }

    private void Start()
    {
        if (Application.isPlaying && activeOverlay == null)
        {
            Show();
        }
    }

    private void OnDestroy()
    {
        DestroyOverlay();
    }

    public void RebuildUI()
    {
        DestroyOverlay();
        Show();
    }

    public static void Show()
    {
        if (activeOverlay != null) return;

        var stale = GameObject.Find("DeathOverlay");
        while (stale != null)
        {
            if (Application.isPlaying)
            {
                stale.name = "DeathOverlay_Destroyed";
                UnityEngine.Object.Destroy(stale);
                break;
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(stale);
                stale = GameObject.Find("DeathOverlay");
            }
        }

        if (Application.isPlaying)
        {
            AudioManager.SetMuffled(true);
        }

        // Load UI_UX/Death assets
        var sprDeathBox = Resources.Load<Sprite>("UI_UX/Death/Death_Box");
        var sprDeathBtn = Resources.Load<Sprite>("UI_UX/Death/Death_Button");
        var sprDeathBtnHover = Resources.Load<Sprite>("UI_UX/Death/Death_Button_Hover");
        var sprDeath1 = Resources.Load<Sprite>("UI_UX/Death/UI_Death_1");
        var sprDeath2 = Resources.Load<Sprite>("UI_UX/Death/UI_Death_2");

        activeOverlay = new GameObject("DeathOverlay");
        activeOverlay.hideFlags = HideFlags.DontSave;
        var canvas = activeOverlay.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = activeOverlay.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        activeOverlay.AddComponent<GraphicRaycaster>();
        DeathOverlayController controller = null;
        if (Application.isPlaying)
        {
            controller = activeOverlay.AddComponent<DeathOverlayController>();
            controller.hideFlags = HideFlags.DontSave;
        }

        // 1. Deep crimson-tinted backdrop keeping frozen gameplay visible + top/bottom hazard lines
        var shadeImg = CreateFlatRect(
            activeOverlay.transform,
            "DeathSceneShade",
            Vector2.zero,
            Vector2.one,
            new Color(0.05f, 0.01f, 0.02f, 0.78f));
        shadeImg.raycastTarget = true;
        if (controller != null) controller.shadeImg = shadeImg;

        CreateFlatRect(activeOverlay.transform, "HazardLineTop", new Vector2(0f, 0.992f), Vector2.one, ColCrimson);
        CreateFlatRect(activeOverlay.transform, "HazardLineBot", Vector2.zero, new Vector2(1f, 0.008f), ColCrimson);

        // 2. Main OS Death_Box Window (1220x754 proportional frame)
        var cardGo = new GameObject("DeathCard", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        cardGo.transform.SetParent(activeOverlay.transform, false);
        var cardRt = cardGo.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(1220f, 754f);

        var cardImg = cardGo.GetComponent<Image>();
        cardImg.sprite = sprDeathBox
                         ?? PixelUIKit.GetSteppedSprite("death_box_fb", 64, 64, new Color32(14, 10, 18, 250), ColCrimson, Color.black, 4, 12);
        cardImg.preserveAspect = false;
        cardImg.color = Color.white;
        AttachEdgeWave(cardGo, ampY: 2.0f, ampX: 1.3f, topStart: 0.92f, botEnd: 0.05f, sideW: 0.03f, phase: 0.3f);

        if (controller != null)
        {
            controller.cardRt = cardRt;
            controller.canvasGroup = cardGo.GetComponent<CanvasGroup>();
        }

        // Top Crimson Titlebar text (cleanly clear of - [] X buttons at 0.846..0.982)
        PixelUIKit.CreatePixelLabel(
            cardGo.transform,
            "OSTitleBarLabel",
            "FATAL_ERROR // PACKET_COURIER_OS  [SIGNAL_TERMINATED]",
            new Vector2(0.030f, 0.910f),
            new Vector2(0.820f, 0.988f),
            16,
            Color.white,
            TextAnchor.MiddleLeft,
            true);

        // Transparent clickable hitbox over top-right 'X' window icon
        var closeGo = new GameObject("WindowCloseHotspot", typeof(RectTransform), typeof(Image), typeof(Button));
        closeGo.transform.SetParent(cardGo.transform, false);
        var closeRt = closeGo.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(0.935f, 0.910f);
        closeRt.anchorMax = new Vector2(0.985f, 0.988f);
        closeRt.offsetMin = Vector2.zero;
        closeRt.offsetMax = Vector2.zero;
        var closeImg = closeGo.GetComponent<Image>();
        closeImg.color = new Color(0f, 0f, 0f, 0f);
        closeImg.raycastTarget = true;
        var closeBtn = closeGo.GetComponent<Button>();
        closeBtn.transition = Selectable.Transition.None;
        closeBtn.onClick.AddListener(ReturnToMenu);

        // 3. Header Ribbon (UI_Death_1 hatched banner with white jagged edge)
        var headerBanner = CreateSpriteBox(
            cardGo.transform,
            "HeaderBanner_UI_Death_1",
            new Vector2(0.035f, 0.710f),
            new Vector2(0.965f, 0.892f),
            sprDeath1 ?? PixelUIKit.GetSteppedSprite("d1_fb", 64, 32, new Color32(180, 14, 42, 245), Color.white, Color.black, 3, 8),
            Color.white);
        headerBanner.preserveAspect = false;
        AttachEdgeWave(headerBanner.gameObject, ampY: 2.6f, ampX: 1.6f, topStart: 0.78f, botEnd: 0.22f, sideW: 0.05f, phase: 1.2f);
        var hdrGlitch = headerBanner.gameObject.AddComponent<UIGlitchSliceEffect>();
        hdrGlitch.continuousShimmer = true;
        hdrGlitch.sliceCount = 10;
        hdrGlitch.maxHorizontalTear = 16f;
        if (Application.isPlaying) hdrGlitch.TriggerBurst(0.28f, 1.35f);

        PixelUIKit.CreatePixelLabel(
            headerBanner.transform,
            "TitleShadow",
            "SINYAL TERPUTUS",
            new Vector2(0.098f, 0.36f),
            new Vector2(0.918f, 0.86f),
            42,
            new Color(0f, 0f, 0f, 0.55f),
            TextAnchor.MiddleCenter,
            false);

        PixelUIKit.CreatePixelLabel(
            headerBanner.transform,
            "SignalTerminated",
            "SINYAL TERPUTUS",
            new Vector2(0.095f, 0.39f),
            new Vector2(0.915f, 0.89f),
            42,
            Color.white,
            TextAnchor.MiddleCenter,
            false);

        PixelUIKit.CreatePixelLabel(
            headerBanner.transform,
            "SubHeader",
            "Paket gagal terkirim  •  Kurir K-01 offline",
            new Vector2(0.10f, 0.12f),
            new Vector2(0.90f, 0.39f),
            16,
            new Color(1f, 0.96f, 0.86f, 1f),
            TextAnchor.MiddleCenter,
            true);

        // Gather live telemetry from GameManager
        var gm = GameManager.Instance;
        int world = gm != null ? gm.currentWorldIndex + 1 : 1;
        int segment = gm != null ? gm.currentSegmentIndex + 1 : 1;
        int bits = gm != null ? gm.dataBitsCollectedThisRun : 0;
        bool hasCp = gm != null && gm.hasCheckpoint;
        string worldName = WorldRules.Title(world - 1).ToUpperInvariant();

        // 4. Left Portrait & Debrief Card (UI_Death_2 red hatched panel)
        var leftCard = CreateSpriteBox(
            cardGo.transform,
            "PortraitCard_UI_Death_2",
            new Vector2(0.045f, 0.075f),
            new Vector2(0.380f, 0.690f),
            sprDeath2 ?? PixelUIKit.GetSteppedSprite("d2_fb", 48, 64, new Color32(180, 14, 42, 245), Color.white, Color.black, 3, 8),
            Color.white);
        leftCard.preserveAspect = false;
        AttachEdgeWave(leftCard.gameObject, ampY: 2.4f, ampX: 1.5f, topStart: 0.82f, botEnd: 0.18f, sideW: 0.06f, phase: 2.1f);

        // Dark inner viewport inside UI_Death_2 for the animated fallen courier
        var viewportBox = CreateFlatRect(
            leftCard.transform,
            "FallenCourierInset",
            new Vector2(0.13f, 0.36f),
            new Vector2(0.87f, 0.87f),
            new Color32(12, 8, 14, 225));
        CreateFlatRect(viewportBox.transform, "TopBorder", new Vector2(0f, 0.96f), Vector2.one, ColCrimson);
        CreateFlatRect(viewportBox.transform, "FloorLine", new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.20f), ColCrimson);

        var dead1 = Resources.Load<Sprite>("PlayerSprites/death1");
        var dead2 = Resources.Load<Sprite>("PlayerSprites/death2");
        var fallbackChibi = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_1");
        var skullSprite = PixelUIKit.GetCorruptLogo();

        var deadImg = CreateSpriteBox(
            viewportBox.transform,
            "DeadCourierSprite",
            new Vector2(0.12f, 0.24f),
            new Vector2(0.58f, 0.88f),
            dead2 != null ? dead2 : (dead1 ?? fallbackChibi ?? skullSprite),
            Color.white);
        if (dead1 != null && dead2 != null && Application.isPlaying)
        {
            var anim = deadImg.gameObject.AddComponent<PixelSpriteAnimator>();
            anim.hideFlags = HideFlags.DontSave;
            anim.targetImage = deadImg;
            anim.frames = new[] { dead1, dead2 };
            anim.framesPerSecond = 2.5f;
        }

        CreateSpriteBox(
            viewportBox.transform,
            "CorruptSkullBadge",
            new Vector2(0.60f, 0.36f),
            new Vector2(0.88f, 0.78f),
            skullSprite,
            Color.white);

        PixelUIKit.CreatePixelLabel(
            viewportBox.transform,
            "CourierOfflineCap",
            "K-01 // OFFLINE",
            new Vector2(0.06f, 0.02f),
            new Vector2(0.94f, 0.15f),
            13,
            Color.white,
            TextAnchor.MiddleCenter,
            true);

        // Dark translucent telemetry block at bottom of UI_Death_2 (high contrast over red hatching)
        var statPlate = CreateFlatRect(
            leftCard.transform,
            "TelemetryPlate",
            new Vector2(0.11f, 0.09f),
            new Vector2(0.89f, 0.34f),
            new Color32(10, 6, 12, 215));
        CreateFlatRect(statPlate.transform, "TopAccent", new Vector2(0f, 0.94f), Vector2.one, ColElectricCyan);

        PixelUIKit.CreatePixelLabel(
            statPlate.transform,
            "RowWorld",
            $"WORLD 0{world} // {worldName} S{segment}",
            new Vector2(0.06f, 0.62f),
            new Vector2(0.94f, 0.92f),
            13,
            Color.white,
            TextAnchor.MiddleLeft,
            true);
        PixelUIKit.CreatePixelLabel(
            statPlate.transform,
            "RowBits",
            $"DATA BITS: {bits:N0} DB (AMAN)",
            new Vector2(0.06f, 0.32f),
            new Vector2(0.94f, 0.62f),
            13,
            ColElectricCyan,
            TextAnchor.MiddleLeft,
            true);
        PixelUIKit.CreatePixelLabel(
            statPlate.transform,
            "RowCheckpoint",
            $"CHECKPOINT: {(hasCp ? "TERHUBUNG" : "AWAL STAGE")}",
            new Vector2(0.06f, 0.04f),
            new Vector2(0.94f, 0.32f),
            13,
            hasCp ? ColNeonMint : new Color32(255, 196, 84, 255),
            TextAnchor.MiddleLeft,
            true);

        // 5. Right Action Stack (3 Hand-Drawn Death_Button / Death_Button_Hover Buttons)
        PixelUIKit.CreatePixelLabel(
            cardGo.transform,
            "RecoveryHeader",
            "PILIH PROTOKOL PEMULIHAN",
            new Vector2(0.415f, 0.648f),
            new Vector2(0.945f, 0.695f),
            15,
            ColElectricCyan,
            TextAnchor.MiddleLeft,
            true);

        Sprite fbNorm = PixelUIKit.GetSteppedSprite("dbtn_fb", 64, 32, Color.white, ColCrimson, ColCrimson, 3, 8);
        Sprite fbHover = PixelUIKit.GetSteppedSprite("dbtn_h_fb", 64, 32, ColCrimson, ColElectricCyan, ColElectricCyan, 3, 8);

        AddDeathActionButton(
            cardGo.transform,
            controller,
            index: 0,
            name: "DeathBtn_Retry",
            normalSpr: sprDeathBtn ?? fbNorm,
            hoverSpr: sprDeathBtnHover ?? fbHover,
            iconName: "retry",
            title: "RETRY CHECKPOINT",
            subtitle: "Lanjut dari checkpoint terakhir",
            keyHint: "[R / ENTER]",
            aMin: new Vector2(0.408f, 0.475f),
            aMax: new Vector2(0.952f, 0.635f),
            onActivate: Retry);

        AddDeathActionButton(
            cardGo.transform,
            controller,
            index: 1,
            name: "DeathBtn_Restart",
            normalSpr: sprDeathBtn ?? fbNorm,
            hoverSpr: sprDeathBtnHover ?? fbHover,
            iconName: "restart",
            title: "RESTART SEGMENT",
            subtitle: "Ulang stage dari titik awal",
            keyHint: "[T]",
            aMin: new Vector2(0.408f, 0.285f),
            aMax: new Vector2(0.952f, 0.445f),
            onActivate: Restart);

        AddDeathActionButton(
            cardGo.transform,
            controller,
            index: 2,
            name: "DeathBtn_Menu",
            normalSpr: sprDeathBtn ?? fbNorm,
            hoverSpr: sprDeathBtnHover ?? fbHover,
            iconName: "home",
            title: "RETURN TO MENU",
            subtitle: "Kembali ke layar utama",
            keyHint: "[ESC]",
            aMin: new Vector2(0.408f, 0.095f),
            aMax: new Vector2(0.952f, 0.255f),
            onActivate: ReturnToMenu);

        if (controller != null)
        {
            controller.SelectIndex(0, playSound: false);
        }

        if (Application.isPlaying)
        {
            AudioManager.PlayDeath();
            AudioManager.PlayUIOpen();
        }

        MenuUI.MarkDontSaveRecursively(activeOverlay);
    }

    private static void AddDeathActionButton(
        Transform parent,
        DeathOverlayController controller,
        int index,
        string name,
        Sprite normalSpr,
        Sprite hoverSpr,
        string iconName,
        string title,
        string subtitle,
        string keyHint,
        Vector2 aMin,
        Vector2 aMax,
        Action onActivate)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var bgImg = go.GetComponent<Image>();
        bgImg.sprite = index == 0 ? (hoverSpr ?? normalSpr) : normalSpr;
        bgImg.preserveAspect = false;
        bgImg.color = Color.white;
        bgImg.raycastTarget = true;

        // Safe white interior bounds inside Death_Button (x: 0.065..0.945, y: 0.165..0.775)
        var iconImg = CreateSpriteBox(
            go.transform,
            "Icon",
            new Vector2(0.072f, 0.24f),
            new Vector2(0.155f, 0.72f),
            PixelUIKit.GetIcon(iconName),
            index == 0 ? Color.white : ColCrimson);

        var titleTxt = PixelUIKit.CreatePixelLabel(
            go.transform,
            "Title",
            title,
            new Vector2(0.175f, 0.42f),
            new Vector2(0.735f, 0.78f),
            24,
            index == 0 ? Color.white : ColInkDark,
            TextAnchor.MiddleLeft,
            false);

        var subTxt = PixelUIKit.CreatePixelLabel(
            go.transform,
            "Subtitle",
            subtitle,
            new Vector2(0.175f, 0.17f),
            new Vector2(0.735f, 0.43f),
            13,
            index == 0 ? new Color(1f, 0.92f, 0.94f, 0.95f) : new Color32(70, 22, 34, 235),
            TextAnchor.MiddleLeft,
            true);

        var keyTxt = PixelUIKit.CreatePixelLabel(
            go.transform,
            "KeyHint",
            keyHint,
            new Vector2(0.740f, 0.19f),
            new Vector2(0.940f, 0.76f),
            15,
            index == 0 ? ColElectricCyan : new Color32(185, 0, 48, 255),
            TextAnchor.MiddleRight,
            true);

        var btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.targetGraphic = bgImg;
        btn.onClick.AddListener(() => onActivate?.Invoke());

        if (controller != null)
        {
            controller.RegisterButton(new DeathOverlayController.DeathButtonEntry
            {
                Index = index,
                Rt = rt,
                BgImg = bgImg,
                IconImg = iconImg,
                TitleTxt = titleTxt,
                SubtitleTxt = subTxt,
                KeyTxt = keyTxt,
                NormalSpr = normalSpr,
                HoverSpr = hoverSpr,
                BaseAnchorMin = aMin,
                BaseAnchorMax = aMax,
                OnActivate = onActivate
            });

            var trigger = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            int captured = index;
            enter.callback.AddListener(_ => controller.SelectIndex(captured, playSound: true));
            trigger.triggers.Add(enter);
        }
    }

    private static void AttachEdgeWave(GameObject go, float ampY, float ampX, float topStart, float botEnd, float sideW, float phase)
    {
        var wave = go.AddComponent<UIWaterWaveEffect>();
        wave.edgeOnly = true;
        wave.segmentsX = 28;
        wave.segmentsY = 8;
        wave.amplitudeY = ampY;
        wave.amplitudeX = ampX;
        wave.frequencyX = 14f;
        wave.frequencyY = 6.5f;
        wave.waveSpeed = 2.4f;
        wave.phaseOffset = phase;
        wave.topEdgeStart = topStart;
        wave.bottomEdgeEnd = botEnd;
        wave.sideEdgeWidth = sideW;
    }

    private static Image CreateFlatRect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static Image CreateSpriteBox(Transform parent, string name, Vector2 aMin, Vector2 aMax, Sprite sprite, Color tint)
    {
        var img = CreateFlatRect(parent, name, aMin, aMax, tint);
        img.sprite = sprite;
        img.preserveAspect = true;
        return img;
    }

    public static void Retry()
    {
        if (Application.isPlaying) AudioManager.PlayUIClick();
        DestroyOverlay();
        Time.timeScale = 1;
        GameManager.Instance?.RetrySegment();
    }

    public static void Restart()
    {
        if (Application.isPlaying) AudioManager.PlayUIClick();
        DestroyOverlay();
        Time.timeScale = 1;
        var gm = GameManager.Instance;
        if (gm != null)
        {
            gm.hasCheckpoint = false;
            gm.RetrySegment();
        }
    }

    public static void ReturnToMenu()
    {
        if (Application.isPlaying) AudioManager.PlayUIClick();
        DestroyOverlay();
        Time.timeScale = 1;
        GameManager.Instance?.ReturnToMenu();
    }

    public static void DestroyOverlay()
    {
        if (activeOverlay != null)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(activeOverlay);
            else UnityEngine.Object.DestroyImmediate(activeOverlay);
        }
        activeOverlay = null;
        if (Application.isPlaying)
        {
            AudioManager.SetMuffled(false);
        }
    }
}
