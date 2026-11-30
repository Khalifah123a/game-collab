using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Handcrafted Cyberpunk Loading Screen showcasing UI_UX/Loading sprites:
/// animated Chibi Courier gliding across an energized 3-frame pixel data cable
/// between two Server racks, framed by Info_2 top banner, Info_1 TCP log console,
/// Footer bar, dimmed LevelSelect key art, and a rotating Spinning_Disc reticle.
/// </summary>
public class PacketCourierLoadingScreen : MonoBehaviour
{
    private static PacketCourierLoadingScreen _instance;

    private static readonly Color ColInkDark = new Color32(0, 22, 34, 255);
    private static readonly Color ColElectricCyan = new Color32(0, 217, 255, 255);
    private static readonly Color ColNeonMint = new Color32(54, 245, 155, 255);

    private static readonly string[] LoadingTips =
    {
        "TIP // Tekan [Left Shift] di udara untuk Dash menembus rintangan laser.",
        "TIP // [Q] atau [Klik Kanan] melakukan Parry pada proyektil musuh.",
        "TIP // Kumpulkan DataBits di stage untuk upgrade Overclock di Hub.",
        "TIP // Tahan arah ke dinding saat di udara untuk Wall Cling otomatis."
    };

    private Canvas _canvas;
    private CanvasGroup _canvasGroup;
    private RectTransform _discRt;
    private RectTransform _courierRt;
    private Image _courierImage;
    private Image _cableBgImage;
    private Image _cableFillImage;
    private Text _headerText;
    private Text _subHeaderText;
    private Text _serverOriginText;
    private Text _serverDestText;
    private Text _logConsole;
    private Text _progressPercentText;
    private Text _footerTipText;
    private Image _progressBarFill;

    private Sprite[] _chibiFrames;
    private Sprite[] _cableFrames;
    private Sprite _serverSprite;
    private Sprite _bgArtSprite;
    private Sprite _info1Sprite;
    private Sprite _info2Sprite;
    private Sprite _footerSprite;
    private Sprite _discSprite;

    private int _chibiFrameIdx;
    private float _chibiTimer;
    private int _cableFrameIdx;
    private float _cableTimer;
    private int _tipIndex;

    private readonly List<string> _consoleLines = new List<string>();

    public static void LoadScene(string sceneName, string originName = null, string destName = null)
    {
        if (!Application.isPlaying)
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        var screen = Ensure();
        if (!screen.gameObject.activeSelf) screen.gameObject.SetActive(true);
        screen.StartCoroutine(screen.LoadSceneRoutine(sceneName, originName, destName));
    }

    public static PacketCourierLoadingScreen Ensure()
    {
        if (_instance != null)
        {
            if (!_instance.gameObject.activeSelf) _instance.gameObject.SetActive(true);
            return _instance;
        }
        var go = new GameObject("PacketCourierLoadingScreen");
        _instance = go.AddComponent<PacketCourierLoadingScreen>();
        DontDestroyOnLoad(go);
        return _instance;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
        LoadAssets();
        BuildUI();
        if (_canvas != null) _canvas.enabled = false;
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
        }
    }

    private void LoadAssets()
    {
        var c1 = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_1");
        var c2 = Resources.Load<Sprite>("UI_UX/Loading/Chibi_Loading_2");
        if (c1 != null && c2 != null)
        {
            _chibiFrames = new[] { c1, c2 };
        }
        else
        {
            _chibiFrames = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                _chibiFrames[i] = Resources.Load<Sprite>("PlayerSprites/run" + (i + 1))
                                  ?? Resources.Load<Sprite>("GeneratedArt/courier_run_" + i);
            }
        }

        _cableFrames = new Sprite[3];
        for (int i = 0; i < 3; i++)
        {
            _cableFrames[i] = Resources.Load<Sprite>($"UI_UX/Loading/Loading_Bar_{i + 1}");
        }

        _serverSprite = Resources.Load<Sprite>("UI_UX/Loading/Server")
                        ?? Resources.Load<Sprite>("GeneratedArt/server_rack")
                        ?? CreateServerRackFallback();

        _bgArtSprite = Resources.Load<Sprite>("UI_UX/MainMenu/CyberBG_LevelSelectArt")
                       ?? Resources.Load<Sprite>("UI_UX/MainMenu/CyberBG_NetworkSpace");
        _info1Sprite = Resources.Load<Sprite>("UI_UX/MainMenu/Info_1");
        _info2Sprite = Resources.Load<Sprite>("UI_UX/MainMenu/Info_2");
        _footerSprite = Resources.Load<Sprite>("UI_UX/MainMenu/Footer");
        _discSprite = Resources.Load<Sprite>("UI_UX/MainMenu/Spinning_Disc");
    }

    private void BuildUI()
    {
        _canvas = gameObject.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 999;

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
        _canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // 1. Deep Cyberspace Backdrop + Dimmed Key Art + Subtle Dark Wash
        var bg = CreatePanel(transform, "Background", Vector2.zero, Vector2.one, new Color32(6, 13, 26, 255));
        bg.raycastTarget = true;

        if (_bgArtSprite != null)
        {
            var artImg = CreateSprite(transform, "BackdropArt", _bgArtSprite, Vector2.zero, Vector2.one, new Color(0.28f, 0.36f, 0.48f, 1f), false);
            artImg.raycastTarget = false;
            var wash = CreatePanel(transform, "BackdropWash", Vector2.zero, Vector2.one, new Color32(6, 13, 26, 130));
            wash.raycastTarget = false;
        }

        // Giant slowly rotating translucent Spinning_Disc reticle behind the transfer bridge
        if (_discSprite != null)
        {
            var discImg = CreateSprite(transform, "BackdropDisc", _discSprite, new Vector2(0.28f, 0.24f), new Vector2(0.72f, 0.88f), new Color(0.45f, 0.88f, 1f, 0.16f), true);
            _discRt = discImg.rectTransform;
        }

        // 2. Top Jagged Banner (Info_2) + Subheader
        var bannerImg = CreateSprite(
            transform,
            "HeaderBanner",
            _info2Sprite,
            new Vector2(0.22f, 0.835f),
            new Vector2(0.78f, 0.935f),
            Color.white,
            false);
        if (_info2Sprite == null) bannerImg.color = Color.white;
        AttachEdgeWave(bannerImg.gameObject, ampY: 2.8f, ampX: 1.5f, phase: 0.4f);

        _headerText = CreateText(bannerImg.transform, "Header", new Vector2(0.10f, 0.22f), new Vector2(0.90f, 0.84f), 28, ColInkDark, mono: false);
        _headerText.fontStyle = FontStyle.Bold;
        _headerText.text = "MEMUAT STAGE...";

        _subHeaderText = CreateText(transform, "SubHeader", new Vector2(0.15f, 0.775f), new Vector2(0.85f, 0.830f), 18, ColElectricCyan, mono: true);
        _subHeaderText.fontStyle = FontStyle.Bold;
        _subHeaderText.text = "MENGIRIM PAKET DATA KE SERVER TUJUAN";

        // 3. Origin & Target Server Racks (Pixel Art UI_UX/Loading/Server)
        var serverA = CreateSprite(transform, "Server_Origin", _serverSprite, new Vector2(0.08f, 0.43f), new Vector2(0.23f, 0.71f), Color.white, true);
        _serverOriginText = CreateText(transform, "Label_ServerOrigin", new Vector2(0.05f, 0.32f), new Vector2(0.26f, 0.425f), 17, new Color(0.45f, 0.92f, 1f, 0.95f), mono: true);
        _serverOriginText.text = "[ORIGIN SERVER : ALPHA]\n192.168.1.1\nPORT 8080 [TX]";

        var serverB = CreateSprite(transform, "Server_Dest", _serverSprite, new Vector2(0.77f, 0.43f), new Vector2(0.92f, 0.71f), Color.white, true);
        _serverDestText = CreateText(transform, "Label_ServerDest", new Vector2(0.74f, 0.32f), new Vector2(0.95f, 0.425f), 17, ColNeonMint, mono: true);
        _serverDestText.text = "[TARGET SERVER : BETA]\n10.0.4.2\nPORT 8080 [RX]";

        // 4. Animated 3-Frame Pixel Data Cable Bridge
        Sprite baseCable = (_cableFrames != null && _cableFrames.Length > 0) ? _cableFrames[0] : null;
        _cableBgImage = CreateSprite(transform, "DataCable_BG", baseCable, new Vector2(0.215f, 0.542f), new Vector2(0.785f, 0.580f), new Color(0.35f, 0.75f, 0.95f, 0.32f), false);
        if (baseCable == null) _cableBgImage.color = new Color(0f, 0.45f, 0.65f, 0.4f);

        _cableFillImage = CreateSprite(transform, "DataCable_Fill", baseCable, new Vector2(0.215f, 0.542f), new Vector2(0.785f, 0.580f), Color.white, false);
        if (baseCable != null)
        {
            _cableFillImage.type = Image.Type.Filled;
            _cableFillImage.fillMethod = Image.FillMethod.Horizontal;
            _cableFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            _cableFillImage.fillAmount = 0f;
        }
        else
        {
            _cableFillImage.color = ColElectricCyan;
        }

        // 5. Animated Chibi Courier gliding right on top of the cable
        var courierGo = new GameObject("CourierRunner", typeof(RectTransform), typeof(Image));
        courierGo.transform.SetParent(transform, false);
        _courierRt = courierGo.GetComponent<RectTransform>();
        _courierRt.anchorMin = new Vector2(0.235f, 0.578f);
        _courierRt.anchorMax = new Vector2(0.235f, 0.578f);
        _courierRt.pivot = new Vector2(0.5f, 0f);
        _courierRt.sizeDelta = new Vector2(140f, 86f);

        _courierImage = courierGo.GetComponent<Image>();
        _courierImage.preserveAspect = true;
        _courierImage.raycastTarget = false;
        if (_chibiFrames != null && _chibiFrames.Length > 0 && _chibiFrames[0] != null)
            _courierImage.sprite = _chibiFrames[0];

        // 6. Bottom Jagged Telemetry Console (Info_1)
        var info1Img = CreateSprite(
            transform,
            "TelemetryConsole",
            _info1Sprite,
            new Vector2(0.14f, 0.070f),
            new Vector2(0.86f, 0.295f),
            Color.white,
            false);
        if (_info1Sprite == null) info1Img.color = new Color32(0, 47, 64, 240);
        AttachEdgeWave(info1Img.gameObject, ampY: 2.6f, ampX: 1.5f, phase: 1.7f);

        _progressPercentText = CreateText(info1Img.transform, "ProgressPercent", new Vector2(0.09f, 0.70f), new Vector2(0.91f, 0.88f), 20, Color.white, mono: true);
        _progressPercentText.fontStyle = FontStyle.Bold;
        _progressPercentText.alignment = TextAnchor.MiddleLeft;
        _progressPercentText.text = "STREAMING DATA PACKETS: 0%  [0 KB / 128 KB]";

        var barTrack = CreatePanel(info1Img.transform, "ProgressBar_BG", new Vector2(0.09f, 0.59f), new Vector2(0.91f, 0.64f), new Color32(0, 18, 28, 235));
        _progressBarFill = CreatePanel(barTrack.transform, "Fill", Vector2.zero, new Vector2(0f, 1f), ColElectricCyan);

        _logConsole = CreateText(info1Img.transform, "LogConsole", new Vector2(0.09f, 0.12f), new Vector2(0.91f, 0.56f), 15, new Color(0.58f, 0.92f, 1f, 0.95f), mono: true);
        _logConsole.alignment = TextAnchor.UpperLeft;

        // 7. Bottom Footer Bar (edge-only top wave)
        var footerImg = CreateSprite(transform, "LoadingFooter", _footerSprite, new Vector2(0f, 0f), new Vector2(1f, 0.044f), Color.white, false);
        if (_footerSprite == null) footerImg.color = new Color32(14, 14, 14, 255);
        var footerWave = footerImg.gameObject.AddComponent<UIWaterWaveEffect>();
        footerWave.edgeOnly = true;
        footerWave.segmentsX = 28;
        footerWave.segmentsY = 4;
        footerWave.topEdgeStart = 0.65f;
        footerWave.bottomEdgeEnd = 0.0f;
        footerWave.sideEdgeWidth = 0.0f;
        footerWave.amplitudeY = 2.4f;
        footerWave.amplitudeX = 0f;
        footerWave.frequencyX = 16f;
        footerWave.waveSpeed = 2.2f;

        var modeLbl = CreateText(footerImg.transform, "FooterMode", new Vector2(0.015f, 0.12f), new Vector2(0.32f, 0.88f), 14, Color.white, mono: false);
        modeLbl.fontStyle = FontStyle.Bold;
        modeLbl.alignment = TextAnchor.MiddleLeft;
        modeLbl.text = "CARRY IT OUT  //  DATA TRANSFER";

        _footerTipText = CreateText(footerImg.transform, "FooterTip", new Vector2(0.365f, 0.08f), new Vector2(0.985f, 0.84f), 13, Color.white, mono: true);
        _footerTipText.alignment = TextAnchor.MiddleRight;
        _footerTipText.text = LoadingTips[0];
    }

    private static void AttachEdgeWave(GameObject go, float ampY, float ampX, float phase)
    {
        var wave = go.AddComponent<UIWaterWaveEffect>();
        wave.edgeOnly = true;
        wave.segmentsX = 28;
        wave.segmentsY = 8;
        wave.amplitudeY = ampY;
        wave.amplitudeX = ampX;
        wave.frequencyX = 14f;
        wave.frequencyY = 6.5f;
        wave.waveSpeed = 2.3f;
        wave.phaseOffset = phase;
        wave.topEdgeStart = 0.78f;
        wave.bottomEdgeEnd = 0.22f;
        wave.sideEdgeWidth = 0.05f;
    }

    private IEnumerator LoadSceneRoutine(string sceneName, string originName, string destName)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        if (_canvas != null) _canvas.enabled = true;
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = true;
        }

        _tipIndex = (_tipIndex + 1) % LoadingTips.Length;
        if (_footerTipText != null) _footerTipText.text = LoadingTips[_tipIndex];

        // 1. Duck current BGM immediately when entering warp/loading screen
        AudioManager.DuckBGMForWarp(0.12f, 0.4f);

        // 2. Identify destination World and Stage for Sector Intro
        var gm = GameManager.Instance;
        int curWorld = gm != null ? gm.currentWorldIndex + 1 : 1;
        int curSegment = gm != null ? gm.currentSegmentIndex + 1 : 1;

        int targetWorld = curWorld;
        int targetSegment = curSegment;
        bool isWorldScene = false;

        if (sceneName.StartsWith("World"))
        {
            isWorldScene = true;
            string[] parts = sceneName.Split('_');
            if (parts.Length == 2)
            {
                int.TryParse(parts[0].Replace("World", ""), out targetWorld);
                int.TryParse(parts[1].Replace("Segment", ""), out targetSegment);
            }
        }

        if (isWorldScene)
        {
            string worldTitle = WorldRules.Title(targetWorld - 1).ToUpperInvariant();
            if (_headerText != null)
            {
                _headerText.text = TutorialWorldBuilder.IsTutorialWorldActive
                    ? "WORLD 00 // TUTORIAL"
                    : $"WORLD 0{targetWorld} // {worldTitle}";
            }
            if (_subHeaderText != null)
            {
                _subHeaderText.text = TutorialWorldBuilder.IsTutorialWorldActive
                    ? "MENYIAPKAN ZONA LATIHAN KURIR..."
                    : $"MENGIRIM PAKET MENUJU STAGE {targetSegment}...";
            }
            _serverDestText.text = string.IsNullOrEmpty(destName)
                ? $"SERVER B: {worldTitle}\n10.0.{targetWorld}.{targetSegment}\nSIAP MENERIMA [RX]"
                : destName;
        }
        else if (sceneName == "Hub")
        {
            if (_headerText != null) _headerText.text = "WORLD SELESAI // HUB";
            if (_subHeaderText != null) _subHeaderText.text = "MENGEMBALIKAN KONEKSI KE RELAY HUB...";
            _serverDestText.text = string.IsNullOrEmpty(destName)
                ? "HUB KURIR\n127.0.0.1\nKONEKSI AMAN"
                : destName;
        }
        else if (sceneName == "Menu")
        {
            if (_headerText != null) _headerText.text = "CARRY IT OUT // MENU";
            if (_subHeaderText != null) _subHeaderText.text = "DISCONNECTING SESSION STREAM...";
            _serverDestText.text = string.IsNullOrEmpty(destName)
                ? "MENU UTAMA\nSTANDBY [RX]"
                : destName;
        }

        _serverOriginText.text = string.IsNullOrEmpty(originName)
            ? $"SERVER A\n192.168.{curWorld}.{curSegment}\nWORLD {curWorld} STAGE {curSegment}"
            : originName;

        _consoleLines.Clear();
        AddLog("[TCP 3-WAY HANDSHAKE] Menghubungkan ke server tujuan...");
        if (isWorldScene)
        {
            AddLog($"[ROUTE TRACE] Target Sector: World {targetWorld} ({WorldRules.Title(targetWorld - 1)}), Stage {targetSegment} OK.");
        }
        else
        {
            AddLog("[ROUTE TRACE] Hop 1: Gateway 10.0.0.1 -> Transit Fiber OK.");
        }

        AudioManager.BGMTrack targetTrack = isWorldScene ? AudioManager.GetWorldBGMTrack(targetWorld - 1) :
                                           (sceneName == "Hub" ? AudioManager.BGMTrack.SafeZone :
                                           (sceneName == "Menu" ? AudioManager.BGMTrack.Menu : AudioManager.BGMTrack.None));
        bool isDifferentTrack = AudioManager.Instance != null && AudioManager.Instance.CurrentBGMTrack != targetTrack && targetTrack != AudioManager.BGMTrack.None;
        bool trackFaded = false;

        // Smooth fade-in
        float fadeIn = 0.22f;
        float elapsed = 0f;
        while (elapsed < fadeIn)
        {
            elapsed += Time.unscaledDeltaTime;
            _canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeIn);
            AnimateCourier(0f);
            yield return null;
        }
        _canvasGroup.alpha = 1f;

        // Async Load
        AsyncOperation asyncOp = null;
        try
        {
            asyncOp = SceneManager.LoadSceneAsync(sceneName);
            if (asyncOp != null)
            {
                asyncOp.allowSceneActivation = false;
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[PacketCourierLoadingScreen] Scene load exception: {ex.Message}");
        }

        float minTransferTime = 1.35f;
        float timer = 0f;
        float displayProgress = 0f;
        int logStep = 0;

        while (timer < minTransferTime || (asyncOp != null && asyncOp.progress < 0.9f))
        {
            timer += Time.unscaledDeltaTime;
            float asyncNorm = asyncOp != null ? Mathf.Clamp01(asyncOp.progress / 0.9f) : 1f;
            float timeNorm = Mathf.Clamp01(timer / minTransferTime);
            displayProgress = Mathf.Min(asyncNorm, timeNorm);

            AnimateCourier(displayProgress);

            if (_progressBarFill != null)
            {
                _progressBarFill.rectTransform.anchorMax = new Vector2(displayProgress, 1f);
            }
            if (_progressPercentText != null)
            {
                int kb = (int)(displayProgress * 128f);
                _progressPercentText.text = $"STREAMING DATA PACKETS: {(int)(displayProgress * 100f)}%  [{kb} KB / 128 KB]";
            }

            if (isDifferentTrack && !trackFaded && timer > minTransferTime * 0.65f)
            {
                trackFaded = true;
                AudioManager.FadeOutBGM(0.4f);
            }

            if (timer > 0.25f && logStep == 0)
            {
                AddLog("[ACK RECEIVED] SYN-ACK received. RTT latency: 14ms.");
                logStep = 1;
            }
            else if (timer > 0.55f && logStep == 1)
            {
                AddLog("[PAYLOAD STREAM] Transmitting payload blocks [0x4A...0x9F].");
                logStep = 2;
            }
            else if (timer > 0.85f && logStep == 2)
            {
                AddLog("[CHECKSUM VERIFIED] SHA256 integrity 100%. 0 packet drop.");
                logStep = 3;
            }
            else if (timer > 1.15f && logStep == 3)
            {
                AddLog("[TRANSMISSION COMPLETE] Packet delivered! Entering destination server.");
                logStep = 4;
            }

            yield return null;
        }

        if (asyncOp != null)
        {
            asyncOp.allowSceneActivation = true;
            while (!asyncOp.isDone)
            {
                AnimateCourier(1f);
                yield return null;
            }
        }

        // Smooth fade-out
        float fadeOut = 0.25f;
        elapsed = 0f;
        while (elapsed < fadeOut)
        {
            elapsed += Time.unscaledDeltaTime;
            _canvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOut);
            AnimateCourier(1f);
            yield return null;
        }

        if (_canvas != null) _canvas.enabled = false;
        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;
        }
    }

    private void AnimateCourier(float progress)
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime;

        if (_discRt != null)
        {
            _discRt.Rotate(0f, 0f, -10f * dt);
        }

        // Cycle 3-frame animated twisted pixel cable
        if (_cableFillImage != null && _cableFrames != null && _cableFrames.Length > 0)
        {
            if (_cableFillImage.type == Image.Type.Filled)
            {
                _cableFillImage.fillAmount = progress;
            }
            _cableTimer += dt;
            if (_cableTimer >= 1f / 12f)
            {
                _cableTimer = 0f;
                _cableFrameIdx = (_cableFrameIdx + 1) % _cableFrames.Length;
                if (_cableFrames[_cableFrameIdx] != null)
                {
                    _cableFillImage.sprite = _cableFrames[_cableFrameIdx];
                }
            }
        }

        // Animate Chibi Courier gliding right on top of the cable
        if (_courierRt != null)
        {
            float curX = Mathf.Lerp(0.235f, 0.765f, progress);
            float bob = Mathf.Abs(Mathf.Sin(t * 10f)) * 5f;
            float tilt = Mathf.Sin(t * 7f) * 3.5f;

            _courierRt.anchorMin = new Vector2(curX, 0.578f);
            _courierRt.anchorMax = new Vector2(curX, 0.578f);
            _courierRt.anchoredPosition = new Vector2(0f, bob);
            _courierRt.localRotation = Quaternion.Euler(0f, 0f, tilt);

            _chibiTimer += dt;
            if (_chibiTimer >= 1f / 6f && _chibiFrames != null && _chibiFrames.Length > 0)
            {
                _chibiTimer = 0f;
                _chibiFrameIdx = (_chibiFrameIdx + 1) % _chibiFrames.Length;
                if (_chibiFrames[_chibiFrameIdx] != null && _courierImage != null)
                {
                    _courierImage.sprite = _chibiFrames[_chibiFrameIdx];
                }
            }
        }
    }

    private void AddLog(string line)
    {
        _consoleLines.Add(line);
        if (_consoleLines.Count > 4) _consoleLines.RemoveAt(0);
        if (_logConsole != null)
        {
            _logConsole.text = string.Join("\n", _consoleLines);
        }
    }

    private static Image CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static Image CreateSprite(Transform parent, string name, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Color color, bool preserveAspect)
    {
        var img = CreatePanel(parent, name, anchorMin, anchorMax, color);
        img.sprite = sprite;
        img.preserveAspect = preserveAspect;
        return img;
    }

    private static Text CreateText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, int fontSize, Color color, bool mono)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var txt = go.GetComponent<Text>();
        txt.font = mono ? PixelUIKit.GetMonoFont() : PixelUIKit.GetDisplayFont();
        txt.fontSize = fontSize;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = color;
        txt.raycastTarget = false;
        return txt;
    }

    private static Sprite CreateServerRackFallback()
    {
        int w = 32, h = 64;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool frame = x == 0 || x == w - 1 || y == 0 || y == h - 1;
                bool slot = y % 8 == 0;
                bool led = (x == 4 || x == 8) && (y % 8 == 4);
                if (frame) pixels[y * w + x] = new Color32(40, 60, 90, 255);
                else if (slot) pixels[y * w + x] = new Color32(20, 30, 45, 255);
                else if (led) pixels[y * w + x] = new Color32(0, 255, 180, 255);
                else pixels[y * w + x] = new Color32(12, 18, 28, 255);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
    }
}
