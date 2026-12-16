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
    private GameObject audioPanel;
    private Text winStatsText;
    private Text bestScoreText;

    // Saved on this computer between play sessions.
    private const string BestScoreKey = "VectorRun_BestScore";
    private Slider masterSlider;
    private Slider musicSlider;
    private Text masterValueText;
    private Text musicValueText;

    private float runStartTime;
    private int deaths;
    private int hostilesAtStart;
    private bool recoilBonus;

    private void Awake()
    {
        Instance = this;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        EnsureEventSystem();

        mainPanel = BuildMainMenu();
        pausePanel = BuildPauseMenu();
        winPanel = BuildWinScreen();
        controlsPanel = BuildControlsPanel();
        audioPanel = BuildAudioPanel();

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

        if (audioPanel.activeSelf)
        {
            audioPanel.SetActive(false);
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
        recoilBonus = false;
        hostilesAtStart = TargetHealth.AliveCount;
        SetState(State.Playing);
    }

    public void RegisterDeath()
    {
        deaths++;
    }

    public float RunTime => Time.time - runStartTime;

    // Score = run time minus a time bonus for each enemy defeated. Lower is better.
    // Team agreed on time + kills; the seconds-per-kill value is not decided yet.
    public const float SecondsSavedPerKill = 2f;

    // Extra time bonus for crossing the gap with recoil instead of a dash (once per run).
    public const float SecondsSavedByRecoil = 5f;

    public void AwardRecoilBonus()
    {
        recoilBonus = true;
    }

    public void ShowWin()
    {
        int destroyed = hostilesAtStart - TargetHealth.AliveCount;
        float gapBonus = recoilBonus ? SecondsSavedByRecoil : 0f;
        float score = Mathf.Max(0f, RunTime - destroyed * SecondsSavedPerKill - gapBonus);

        // Best score is saved on this computer between sessions. Lower is better.
        float best = GetBestScore();
        bool newBest = best <= 0f || score < best;

        if (newBest)
        {
            PlayerPrefs.SetFloat(BestScoreKey, score);
            PlayerPrefs.Save();
            best = score;
        }

        winStatsText.text =
            (newBest ? "NEW BEST SCORE!\n" : "") +
            "Time   " + FormatTime(RunTime) + "\n" +
            "Hostiles destroyed   " + destroyed + " / " + hostilesAtStart + "\n" +
            "Resets   " + deaths + "\n" +
            "Recoil bonus   " + (recoilBonus ? "-" + gapBonus + " s" : "none") + "\n" +
            "Score   " + FormatTime(score) + "\n" +
            "Best score   " + FormatTime(best);

        winStatsText.color = newBest
            ? new Color(1f, 0.85f, 0.3f)
            : Color.white;

        SetState(State.Won);

        // Win sting (it ignores the audio pause, so it plays over the win screen).
        if (GameAudio.Instance != null)
            GameAudio.Instance.PlayWin();
    }

    // 0 means no run has been finished yet.
    public static float GetBestScore()
    {
        return PlayerPrefs.GetFloat(BestScoreKey, 0f);
    }

    private void ResetBestScore()
    {
        PlayerPrefs.DeleteKey(BestScoreKey);
        PlayerPrefs.Save();
        RefreshBestScoreLabel();
    }

    private void RefreshBestScoreLabel()
    {
        if (bestScoreText == null)
            return;

        float best = GetBestScore();
        bestScoreText.text = best > 0f
            ? "BEST SCORE   " + FormatTime(best)
            : "BEST SCORE   --:--";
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
        audioPanel.SetActive(false);

        bool playing = state == State.Playing;

        // Freeze the world (enemies, obstacles, timer) while any menu is up.
        Time.timeScale = playing ? 1f : 0f;

        // Game sounds (laser hum, shots) stop while any menu is up.
        // The music keeps playing: MusicManager's source ignores this pause.
        GameAudio.SetPaused(!playing);

        if (state == State.MainMenu)
            RefreshBestScoreLabel();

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
        // The landing page lives in LandingPage.cs; GameMenu only supplies
        // the actions and tells it when keyboard input should be ignored
        // (the controls panel opens on top of it).
        GameObject panel = LandingPage.Build(
            transform,
            font,
            StartRun,
            ShowControls,
            ShowAudio,
            Quit,
            () => (controlsPanel != null && controlsPanel.activeSelf) ||
                  (audioPanel != null && audioPanel.activeSelf));

        AddBestScore(panel.transform);
        return panel;
    }

    // Best score + a small reset button, tucked under the landing page's
    // OPERATION BRIEF card on the right side of the screen.
    private void AddBestScore(Transform panel)
    {
        bestScoreText = CreateLabel(panel, "BestScore", "", 20,
            new Color(1f, 0.72f, 0.2f), Vector2.zero, new Vector2(330f, 30f));
        bestScoreText.alignment = TextAnchor.MiddleLeft;
        PlaceRight(bestScoreText.rectTransform, new Vector2(-64f, -128f), new Vector2(330f, 30f));

        Button reset = CreateButton(panel, "RESET BEST", Vector2.zero, ResetBestScore);
        PlaceRight(reset.GetComponent<RectTransform>(), new Vector2(-64f, -168f), new Vector2(150f, 32f));
        reset.GetComponentInChildren<Text>().fontSize = 16;

        RefreshBestScoreLabel();
    }

    // Anchors a rect to the right-middle of the screen, like the brief card.
    private static void PlaceRight(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private GameObject BuildPauseMenu()
    {
        GameObject panel = CreatePanel("PauseMenu", new Color(0.01f, 0.01f, 0.04f, 0.7f));

        CreateLabel(panel.transform, "Title", "PAUSED", 52,
            Color.white, new Vector2(0f, 150f), new Vector2(600f, 80f));

        CreateButton(panel.transform, "RESUME", new Vector2(0f, 40f),
            () => SetState(State.Playing));
        CreateButton(panel.transform, "RESTART", new Vector2(0f, -30f), Restart);
        CreateButton(panel.transform, "CONTROLS", new Vector2(0f, -100f), ShowControls);
        CreateButton(panel.transform, "AUDIO", new Vector2(0f, -170f), ShowAudio);
        CreateButton(panel.transform, "MAIN MENU", new Vector2(0f, -240f), BackToMainMenu);

        return panel;
    }

    private GameObject BuildWinScreen()
    {
        GameObject panel = CreatePanel("WinScreen", new Color(0.02f, 0.01f, 0.03f, 0.75f));

        CreateLabel(panel.transform, "Title", "EXTRACTION COMPLETE", 52,
            new Color(1f, 0.72f, 0.2f), new Vector2(0f, 170f), new Vector2(1000f, 80f));

        winStatsText = CreateLabel(panel.transform, "Stats", "", 24,
            Color.white, new Vector2(0f, 35f), new Vector2(700f, 200f));

        CreateButton(panel.transform, "PLAY AGAIN", new Vector2(0f, -110f), Restart);
        CreateButton(panel.transform, "MAIN MENU", new Vector2(0f, -180f), BackToMainMenu);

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
            "Space  -  jump (press again in the air to double jump)\n" +
            "Left Ctrl  -  dash (3 second cooldown)\n" +
            "Left click  -  impulse shotgun (knocks YOU back too)\n" +
            "Esc  -  pause\n" +
            "P  -  photo mode (freeze + free camera)\n\n" +
            "Cross the gap with a dash, or with one recoil shot for a bonus.\n" +
            "Dodge the laser gates. Reach the yellow zone.",
            22, Color.white, new Vector2(0f, 20f), new Vector2(900f, 280f));

        CreateButton(panel.transform, "BACK", new Vector2(0f, -190f),
            () => panel.SetActive(false));

        return panel;
    }

    private GameObject BuildAudioPanel()
    {
        GameObject panel = CreatePanel("AudioSettings", new Color(0f, 0f, 0f, 0.92f));

        CreateLabel(panel.transform, "Title", "AUDIO SETTINGS", 44,
            new Color(0.05f, 0.8f, 1f), new Vector2(0f, 190f), new Vector2(700f, 70f));

        CreateLabel(panel.transform, "Description",
            "Adjust the overall game volume and the looping soundtrack.",
            20, Color.white, new Vector2(0f, 140f), new Vector2(900f, 34f));

        float master = MusicManager.Instance != null
            ? MusicManager.Instance.MasterVolume
            : 1f;
        float music = MusicManager.Instance != null
            ? MusicManager.Instance.MusicVolume
            : 0.45f;

        masterSlider = CreateVolumeSlider(
            panel.transform,
            "MASTER VOLUME",
            new Vector2(0f, 70f),
            master,
            value => MusicManager.Instance?.SetMasterVolume(value),
            out masterValueText);

        musicSlider = CreateVolumeSlider(
            panel.transform,
            "MUSIC VOLUME",
            new Vector2(0f, -20f),
            music,
            value => MusicManager.Instance?.SetMusicVolume(value),
            out musicValueText);

        CreateLabel(panel.transform, "Credit",
            "MUSIC  //  KARL CASEY @ WHITE BAT AUDIO",
            16, new Color(0.62f, 0.72f, 0.9f),
            new Vector2(0f, -115f), new Vector2(900f, 30f));

        CreateButton(panel.transform, "BACK", new Vector2(0f, -190f),
            () => panel.SetActive(false));

        return panel;
    }

    private Slider CreateVolumeSlider(
        Transform parent,
        string label,
        Vector2 position,
        float initialValue,
        UnityEngine.Events.UnityAction<float> onChanged,
        out Text valueText)
    {
        CreateLabel(parent, "Label_" + label, label, 20, Color.white,
            new Vector2(-315f, position.y), new Vector2(180f, 40f));

        Text valueLabel = CreateLabel(parent, "Value_" + label, "",
            18, new Color(0.05f, 0.8f, 1f),
            new Vector2(255f, position.y), new Vector2(80f, 40f));
        valueText = valueLabel;

        GameObject sliderObject = new GameObject("Slider_" + label);
        sliderObject.transform.SetParent(parent, false);

        Image background = sliderObject.AddComponent<Image>();
        background.color = new Color(0.04f, 0.06f, 0.13f, 0.95f);

        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = sliderRect.anchorMax = sliderRect.pivot = new Vector2(0.5f, 0.5f);
        sliderRect.anchoredPosition = position;
        sliderRect.sizeDelta = new Vector2(430f, 24f);

        Slider slider = sliderObject.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight;

        GameObject fillObject = new GameObject("Fill");
        fillObject.transform.SetParent(sliderObject.transform, false);
        Image fillImage = fillObject.AddComponent<Image>();
        fillImage.color = new Color(0.05f, 0.8f, 1f, 0.9f);
        fillImage.raycastTarget = false;

        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0f, 0.2f);
        fillRect.anchorMax = new Vector2(1f, 0.8f);
        fillRect.offsetMin = new Vector2(8f, 0f);
        fillRect.offsetMax = new Vector2(-8f, 0f);
        slider.fillRect = fillRect;

        GameObject handleObject = new GameObject("Handle");
        handleObject.transform.SetParent(sliderObject.transform, false);
        Image handleImage = handleObject.AddComponent<Image>();
        handleImage.color = Color.white;

        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        handleRect.anchorMin = new Vector2(0f, 0.5f);
        handleRect.anchorMax = new Vector2(0f, 0.5f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);
        handleRect.sizeDelta = new Vector2(22f, 32f);
        slider.handleRect = handleRect;
        slider.targetGraphic = handleImage;

        slider.onValueChanged.AddListener(value =>
        {
            onChanged?.Invoke(value);
            valueLabel.text = Mathf.RoundToInt(value * 100f) + "%";
        });
        slider.value = Mathf.Clamp01(initialValue);
        valueLabel.text = Mathf.RoundToInt(slider.value * 100f) + "%";

        return slider;
    }

    private void ShowControls()
    {
        if (audioPanel != null)
            audioPanel.SetActive(false);

        if (controlsPanel != null)
            controlsPanel.SetActive(true);
    }

    private void ShowAudio()
    {
        if (controlsPanel != null)
            controlsPanel.SetActive(false);

        if (audioPanel != null)
            audioPanel.SetActive(true);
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
