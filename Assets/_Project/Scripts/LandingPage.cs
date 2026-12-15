using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The VECTOR//RUN landing page (main menu).
//
// Everything is built in code from primitives and the procedural sprites in
// UiArt, matching the rest of the prototype. GameMenu owns the game state and
// just calls LandingPage.Build(); this class owns the look and the animation.
//
// Time.timeScale is 0 while a menu is open, so every animation here runs on
// unscaled time.
public class LandingPage : MonoBehaviour
{
    // ---------- Palette ----------

    private static readonly Color Cyan = new Color(0.05f, 0.8f, 1f);
    private static readonly Color Magenta = new Color(1f, 0.18f, 0.6f);
    private static readonly Color Amber = new Color(1f, 0.72f, 0.2f);
    private static readonly Color Ink = new Color(0.01f, 0.02f, 0.05f);
    private static readonly Color Dim = new Color(0.62f, 0.72f, 0.9f);
    private static readonly Color ButtonIdle = new Color(0.04f, 0.06f, 0.13f, 0.78f);

    private const float IntroDuration = 0.45f;
    private const string TickerMessage =
        "WARNING  //  LASER GATES ACTIVE  //  HOSTILES DETECTED IN SECTOR  //  " +
        "EXTRACTION ZONE MARKED  //  BLAST JUMP AUTHORIZED  //  " +
        "YOUR GUN IS YOUR JETPACK  //  ";

    // ---------- Helper types ----------

    // One element that fades and slides in at the start.
    private class Entry
    {
        public RectTransform rect;
        public CanvasGroup group;
        public Vector2 basePosition;
        public float delay;
        public float slide;
    }

    private class MenuItem
    {
        public Entry entry;
        public Image background;
        public Text index;
        public Text label;
        public Text arrow;
        public Color accent;
        public float hover;
        public UnityAction onClick;
    }

    // ---------- State ----------

    private Font font;
    private System.Func<bool> inputBlocked;

    private readonly List<Entry> entries = new List<Entry>();
    private readonly List<MenuItem> items = new List<MenuItem>();
    private int selected;

    private float introStart;
    private Image fade;

    private RectTransform titleMain;
    private RectTransform titleGhostMagenta;
    private RectTransform titleGhostCyan;
    private float glitchCooldown = 1.4f;
    private float glitchRemaining;

    private Text statusText;
    private Image statusDot;

    private Text tickerA;
    private Text tickerB;
    private float tickerWidth;

    private Text missionValues;
    private int shownHostiles = -1;

    // ---------- Entry point ----------

    // Builds the landing page under parent and returns its root object.
    // inputBlocked lets GameMenu suppress keyboard input while the controls
    // panel is open on top of the page.
    public static GameObject Build(
        Transform parent,
        Font font,
        UnityAction onPlay,
        UnityAction onControls,
        UnityAction onAudio,
        UnityAction onQuit,
        System.Func<bool> inputBlocked)
    {
        RectTransform root = NewRect("MainMenu", parent);
        Stretch(root);

        LandingPage page = root.gameObject.AddComponent<LandingPage>();
        page.Construct(font, onPlay, onControls, onAudio, onQuit, inputBlocked);

        return root.gameObject;
    }

    // Called by LandingButton.
    public void Hover(int index)
    {
        selected = index;
    }

    public void Click(int index)
    {
        if (index < 0 || index >= items.Count)
            return;

        selected = index;
        items[index].onClick?.Invoke();
    }

    // ---------- Construction ----------

    private void OnEnable()
    {
        introStart = Time.unscaledTime;
        glitchCooldown = 1.4f;
        glitchRemaining = 0f;
        selected = 0;
        AnimateIntro(0f);
    }

    private void Construct(
        Font menuFont,
        UnityAction onPlay,
        UnityAction onControls,
        UnityAction onAudio,
        UnityAction onQuit,
        System.Func<bool> blocked)
    {
        font = menuFont;
        inputBlocked = blocked;

        RectTransform root = (RectTransform)transform;

        // --- Backdrop: darkened left side, vignette, corner brackets ---
        Image shade = NewImage("Shade", root, UiArt.HorizontalFade(), Ink);
        Stretch(shade.rectTransform);

        Image vignette = NewImage("Vignette", root, UiArt.Vignette(), Ink);
        Stretch(vignette.rectTransform);

        BuildFrame(root);

        // --- Top bar ---
        Text tag = NewText("Tag", root, "// NEON DISTRICT 07  -  SIGNAL ESTABLISHED",
            15, Cyan, TextAnchor.MiddleLeft, FontStyle.Bold);
        Place(tag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(64f, -40f), new Vector2(520f, 24f));
        Register(tag.rectTransform, 0.10f, 30f);

        statusText = NewText("Status", root, "SYS ONLINE",
            15, Cyan, TextAnchor.MiddleRight, FontStyle.Bold);
        Place(statusText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-64f, -40f), new Vector2(200f, 24f));
        Register(statusText.rectTransform, 0.20f, -30f);

        statusDot = NewImage("StatusDot", root, null, Magenta);
        Place(statusDot.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-172f, -48f), new Vector2(8f, 8f));
        Register(statusDot.rectTransform, 0.20f, -30f);

        Text build = NewText("Build", root, "BUILD 0.3  //  PROTOTYPE",
            13, Dim, TextAnchor.MiddleRight, FontStyle.Normal);
        Place(build.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-64f, -62f), new Vector2(260f, 20f));
        Register(build.rectTransform, 0.25f, -30f);

        // --- Title (three copies: magenta and cyan ghosts for chromatic split) ---
        RectTransform titleGroup = NewRect("Title", root);
        Place(titleGroup, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(84f, 150f), new Vector2(760f, 110f));
        Register(titleGroup, 0.25f, 50f);

        titleGhostMagenta = NewTitleText(titleGroup, "GhostMagenta", "VECTOR//RUN",
            new Color(Magenta.r, Magenta.g, Magenta.b, 0.75f));
        titleGhostCyan = NewTitleText(titleGroup, "GhostCyan", "VECTOR//RUN",
            new Color(Cyan.r, Cyan.g, Cyan.b, 0.75f));
        titleMain = NewTitleText(titleGroup, "Main",
            "VECTOR<color=#FF2E99>//</color>RUN", Color.white);

        Image barCyan = NewImage("BarCyan", root, null, Cyan);
        Place(barCyan.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(88f, 82f), new Vector2(260f, 4f));
        Register(barCyan.rectTransform, 0.50f, 60f);

        Image barMagenta = NewImage("BarMagenta", root, null, Magenta);
        Place(barMagenta.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(356f, 82f), new Vector2(40f, 4f));
        Register(barMagenta.rectTransform, 0.55f, 60f);

        Text tagline = NewText("Tagline", root, "YOUR GUN IS YOUR JETPACK.",
            26, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        Place(tagline.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(88f, 44f), new Vector2(700f, 34f));
        Register(tagline.rectTransform, 0.60f, 40f);

        Text subline = NewText("Subline", root, "Blast your way to extraction.",
            18, Dim, TextAnchor.MiddleLeft, FontStyle.Normal);
        Place(subline.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(88f, 14f), new Vector2(700f, 28f));
        Register(subline.rectTransform, 0.70f, 40f);

        // --- Menu buttons ---
        AddMenuItem(root, "01", "PLAY", Cyan, new Vector2(88f, -50f), onPlay);
        AddMenuItem(root, "02", "CONTROLS", Cyan, new Vector2(88f, -114f), onControls);
        AddMenuItem(root, "03", "AUDIO", Amber, new Vector2(88f, -178f), onAudio);
        AddMenuItem(root, "04", "QUIT", Magenta, new Vector2(88f, -242f), onQuit);

        // --- Mission card, right side ---
        BuildMissionCard(root);

        // --- Bottom: credits, key hints, scrolling ticker ---
        Text credits = NewText("Credits", root, "ELIJAH  /  KHALID  /  PRANITH  /  DRED",
            13, Dim, TextAnchor.MiddleLeft, FontStyle.Normal);
        Place(credits.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(64f, 56f), new Vector2(500f, 22f));
        Register(credits.rectTransform, 1.20f, 20f);

        Text hint = NewText("Hint", root, "W / S or ARROWS  navigate      ENTER  select",
            13, Dim, TextAnchor.MiddleRight, FontStyle.Normal);
        Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-64f, 56f), new Vector2(500f, 22f));
        Register(hint.rectTransform, 1.20f, -20f);

        BuildTicker(root);

        // --- Overlays: scanlines and the fade-in from black ---
        Image scan = NewImage("Scanlines", root, UiArt.Scanlines(), new Color(0f, 0f, 0f, 0.14f));
        scan.type = Image.Type.Tiled;
        Stretch(scan.rectTransform);

        fade = NewImage("Fade", root, null, Color.black);
        Stretch(fade.rectTransform);

        introStart = Time.unscaledTime;
        AnimateIntro(0f);
    }

    private RectTransform NewTitleText(
        RectTransform parent,
        string objectName,
        string content,
        Color color)
    {
        Text text = NewText(objectName, parent, content, 88, color,
            TextAnchor.MiddleLeft, FontStyle.Bold);
        Place(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(760f, 110f));
        return text.rectTransform;
    }

    // Thin L-shaped brackets in the four screen corners (HUD framing).
    private void BuildFrame(RectTransform root)
    {
        RectTransform frame = NewRect("Frame", root);
        Stretch(frame);
        Register(frame, 0f, 0f);

        Color bracket = new Color(Cyan.r, Cyan.g, Cyan.b, 0.55f);

        for (int cx = 0; cx < 2; cx++)
        {
            for (int cy = 0; cy < 2; cy++)
            {
                Vector2 anchor = new Vector2(cx, cy);
                // Bottom brackets sit above the ticker strip.
                Vector2 position = new Vector2(
                    cx == 0 ? 24f : -24f,
                    cy == 0 ? 60f : -24f);

                Image horizontal = NewImage("BracketH", frame, null, bracket);
                Place(horizontal.rectTransform, anchor, anchor, position, new Vector2(64f, 3f));

                Image vertical = NewImage("BracketV", frame, null, bracket);
                Place(vertical.rectTransform, anchor, anchor, position, new Vector2(3f, 64f));
            }
        }
    }

    private void AddMenuItem(
        RectTransform parent,
        string number,
        string label,
        Color accent,
        Vector2 position,
        UnityAction onClick)
    {
        RectTransform rect = NewRect("Button_" + label, parent);
        Place(rect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), position, new Vector2(380f, 56f));

        Image background = rect.gameObject.AddComponent<Image>();
        background.sprite = UiArt.Chamfer();
        background.type = Image.Type.Sliced;
        background.color = ButtonIdle;
        background.raycastTarget = true;

        Text indexText = NewText("Index", rect, number, 16, accent,
            TextAnchor.MiddleLeft, FontStyle.Bold);
        Place(indexText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(24f, 0f), new Vector2(40f, 56f));

        Text labelText = NewText("Label", rect, label, 24, Color.white,
            TextAnchor.MiddleLeft, FontStyle.Bold);
        Place(labelText.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(72f, 0f), new Vector2(240f, 56f));

        Text arrowText = NewText("Arrow", rect, ">", 24, new Color(Ink.r, Ink.g, Ink.b, 0f),
            TextAnchor.MiddleRight, FontStyle.Bold);
        Place(arrowText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-26f, 0f), new Vector2(40f, 56f));

        LandingButton handler = rect.gameObject.AddComponent<LandingButton>();
        handler.page = this;
        handler.index = items.Count;

        Entry entry = Register(rect, 0.85f + 0.10f * items.Count, 50f);

        items.Add(new MenuItem
        {
            entry = entry,
            background = background,
            index = indexText,
            label = labelText,
            arrow = arrowText,
            accent = accent,
            onClick = onClick
        });
    }

    private void BuildMissionCard(RectTransform root)
    {
        RectTransform card = NewRect("MissionCard", root);
        Place(card, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(-64f, -10f), new Vector2(330f, 196f));

        Image background = card.gameObject.AddComponent<Image>();
        background.sprite = UiArt.Chamfer();
        background.type = Image.Type.Sliced;
        background.color = new Color(0.02f, 0.03f, 0.07f, 0.72f);
        background.raycastTarget = false;

        Text header = NewText("Header", card, "OPERATION BRIEF", 14, Cyan,
            TextAnchor.MiddleLeft, FontStyle.Bold);
        Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -14f), new Vector2(260f, 22f));

        Image rule = NewImage("Rule", card, null, new Color(Cyan.r, Cyan.g, Cyan.b, 0.5f));
        Place(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -42f), new Vector2(294f, 1f));

        Text labels = NewText("Labels", card,
            "SECTOR\nOBJECTIVE\nHOSTILES\nHAZARDS\nWEAPON",
            14, Dim, TextAnchor.UpperLeft, FontStyle.Normal);
        labels.lineSpacing = 1.7f;
        Place(labels.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(18f, -54f), new Vector2(110f, 130f));

        missionValues = NewText("Values", card, "", 14, Color.white,
            TextAnchor.UpperLeft, FontStyle.Bold);
        missionValues.lineSpacing = 1.7f;
        Place(missionValues.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(130f, -54f), new Vector2(190f, 130f));

        Register(card, 1.10f, -50f);
    }

    private void BuildTicker(RectTransform root)
    {
        RectTransform strip = NewRect("Ticker", root);
        strip.anchorMin = new Vector2(0f, 0f);
        strip.anchorMax = new Vector2(1f, 0f);
        strip.pivot = new Vector2(0.5f, 0f);
        strip.anchoredPosition = Vector2.zero;
        strip.sizeDelta = new Vector2(0f, 34f);

        Image background = strip.gameObject.AddComponent<Image>();
        background.color = new Color(0.01f, 0.02f, 0.05f, 0.82f);
        background.raycastTarget = false;

        Image line = NewImage("TopLine", strip, null, new Color(Cyan.r, Cyan.g, Cyan.b, 0.6f));
        line.rectTransform.anchorMin = new Vector2(0f, 1f);
        line.rectTransform.anchorMax = new Vector2(1f, 1f);
        line.rectTransform.pivot = new Vector2(0.5f, 1f);
        line.rectTransform.anchoredPosition = Vector2.zero;
        line.rectTransform.sizeDelta = new Vector2(0f, 2f);

        RectTransform mask = NewRect("Mask", strip);
        Stretch(mask);
        mask.gameObject.AddComponent<RectMask2D>();

        Color tickerColor = new Color(Amber.r, Amber.g, Amber.b, 0.9f);

        tickerA = NewText("TickerA", mask, TickerMessage, 15, tickerColor,
            TextAnchor.MiddleLeft, FontStyle.Bold);
        Place(tickerA.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            Vector2.zero, new Vector2(2000f, 34f));

        tickerB = NewText("TickerB", mask, TickerMessage, 15, tickerColor,
            TextAnchor.MiddleLeft, FontStyle.Bold);
        Place(tickerB.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(2000f, 0f), new Vector2(2000f, 34f));

        // Slide = 0 so the full-width strip only fades in.
        Register(strip, 0.60f, 0f);
    }

    // ---------- Per-frame ----------

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        float t = Time.unscaledTime - introStart;

        AnimateIntro(t);
        AnimateTitle(t, dt);
        AnimateStatus();
        AnimateTicker();
        HandleInput();
        AnimateItems(dt);
        UpdateMission();
    }

    private void AnimateIntro(float t)
    {
        foreach (Entry entry in entries)
        {
            float k = Mathf.Clamp01((t - entry.delay) / IntroDuration);
            float eased = 1f - (1f - k) * (1f - k) * (1f - k);

            entry.group.alpha = eased;
            entry.rect.anchoredPosition =
                entry.basePosition + new Vector2(-entry.slide * (1f - eased), 0f);
        }

        if (fade != null)
        {
            float k = Mathf.Clamp01(t / 0.7f);
            fade.color = new Color(0f, 0f, 0f, 1f - k);
        }
    }

    // Constant slight chromatic split, plus a short violent glitch every few seconds.
    private void AnimateTitle(float t, float dt)
    {
        if (titleMain == null)
            return;

        glitchCooldown -= dt;

        if (glitchCooldown <= 0f)
        {
            glitchRemaining = 0.16f;
            glitchCooldown = Random.Range(2.5f, 5.5f);
        }

        bool glitching = glitchRemaining > 0f;
        glitchRemaining -= dt;

        float split = glitching
            ? Random.Range(6f, 14f)
            : 2f + Mathf.Sin(t * 1.7f) * 0.8f;
        float jitterX = glitching ? Random.Range(-4f, 4f) : 0f;
        float jitterY = glitching ? Random.Range(-3f, 3f) : 0f;

        titleGhostMagenta.anchoredPosition = new Vector2(-split, jitterY);
        titleGhostCyan.anchoredPosition = new Vector2(split, -jitterY);
        titleMain.anchoredPosition = new Vector2(jitterX, 0f);
    }

    private void AnimateStatus()
    {
        float now = Time.unscaledTime;

        if (statusDot != null)
        {
            float alpha = Mathf.Sin(now * 5f) > 0f ? 1f : 0.15f;
            statusDot.color = new Color(Magenta.r, Magenta.g, Magenta.b, alpha);
        }

        if (statusText != null)
        {
            float noise = Mathf.PerlinNoise(now * 6f, 0.3f);
            statusText.color = new Color(Cyan.r, Cyan.g, Cyan.b, Mathf.Lerp(0.55f, 1f, noise));
        }
    }

    private void AnimateTicker()
    {
        if (tickerA == null)
            return;

        // Text width is only known once the font has been laid out.
        if (tickerWidth <= 1f)
        {
            tickerWidth = tickerA.preferredWidth;

            if (tickerWidth <= 1f)
                return;

            tickerA.rectTransform.sizeDelta = new Vector2(tickerWidth, 34f);
            tickerB.rectTransform.sizeDelta = new Vector2(tickerWidth, 34f);
        }

        float offset = (Time.unscaledTime * 70f) % tickerWidth;
        tickerA.rectTransform.anchoredPosition = new Vector2(-offset, 0f);
        tickerB.rectTransform.anchoredPosition = new Vector2(tickerWidth - offset, 0f);
    }

    private void HandleInput()
    {
        if (inputBlocked != null && inputBlocked())
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || items.Count == 0)
            return;

        if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            selected = (selected + 1) % items.Count;
        else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            selected = (selected - 1 + items.Count) % items.Count;

        if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            Click(selected);
    }

    private void AnimateItems(float dt)
    {
        for (int i = 0; i < items.Count; i++)
        {
            MenuItem item = items[i];

            item.hover = Mathf.MoveTowards(item.hover, i == selected ? 1f : 0f, dt * 8f);

            // Highlighted entry fills with its accent colour and nudges right.
            item.background.color = Color.Lerp(ButtonIdle, item.accent, item.hover);
            item.label.color = Color.Lerp(Color.white, Ink, item.hover);
            item.index.color = Color.Lerp(item.accent, Ink, item.hover);
            item.arrow.color = new Color(Ink.r, Ink.g, Ink.b, item.hover);

            item.entry.rect.anchoredPosition += new Vector2(item.hover * 14f, 0f);
        }
    }

    private void UpdateMission()
    {
        if (missionValues == null)
            return;

        int alive = TargetHealth.AliveCount;

        if (alive == shownHostiles)
            return;

        shownHostiles = alive;
        missionValues.text =
            "NEON DISTRICT 07\n" +
            "REACH EXTRACTION\n" +
            "<color=#FF2E99>" + alive + " ACTIVE</color>\n" +
            "3 LASER GATES\n" +
            "IMPULSE SHOTGUN";
    }

    // ---------- UI helpers ----------

    private Entry Register(RectTransform rect, float delay, float slide)
    {
        Entry entry = new Entry
        {
            rect = rect,
            group = rect.gameObject.AddComponent<CanvasGroup>(),
            basePosition = rect.anchoredPosition,
            delay = delay,
            slide = slide
        };

        entries.Add(entry);
        return entry;
    }

    private static RectTransform NewRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(parent, false);
        return go.AddComponent<RectTransform>();
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void Place(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 pivot,
        Vector2 position,
        Vector2 size)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMin;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static Image NewImage(string objectName, Transform parent, Sprite sprite, Color color)
    {
        RectTransform rect = NewRect(objectName, parent);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Text NewText(
        string objectName,
        Transform parent,
        string content,
        int size,
        Color color,
        TextAnchor alignment,
        FontStyle style)
    {
        RectTransform rect = NewRect(objectName, parent);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = style;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }
}
