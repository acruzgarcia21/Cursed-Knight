using UnityEngine;
using UnityEngine.EventSystems;

public class PauseManager : MonoBehaviour
{
    [SerializeField] private PauseMenuDisplay pauseMenuDisplay;
    [SerializeField] private SettingsDisplay settingsDisplay;

    private SaveManager _saveManager;
    private OptionsManager _optionsManager;
    private RunManager _runManager;
    private Coroutine _warning;

    private bool _isGamePaused;

    private void Awake()
    {
        _saveManager    = FindAnyObjectByType<SaveManager>();
        _optionsManager = FindAnyObjectByType<OptionsManager>();
        _runManager     = FindAnyObjectByType<RunManager>();
        
        _saveManager.OnSaveFailed            += HandleSaveFailed;
        _optionsManager.OnSettingsSaveFailed += HandleSettingsSaveFailed;
        _runManager.OnRouteUnavailable       += HandleRouteUnavailable;
        _runManager.OnRunEnded               += HandleRunEnded;
    }

    private void OnDestroy()
    {
        if (_saveManager != null) _saveManager.OnSaveFailed -= HandleSaveFailed;
        if (_optionsManager != null) _optionsManager.OnSettingsSaveFailed -= HandleSettingsSaveFailed;
        if (_runManager != null) _runManager.OnRouteUnavailable -= HandleRouteUnavailable;
        if (_runManager != null) _runManager.OnRunEnded -= HandleRunEnded;
    }

    private void HandleRunEnded()
    {
        if (!_isGamePaused) return;
        if (settingsDisplay.IsSettingsScreenOpen()) settingsDisplay.HideSettingsScreen();
        ResumeGame();
    }

    private void HandleSettingsSaveFailed()
    {
        ShowWarning("<b>Settings could not be saved</b>" +
                    "\nChanges still apply for this session. Close Settings again to retry.");
    }

    private void HandleSaveFailed()
    {
        ShowWarning("<b>Checkpoint could not be saved</b>" +
                    "\nTry Save & Quit again before leaving the map.");
    }

    private void HandleRouteUnavailable()
    {
        ShowWarning("<b>This encounter is unavailable</b>" +
                    "\nChoose another route or use Save & Quit.");
    }

    private void ShowWarning(string message)
    {
        // The pause screen itself may be inactive.
        if (_warning != null) StopCoroutine(_warning);
        _warning = StartCoroutine(pauseMenuDisplay.ShowWarning(message));
    }

    private void Update()
    {
        if (_runManager.HasRunEnded()) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (settingsDisplay.IsSettingsScreenOpen())
            {
                settingsDisplay.HideSettingsScreen();
                return;
            }
            
            if (_isGamePaused) ResumeGame();
            else PauseGame();
        }
    }

    private void Start()
    {
        ResumeGame();
    }

    public void AbandonRun()
    {
        _saveManager.DisableRunSaving();
        _saveManager.DeleteRunSave();

        _isGamePaused = false;

        Time.timeScale = 1;
        
        Loader.Load(Loader.Scene.MainMenuScene);
    }

    public void SaveAndQuit()
    {
        // During combat we leave the last checkpoint intact.
        if (_saveManager.CanSaveRun() && !_saveManager.SaveRun()) return;
        
        _isGamePaused = false;

        Time.timeScale = 1;
        
        Loader.Load(Loader.Scene.MainMenuScene);
    }

    public bool GetIsGamePaused()
    {
        return _isGamePaused;
    }
    

    private void LateUpdate()
    {
        if (!_isGamePaused) return;

        // Automatic UI navigation can move focus through a full-screen pointer blocker.
        var events = EventSystem.current;
        var selected = events?.currentSelectedGameObject;
        if (selected == null) return;

        var modal = settingsDisplay.IsSettingsScreenOpen()
            ? settingsDisplay.transform
            : pauseMenuDisplay.ActivePanel;
        if (!selected.transform.IsChildOf(modal)) events.SetSelectedGameObject(null);
    }

    public bool PauseForSettings() => TryPause();

    private bool TryPause()
    {
        if (_isGamePaused || _runManager.HasRunEnded() || _runManager.IsTransitioning) return false;

        EventSystem.current?.SetSelectedGameObject(null);
        _isGamePaused = true;
        Time.timeScale = 0;
        return true;
    }

    public void PauseGame()
    {
        if (!TryPause()) return;
        
        pauseMenuDisplay.ShowPauseScreen();
    }

    public void ResumeGame()
    {
        _isGamePaused = false;

        Time.timeScale = 1;
        
        pauseMenuDisplay.HidePauseScreen();
    }
}
