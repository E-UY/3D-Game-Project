using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu, pause menu, and win screen.
// Built entirely in code, same as the rest of the prototype.
public class GameMenu : MonoBehaviour
{
    public enum State { MainMenu, Playing, Paused, Won }

    public static GameMenu Instance { get; private set; }

    // True whenever a menu is on screen (or one just closed this frame,
    // so the click on PLAY/RESUME doesn't also fire the shotgun).
    public static bool IsOpen =>
        Instance != null &&
        (Instance.CurrentState != State.Playing ||
         Instance.stateChangedFrame == Time.frameCount);

    private int stateChangedFrame = -1;

    // Restart skips the title screen and drops you straight into the level.
    private static bool skipMainMenuOnce;

    public State CurrentState { get; private set; }

    private Font font;
    private GameObject mainPanel;
    private GameObject pausePanel;
    private GameObject winPanel;
    private GameObject controlsPanel;
    private Text winStatsText;
    private Text bestTimeText;

    // Saved on this computer between play sessions.
    private const string BestTimeKey = "VectorRun_BestTime";

    private float runStartTime;
    private int deaths;
    private int hostilesAtStart;

    private void Awake()
    {
        Instance = this;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        EnsureEventSystem();

        mainPanel = BuildMainMenu();
        pausePanel = BuildPauseMenu();
        winPanel = BuildWinScreen();
        controlsPanel = BuildControlsPanel();

        if (skipMainMenuOnce)
        {
            skipMainMenuOnce = false;
            StartRun();
        }
        else
        {
            SetState(State.MainMenu);
        }
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            return;

        // Esc does nothing in photo mode; P is the only way out.
        if (PhotoMode.Active)
            return;

        if (controlsPanel.activeSelf)
        {
            controlsPanel.SetActive(false);
            return;
        }

        if (CurrentState == State.Playing)
            SetState(State.Paused);
        else if (CurrentState == State.Paused)
            SetState(State.Playing);
    }

    // ---------- Game flow ----------

    public void StartRun()
    {
        runStartTime = Time.time;
        deaths = 0;
        hostilesAtStart = TargetHealth.AliveCount;
        SetState(State.Playing);
    }

    public void RegisterDeath()
    {
        deaths++;
    }

    public float RunTime => Time.time - runStartTime;

    public void ShowWin()
    {
        int destroyed = hostilesAtStart - TargetHealth.AliveCount;
        float time = RunTime;

        float best = GetBestTime();
        bool newBest = best <= 0f || time < best;

        if (newBest)
        {
            PlayerPrefs.SetFloat(BestTimeKey, time);
            PlayerPrefs.Save();
            best = time;
        }

        winStatsText.text =
            (newBest ? "NEW BEST TIME!\n" : "") +
            "Time   " + FormatTime(time) + "\n" +
            "Best   " + FormatTime(best) + "\n" +
            "Hostiles destroyed   " + destroyed + " / " + hostilesAtStart + "\n" +
            "Resets   " + deaths;

        winStatsText.color = newBest
            ? new Color(1f, 0.85f, 0.3f)
            : Color.white;

        SetState(State.Won);

        if (GameAudio.Instance != null)
            GameAudio.Instance.PlayWin();
    }

    // 0 means no run has been finished yet.
    public static float GetBestTime()
    {
        return PlayerPrefs.GetFloat(BestTimeKey, 0f);
    }

    private void ResetBestTime()
    {
        PlayerPrefs.DeleteKey(BestTimeKey);
        PlayerPrefs.Save();
        RefreshBestTimeLabel();
    }

    private void RefreshBestTimeLabel()
    {
        if (bestTimeText == null)
            return;

        float best = GetBestTime();
        bestTimeText.text = best > 0f
            ? "BEST TIME   " + FormatTime(best)
            : "BEST TIME   --:--";
    }

    private void Restart()
    {
        skipMainMenuOnce = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void BackToMainMenu()
    {
        skipMainMenuOnce = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetState(State state)
    {
        CurrentState = state;
        stateChangedFrame = Time.frameCount;

        mainPanel.SetActive(state == State.MainMenu);
        pausePanel.SetActive(state == State.Paused);
        winPanel.SetActive(state == State.Won);
        controlsPanel.SetActive(false);

        bool playing = state == State.Playing;

        // Freeze the world (enemies, obstacles, timer) while any menu is up.
        Time.timeScale = playing ? 1f : 0f;
        GameAudio.SetPaused(!playing);

        if (state == State.MainMenu)
            RefreshBestTimeLabel();

        Cursor.visible = !playing;
        Cursor.lockState = playing
            ? CursorLockMode.Locked
            : CursorLockMode.None;
    }

    public static string FormatTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        float rest = seconds - minutes * 60f;
        return minutes.ToString("00") + ":" + rest.ToString("00.00");
    }

    // ---------- UI building ----------

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        // Project uses the new Input System only, so the UI module must match.
        es.AddComponent<InputSystemUIInputModule>();
    }

    private GameObject BuildMainMenu()
    {
        GameObject panel = CreatePanel("MainMenu", new Color(0.01f, 0.01f, 0.04f, 0.82f));

        CreateLabel(panel.transform, "Title", "VECTOR//RUN", 64,
            new Color(0.05f, 0.8f, 1f), new Vector2(0f, 170f), new Vector2(900f, 90f));

        CreateLabel(panel.transform, "Tagline",
            "Your gun is your jetpack. Blast your way to extraction.", 20,
            new Color(1f, 0.3f, 0.7f), new Vector2(0f, 105f), new Vector2(900f, 40f));

        bestTimeText = CreateLabel(panel.transform, "BestTime", "", 22,
            new Color(1f, 0.72f, 0.2f), new Vector2(0f, 65f), new Vector2(600f, 36f));

        CreateButton(panel.transform, "PLAY", new Vector2(0f, 10f), StartRun);
        CreateButton(panel.transform, "CONTROLS", new Vector2(0f, -60f),
            () => controlsPanel.SetActive(true));
        CreateButton(panel.transform, "QUIT", new Vector2(0f, -130f), Quit);

        // Small button to clear the saved best time (handy before demos).
        Button reset = CreateButton(panel.transform, "RESET BEST", new Vector2(0f, -200f), ResetBestTime);
        reset.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 36f);

        return panel;
    }

    private GameObject BuildPauseMenu()
    {
        GameObject panel = CreatePanel("PauseMenu", new Color(0.01f, 0.01f, 0.04f, 0.7f));

        CreateLabel(panel.transform, "Title", "PAUSED", 52,
            Color.white, new Vector2(0f, 150f), new Vector2(600f, 80f));

        CreateButton(panel.transform, "RESUME", new Vector2(0f, 40f),
            () => SetState(State.Playing));
        CreateButton(panel.transform, "RESTART", new Vector2(0f, -30f), Restart);
        CreateButton(panel.transform, "CONTROLS", new Vector2(0f, -100f),
            () => controlsPanel.SetActive(true));
        CreateButton(panel.transform, "MAIN MENU", new Vector2(0f, -170f), BackToMainMenu);

        return panel;
    }

    private GameObject BuildWinScreen()
    {
        GameObject panel = CreatePanel("WinScreen", new Color(0.02f, 0.01f, 0.03f, 0.75f));

        CreateLabel(panel.transform, "Title", "EXTRACTION COMPLETE", 52,
            new Color(1f, 0.72f, 0.2f), new Vector2(0f, 170f), new Vector2(1000f, 80f));

        winStatsText = CreateLabel(panel.transform, "Stats", "", 24,
            Color.white, new Vector2(0f, 45f), new Vector2(700f, 180f));

        CreateButton(panel.transform, "PLAY AGAIN", new Vector2(0f, -90f), Restart);
        CreateButton(panel.transform, "MAIN MENU", new Vector2(0f, -160f), BackToMainMenu);

        return panel;
    }

    private GameObject BuildControlsPanel()
    {
        GameObject panel = CreatePanel("Controls", new Color(0f, 0f, 0f, 0.92f));

        CreateLabel(panel.transform, "Title", "CONTROLS", 44,
            new Color(0.05f, 0.8f, 1f), new Vector2(0f, 190f), new Vector2(600f, 70f));

        CreateLabel(panel.transform, "Body",
            "WASD  -  move\n" +
            "Mouse  -  look\n" +
            "Shift  -  sprint\n" +
            "Space  -  jump\n" +
            "Left click  -  impulse shotgun (knocks YOU back too)\n" +
            "Esc  -  pause\n" +
            "P  -  photo mode (freeze + free camera)\n\n" +
            "Shoot the floor behind you to launch across gaps.\n" +
            "Dodge the laser gates. Reach the yellow zone.",
            22, Color.white, new Vector2(0f, 20f), new Vector2(900f, 280f));

        CreateButton(panel.transform, "BACK", new Vector2(0f, -190f),
            () => panel.SetActive(false));

        return panel;
    }

    private GameObject CreatePanel(string name, Color background)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(transform, false);

        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = panel.AddComponent<Image>();
        image.color = background;

        return panel;
    }

    private Text CreateLabel(
        Transform parent,
        string name,
        string content,
        int size,
        Color color,
        Vector2 position,
        Vector2 dimensions)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);

        Text text = go.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;

        return text;
    }

    private Button CreateButton(
        Transform parent,
        string label,
        Vector2 position,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject go = new GameObject("Button_" + label);
        go.transform.SetParent(parent, false);

        Image image = go.AddComponent<Image>();
        image.color = new Color(0.08f, 0.1f, 0.2f, 0.95f);

        Button button = go.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.4f, 0.9f, 1f);
        colors.pressedColor = new Color(1f, 0.3f, 0.7f);
        button.colors = colors;
        button.onClick.AddListener(onClick);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(280f, 54f);

        Text text = CreateLabel(go.transform, "Label", label, 24,
            Color.white, Vector2.zero, new Vector2(280f, 54f));
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;

        return button;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}
