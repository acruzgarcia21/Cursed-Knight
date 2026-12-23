using UnityEngine;

public class SettingsDisplay : MonoBehaviour
{
    [SerializeField] private PauseMenuDisplay pauseMenu;
    [SerializeField] private AudioSettingsDisplay audioSettingsDisplay;
    [SerializeField] private GraphicsSettingsDisplay graphicsSettingsDisplay;
    [SerializeField] private AccessibilitySettingsDisplay accessibilitySettingsDisplay;
    [SerializeField] private RectTransform backButton;

    [SerializeField] private float backButtonOffsetWithReset = 230f;

    [Header("Panel Tabs")] 
    [SerializeField] private GameObject audioPanel;
    [SerializeField] private GameObject graphicsPanel;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private GameObject accessibilityPanel;
    
    private OptionsManager _optionsManager;

    private void Awake()
    {
        _optionsManager = FindAnyObjectByType<OptionsManager>();
    }

    private readonly MenuFocus _focus = new();
    private void LateUpdate() => _focus.LateUpdate();

    private PauseManager _hudPause;
    private bool _returnToPause;

    public void ShowSettingsFromPause()
    {
        _returnToPause = true;
        pauseMenu.HidePauseScreen();
        ShowSettingsScreen();
    }

    public void ShowSettingsFromHud()
    {
        var pause = FindAnyObjectByType<PauseManager>();
        if (pause == null || !pause.PauseForSettings()) return;

        _hudPause = pause;
        ShowSettingsScreen();
    }

    public void ShowSettingsScreen()
    {
        gameObject.SetActive(true);
        ShowAudioPanel();
        _focus.Reset(backButton.GetComponent<UnityEngine.UI.Button>());
    }

    public void HideSettingsScreen()
    {
        _optionsManager.SaveSettings();
        gameObject.SetActive(false);
        if (_returnToPause)
        {
            _returnToPause = false;
            pauseMenu.ShowPauseScreen();
        }
        else if (_hudPause != null)
        {
            _hudPause.ResumeGame();
            _hudPause = null;
        }
    }

    public bool IsSettingsScreenOpen()
    {
        return gameObject.activeSelf;
    }
    

    public void ShowAudioPanel()
    {
        HideAllPanels();
        audioPanel.SetActive(true);
        backButton.anchoredPosition = new Vector2(backButtonOffsetWithReset, backButton.anchoredPosition.y);
        audioSettingsDisplay.RefreshDisplay();
    }

    public void ShowGraphicsPanel()
    {
        HideAllPanels();
        graphicsPanel.SetActive(true);
        backButton.anchoredPosition = new Vector2(backButtonOffsetWithReset, backButton.anchoredPosition.y);
        graphicsSettingsDisplay.RefreshDisplay();
    }

    public void ShowControlsPanel()
    {
        HideAllPanels();
        controlsPanel.SetActive(true);
        backButton.anchoredPosition = new Vector2(0f, backButton.anchoredPosition.y);
    }

    public void ShowAccessibilityPanel()
    {
        HideAllPanels();
        accessibilityPanel.SetActive(true);
        accessibilitySettingsDisplay.RefreshDisplay();
        backButton.anchoredPosition = new Vector2(backButtonOffsetWithReset, backButton.anchoredPosition.y);
    }

    private void HideAllPanels()
    {
        audioPanel.SetActive(false);
        graphicsPanel.SetActive(false);
        controlsPanel.SetActive(false);
        accessibilityPanel.SetActive(false);
    }
}
