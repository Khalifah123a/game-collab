// AUTO-GENERATED verification bundle - do not edit by hand.
// Sources: Assets/_Scripts/NPC/DialogUI.cs + NPC_Base.cs + tests/GameplayRules/Stage2DialogSmoke.cs
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;

/// <summary>
/// Runtime-built conversation panel for NPC dialogue.
/// Sibling systems (quests, shop, safe zones) attach their behaviour to the per-choice
/// callback handed to <see cref="Show"/>; this panel never opens gameplay UI on its own.
/// </summary>
[DefaultExecutionOrder(200)]
public class DialogUI : MonoBehaviour
{
    public static DialogUI Instance { get; private set; }

    /// <summary>Static guard so only one interaction is ever active at a time.</summary>
    public static bool IsOpen => Instance != null && Instance._isOpen;

    [Header("Style")]
    public int speakerFontSize = 30;
    public int bodyFontSize = 22;
    public int choiceFontSize = 20;
    [Range(1, 6)] public int maxChoices = 4;

    public int ChoiceCount => _isOpen ? _choiceCount : 0;
    public string SpeakerText => _speaker != null ? _speaker.text : string.Empty;
    public string BodyText => _body != null ? _body.text : string.Empty;
    public object Owner => _owner;

    private readonly List<Button> _buttons = new List<Button>();
    private readonly List<Text> _buttonLabels = new List<Text>();
    private RectTransform _panel;
    private Text _speaker;
    private Text _body;
    private bool _isOpen;
    private int _choiceCount;
    private int _selected = -1;
    private Action<int> _onChoose;
    private object _owner;
    private PlayerController _held;

    public static DialogUI Ensure()
    {
        if (Instance != null) return Instance;
        return new GameObject("Dialog_Canvas").AddComponent<DialogUI>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildCanvas();
        _panel.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Opens the panel. Returns false when another dialog already holds the screen.</summary>
    public bool Show(string speaker, string[] lines, string[] labels, Action<int> onChoice, object owner = null)
    {
        if (IsOpen) return false;
        _onChoose = onChoice;
        _owner = owner;
        _selected = -1;
        _speaker.text = string.IsNullOrEmpty(speaker) ? "UNNAMED" : speaker;
        _body.text = string.Join("\n", lines ?? new string[0]);
        _choiceCount = Mathf.Min(labels != null ? labels.Length : 0, maxChoices);
        for (int i = 0; i < _choiceCount; i++)
            _buttonLabels[i].text = $"{i + 1}.  {labels[i]}";
        LayoutChoices();
        _panel.gameObject.SetActive(true);
        _isOpen = true;
        Freeze();
        return true;
    }

    public void Close()
    {
        if (!_isOpen) return;
        _isOpen = false;
        _choiceCount = 0;
        _selected = -1;
        _onChoose = null;
        _owner = null;
        _panel.gameObject.SetActive(false);
        Release();
    }

    public void CloseIfOwner(object owner)
    {
        if (_isOpen && _owner == owner) Close();
    }

    public string ChoiceLabel(int index) => index >= 0 && index < _choiceCount ? _buttonLabels[index].text : string.Empty;

    /// <summary>Highlights a choice without committing it (keyboard navigation).</summary>
    public void SelectChoice(int index)
    {
        if (!_isOpen || index < 0 || index >= _choiceCount) return;
        _selected = index;
        for (int i = 0; i < _buttons.Count; i++) TintChoice(i, i == index);
    }

    /// <summary>Submit/Enter: commits the highlighted choice, or dismisses a choice-less line.</summary>
    public void CommitSelected()
    {
        if (!_isOpen) return;
        if (_choiceCount == 0) { Close(); return; }
        Choose(_selected >= 0 ? _selected : 0);
    }

    /// <summary>Commits a choice by index. Shared by the keyboard and the choice buttons.</summary>
    public void Choose(int index)
    {
        if (!_isOpen || index < 0) return;
        var callback = _onChoose;
        Close();
        callback?.Invoke(index);
    }

    /// <summary>Mouse / touch entry point: routes through the real Button so uGUI handles the pointer.</summary>
    public void ClickChoice(int index)
    {
        if (!_isOpen || index < 0 || index >= _choiceCount) return;
        _buttons[index].onClick.Invoke();
    }

    private void Update()
    {
        if (!_isOpen) return;
        var input = InputManager.Instance;
        if (input != null)
        {
            input.ConsumeInteract();
            input.ConsumeAttack();
        }
        for (int i = 0; i < _choiceCount && i < 9; i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) { SelectChoice(i); Choose(i); return; }
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) CommitSelected();
    }

    private void Freeze()
    {
        _held = FindAnyObjectByType<PlayerController>();
        if (_held != null) _held.isFrozen = true;
        InputManager.Instance?.ConsumeAttack();
    }

    private void Release()
    {
        if (_held != null) _held.isFrozen = false;
        _held = null;
        InputManager.Instance?.ConsumeAttack();
    }

    private void LayoutChoices()
    {
        float slot = 1f / Mathf.Max(1, maxChoices);
        for (int i = 0; i < _buttons.Count; i++)
        {
            var rt = _buttons[i].GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, i * slot);
            rt.anchorMax = new Vector2(1f, (i + 1) * slot);
            rt.offsetMin = new Vector2(0f, 5f);
            rt.offsetMax = new Vector2(0f, -5f);
            _buttons[i].gameObject.SetActive(i < _choiceCount);
            TintChoice(i, i == _selected);
        }
    }

    private void TintChoice(int index, bool selected)
    {
        if (_buttons[index].targetGraphic is Image img)
            img.color = selected ? new Color(0.22f, 0.42f, 0.6f, 0.95f) : new Color(0.13f, 0.18f, 0.3f, 0.9f);
    }

    private void BuildCanvas()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();

        _panel = Stretch("Dialog", transform, new Vector2(0.18f, 0.2f), new Vector2(0.82f, 0.7f));
        _panel.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.96f);

        _speaker = Label("Speaker", _panel, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.96f), speakerFontSize, TextAnchor.UpperLeft);
        _speaker.fontStyle = FontStyle.Bold;
        _speaker.color = new Color(0.4f, 0.95f, 0.75f);
        _body = Label("Body", _panel, new Vector2(0.05f, 0.32f), new Vector2(0.95f, 0.8f), bodyFontSize, TextAnchor.UpperLeft);

        var choices = Stretch("Choices", _panel, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.3f));
        for (int i = 0; i < maxChoices; i++) _buttons.Add(BuildChoiceButton(i, choices));
    }

    private Button BuildChoiceButton(int index, Transform parent)
    {
        var rt = Stretch("Choice " + (index + 1), parent, Vector2.zero, Vector2.one);
        var image = rt.gameObject.AddComponent<Image>();
        image.color = new Color(0.13f, 0.18f, 0.3f, 0.9f);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => Choose(index));
        _buttonLabels.Add(Label("Label", rt, Vector2.zero, Vector2.one, choiceFontSize, TextAnchor.MiddleLeft));
        return button;
    }

    private static RectTransform Stretch(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = min; rt.anchorMax = max;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static Text Label(string name, Transform parent, Vector2 min, Vector2 max, int fontSize, TextAnchor anchor)
    {
        var text = Stretch(name, parent, min, max).gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = anchor;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        go.hideFlags = HideFlags.DontSave;
    }
}

/// <summary>One selectable reply in an NPC conversation. Sibling systems hook their own logic to <see cref="onChoose"/>.</summary>
[Serializable]
public class NPCDialogChoice
{
    public string label = "Continue";
    public UnityEvent onChoose = new UnityEvent();
}

/// <summary>
/// Base NPC: placeholder body, trigger proximity prompt, and the runtime dialog panel.
/// Subclass and override <see cref="OnInteract"/> (or call <see cref="OpenDialog"/>) for custom behaviour.
/// </summary>
[RequireComponent(typeof(CircleCollider2D))]
public class NPC_Base : MonoBehaviour
{
    [Header("Identity")]
    public string speakerName = "OPERATOR";

    [Header("Dialog")]
    public string[] lines = { "..." };
    public List<NPCDialogChoice> choices = new List<NPCDialogChoice>();

    [Header("Prompt")]
    public string interactPrompt = "[ENTER] TALK";
    public float promptHeight = 1.75f;

    [Header("Placeholder Body")]
    public Color bodyColor = new Color(0.45f, 0.6f, 0.9f);
    public Vector2 bodySize = new Vector2(0.7f, 1.3f);

    public bool playerInRange { get; private set; }
    public bool promptVisible => _prompt != null && _prompt.gameObject.activeSelf;

    private TextMesh _prompt;
    private SpriteRenderer _body;
    private SpriteRenderer _head;

    private void Awake()
    {
        ConfigureTriggers();
        BuildPlaceholder();
    }

    private void OnDestroy()
    {
        if (DialogUI.Instance != null) DialogUI.Instance.CloseIfOwner(this);
    }

    /// <summary>Opens the configured conversation. Override for custom dialogue behaviour.</summary>
    public virtual void OnInteract()
    {
        OpenDialog(lines, choices);
    }

    /// <summary>Pushes a conversation into the shared dialog panel; sibling logic stays in the choice events.</summary>
    public void OpenDialog(string[] dialogLines, List<NPCDialogChoice> dialogChoices)
    {
        if (DialogUI.IsOpen) return;
        int count = dialogChoices != null ? dialogChoices.Count : 0;
        var labels = new string[count];
        for (int i = 0; i < count; i++) labels[i] = dialogChoices[i] != null ? dialogChoices[i].label : string.Empty;
        var captured = dialogChoices;
        DialogUI.Ensure().Show(speakerName, dialogLines, labels, index =>
        {
            if (captured == null || index < 0 || index >= captured.Count) return;
            captured[index].onChoose?.Invoke();
        }, this);
    }

    private void Update()
    {
        if (promptVisible != (playerInRange && !DialogUI.IsOpen)) UpdatePrompt();
        var input = InputManager.Instance;
        if (input == null || !input.interactPressed) return;
        if (!playerInRange || DialogUI.IsOpen) return;
        input.ConsumeInteract();
        input.ConsumeAttack();
        OnInteract();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (FindPlayer(other) == null) return;
        playerInRange = true;
        UpdatePrompt();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (FindPlayer(other) == null) return;
        playerInRange = false;
        UpdatePrompt();
    }

    private void UpdatePrompt()
    {
        if (_prompt == null) return;
        _prompt.gameObject.SetActive(playerInRange && !DialogUI.IsOpen);
    }

    private static PlayerController FindPlayer(Collider2D other) => other.GetComponentInParent<PlayerController>();

    private void ConfigureTriggers()
    {
        foreach (var col in GetComponents<Collider2D>())
        {
            col.isTrigger = true;
            if (col is CircleCollider2D circle) circle.radius = Mathf.Max(bodySize.x, bodySize.y) * 0.5f + 0.1f;
            else if (col is CapsuleCollider2D capsule) capsule.size = bodySize + new Vector2(0.2f, 0.2f);
            else if (col is BoxCollider2D box) box.size = bodySize + new Vector2(0.2f, 0.2f);
        }
    }

    private void BuildPlaceholder()
    {
        if (_body == null)
        {
            var body = new GameObject("Body", typeof(SpriteRenderer));
            body.transform.SetParent(transform, false);
            _body = body.GetComponent<SpriteRenderer>();
        }
        _body.sprite = BoxSprite();
        _body.color = bodyColor;
        _body.sortingOrder = 8;
        _body.transform.localPosition = new Vector3(0f, bodySize.y * 0.5f, 0f);
        _body.transform.localScale = new Vector3(bodySize.x, bodySize.y, 1f);

        if (_head == null)
        {
            var head = new GameObject("Head", typeof(SpriteRenderer));
            head.transform.SetParent(transform, false);
            _head = head.GetComponent<SpriteRenderer>();
        }
        _head.sprite = BoxSprite();
        _head.color = bodyColor * 1.25f;
        _head.sortingOrder = 9;
        _head.transform.localPosition = new Vector3(0f, bodySize.y + bodySize.x * 0.5f, 0f);
        _head.transform.localScale = Vector3.one * bodySize.x;

        if (_prompt == null)
        {
            var prompt = new GameObject("Interact hint", typeof(TextMesh));
            prompt.transform.SetParent(transform, false);
            _prompt = prompt.GetComponent<TextMesh>();
        }
        _prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        _prompt.text = interactPrompt;
        _prompt.fontSize = 64;
        _prompt.characterSize = 0.045f;
        _prompt.anchor = TextAnchor.MiddleCenter;
        _prompt.alignment = TextAlignment.Center;
        _prompt.color = new Color(0.45f, 0.95f, 0.75f);
        _prompt.GetComponent<MeshRenderer>().sortingOrder = 40;
        _prompt.transform.localPosition = new Vector3(0f, promptHeight + bodySize.y, 0f);
        _prompt.gameObject.SetActive(false);
    }

    private static Sprite BoxSprite()
    {
        if (_box != null) return _box;
        var texture = new Texture2D(8, 8, TextureFormat.RGBA32, false) { name = "NPC_Box" };
        var pixels = new Color32[64];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
        texture.SetPixels32(pixels);
        texture.Apply();
        _box = Sprite.Create(texture, new Rect(0f, 0f, 8f, 8f), new Vector2(0.5f, 0.5f), 8f);
        _box.name = "NPC_Box";
        return _box;
    }

    private static Sprite _box;
}

public static class Stage2DialogSmoke
{
    public static async Task<string> Main()
    {
        var asm = typeof(Stage2DialogSmoke).Assembly;
        var npcType = asm.GetType("NPC_Base");
        if (npcType == null) throw new Exception("FAIL: NPC_Base is not implemented");
        var dialogType = asm.GetType("DialogUI");
        if (dialogType == null) throw new Exception("FAIL: DialogUI is not implemented");
        if (asm.GetType("NPCDialogChoice") == null) throw new Exception("FAIL: NPCDialogChoice is not implemented");

        Application.runInBackground = true;
        Time.timeScale = 1;
        var report = new List<string>();
        var created = new List<GameObject>();
        Action<bool, string> check = (ok, label) => { if (!ok) throw new Exception("FAIL: " + label); report.Add("PASS: " + label); };
        Func<string, System.Reflection.PropertyInfo> prop = n => npcType.GetProperty(n);
        var gm = GameManager.Ensure();
        try
        {
            gm.StartRun(0); await Task.Delay(350);
            var player = PlayerHealth.Instance.GetComponent<PlayerController>();
            var health = PlayerHealth.Instance;
            var body = player.GetComponent<Rigidbody2D>();
            var combat = player.GetComponent<PlayerCombat>();
            var input = InputManager.Instance;
            input.enabled = false;
            input.moveInput = Vector2.zero;
            health.drainRate = 0;
            player.enabled = false;
            player.FacingDir = 1;
            body.constraints = RigidbodyConstraints2D.FreezeAll;
            Vector2 origin = new Vector2(4000, 10);
            body.position = origin; body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();

            var npcGo = new GameObject("Dialog smoke NPC");
            created.Add(npcGo);
            npcGo.transform.position = origin + new Vector2(6, 0);
            npcGo.AddComponent<CircleCollider2D>().radius = 0.9f;
            var npc = npcGo.AddComponent(npcType);
            npcType.GetField("speakerName").SetValue(npc, "OPERATOR");
            npcType.GetField("lines").SetValue(npc, new[] { "Packet courier, reporting.", "System stable for now." });
            var picks = new List<int>();
            npcType.GetField("choices").SetValue(npc, BuildChoices(asm, picks));
            Physics2D.SyncTransforms();
            await Task.Delay(150);

            check(!(bool)prop("playerInRange").GetValue(npc), "an NPC six units away reports no player in range");
            check(!(bool)prop("promptVisible").GetValue(npc), "no interact hint shows while the player is away");
            check(!(bool)dialogType.GetProperty("IsOpen").GetValue(null), "proximity alone never opens the dialog");

            npcGo.transform.position = origin + new Vector2(0.8f, 0);
            Physics2D.SyncTransforms();
            await Task.Delay(220);

            check((bool)prop("playerInRange").GetValue(npc), "collider overlap puts the NPC in interaction range");
            check((bool)prop("promptVisible").GetValue(npc), "proximity prompt is visible in range");
            var hint = npcGo.GetComponentInChildren<TextMesh>(true);
            check(hint != null && hint.text.Contains("ENTER"), "prompt advertises the interact key");
            check(!(bool)dialogType.GetProperty("IsOpen").GetValue(null), "standing in range still does not open the dialog");

            input.interactPressed = true;
            await Task.Delay(120);

            check((bool)dialogType.GetProperty("IsOpen").GetValue(null), "interacting opens the dialog");
            check(player.isFrozen, "opening the dialog locks player control");
            check(!input.interactPressed, "opening the dialog swallows the interact press");
            check(!(bool)prop("promptVisible").GetValue(npc), "the prompt hides while the dialog is open");

            var dialog = dialogType.GetProperty("Instance").GetValue(null);
            check(dialog != null, "dialog exposes a live singleton instance while open");
            check((string)Read(dialog, "SpeakerText") == "OPERATOR", "dialog shows the configured speaker name");
            var bodyText = (string)Read(dialog, "BodyText");
            check(bodyText.Contains("Packet courier, reporting.") && bodyText.Contains("System stable for now."), "dialog renders every configured line");
            check(Read(dialog, "ChoiceCount").Equals(2), "dialog lists both configured choices");
            check(((string)Call(dialog, "ChoiceLabel", 0)).StartsWith("1") && ((string)Call(dialog, "ChoiceLabel", 1)).StartsWith("2"), "choices are numbered for keyboard selection");

            input.attackPressed = true;
            await Task.Delay(120);
            check(!combat.IsAttacking && player.isFrozen, "attack input cannot start a strike while the dialog is open");

            input.interactPressed = true;
            await Task.Delay(120);
            check(Read(dialog, "ChoiceCount").Equals(2) && (string)Read(dialog, "SpeakerText") == "OPERATOR", "interacting again mid-dialog does not stack a second panel");
            check(!input.interactPressed, "a repeated interact press is swallowed instead of reopening");

            Call(dialog, "SelectChoice", 1);
            Call(dialog, "CommitSelected");
            await Task.Delay(120);
            check(picks.Count == 1 && picks[0] == 1, "keyboard selection plus submit fires the chosen callback only");
            check(!(bool)dialogType.GetProperty("IsOpen").GetValue(null), "committing a choice closes the dialog");
            check(!player.isFrozen, "closing the dialog releases the player");

            input.interactPressed = true;
            await Task.Delay(140);
            check((bool)dialogType.GetProperty("IsOpen").GetValue(null) && player.isFrozen, "the NPC can start a second conversation after the first closes");

            Call(dialog, "ClickChoice", 0);
            await Task.Delay(120);
            check(picks.Count == 2 && picks[1] == 0, "clicking a choice button fires that choice callback");
            check(!(bool)dialogType.GetProperty("IsOpen").GetValue(null) && !player.isFrozen, "clicking a choice closes the dialog and unfreezes the player");

            input.attackPressed = true;
            await Task.Delay(120);
            check(combat.IsAttacking, "melee works again once the dialog is closed");
            combat.CancelAttack();

            npcType.GetField("choices").SetValue(npc, EmptyChoices(asm));
            input.interactPressed = true;
            await Task.Delay(140);
            check((bool)dialogType.GetProperty("IsOpen").GetValue(null) && Read(dialog, "ChoiceCount").Equals(0), "a dialogue without choices opens with no buttons");
            Call(dialog, "CommitSelected");
            await Task.Delay(120);
            check(!(bool)dialogType.GetProperty("IsOpen").GetValue(null) && !player.isFrozen, "submit dismisses a choice-less dialogue and unfreezes the player");

            npcGo.transform.position = origin + new Vector2(6, 0);
            Physics2D.SyncTransforms();
            await Task.Delay(220);
            check(!(bool)prop("playerInRange").GetValue(npc) && !(bool)prop("promptVisible").GetValue(npc), "leaving range clears the prompt again");
            check(!(bool)dialogType.GetProperty("IsOpen").GetValue(null), "leaving range never opens the dialog");

            return string.Join("\n", report);
        }
        finally
        {
            Time.timeScale = 1;
            foreach (var go in created) if (go) UnityEngine.Object.Destroy(go);
            gm.ReturnToMenu();
        }
    }

    private static object Read(object target, string member)
    {
        if (target == null) throw new Exception("FAIL: reflection read of '" + member + "' on a null instance");
        return target.GetType().GetProperty(member).GetValue(target);
    }

    private static object Call(object target, string method, params object[] args)
    {
        if (target == null) throw new Exception("FAIL: reflection call of '" + method + "' on a null instance");
        return target.GetType().GetMethod(method).Invoke(target, args);
    }

    private static object BuildChoices(Assembly asm, List<int> picks)
    {
        var choiceType = asm.GetType("NPCDialogChoice");
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(choiceType));
        foreach (var label in new[] { "TAKE JOB", "NOT YET" })
        {
            var entry = Activator.CreateInstance(choiceType);
            choiceType.GetField("label").SetValue(entry, label);
            var evt = choiceType.GetField("onChoose").GetValue(entry) as UnityEvent;
            if (evt == null)
            {
                evt = new UnityEvent();
                choiceType.GetField("onChoose").SetValue(entry, evt);
            }
            int index = list.Count;
            evt.AddListener(() => picks.Add(index));
            list.Add(entry);
        }
        return list;
    }

    private static object EmptyChoices(Assembly asm)
    {
        var choiceType = asm.GetType("NPCDialogChoice");
        return Activator.CreateInstance(typeof(List<>).MakeGenericType(choiceType));
    }
}

