using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class MainMenuDisplay : MonoBehaviour
    {
        [SerializeField] private Button continueButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private GameObject title;
        [SerializeField] private GameObject buttonContainer;
        [SerializeField] private SettingsDisplay settingsPrefab;
        [SerializeField] private GameObject loadFailurePopup;
        [SerializeField] private Button dismissLoadFailureButton;
        [SerializeField] private TMP_Text failureTitle;
        [SerializeField] private TMP_Text failureMessage;

        private readonly MenuFocus _focus = new();
        private SettingsDisplay _settings;
        private OptionsManager _optionsManager;
        
        private bool _settingsOpen;
        private bool _settingsSaveFailed;
        private bool _isLoading;

        private void Start()
        {
            _optionsManager = GameManager.Instance.OptionsManager;
            _optionsManager.OnSettingsSaveFailed += HandleSettingsSaveFailed;
            
            continueButton.interactable = SaveManager.HasRunSave();
            _focus.Reset(buttonContainer.GetComponentInChildren<Button>());
            
            GameManager.Instance.AudioManager.PlayMainMenuMusic();

            if (GameManager.Instance.ConsumeRunLoadFailed())
            {
                loadFailurePopup.SetActive(true);
                _focus.Reset(dismissLoadFailureButton);
            }
        }

        private void OnDestroy()
        {
            if (_optionsManager != null) _optionsManager.OnSettingsSaveFailed -= HandleSettingsSaveFailed;
        }

        public void OnOptionsButtonClicked()
        {
            if (_isLoading || _settingsOpen || loadFailurePopup.activeSelf) return;

            // Clone only the SettingsScreen subtree from the gameplay Canvas prefab.
            if (_settings == null) _settings = Instantiate(settingsPrefab, transform.parent, false);

            _settingsOpen = true;
            title.SetActive(false);
            buttonContainer.SetActive(false);
            _settings.ShowSettingsScreen();
        }

        private void LateUpdate()
        {
            if (!_settingsOpen)
            {
                _focus.LateUpdate();
                return;
            }

            if (_settings.IsSettingsScreenOpen() && Input.GetKeyDown(KeyCode.Escape))
            {
                foreach (var dropdown in _settings.GetComponentsInChildren<TMP_Dropdown>())
                {
                    if (!dropdown.IsExpanded) continue;
                    dropdown.Hide();
                    return;
                }
                _settings.HideSettingsScreen();
            }

            // Back and Escape both close and save through SettingsDisplay.
            if (_settings.IsSettingsScreenOpen()) return;
            
            _settingsOpen = false;
            
            title.SetActive(true);
            buttonContainer.SetActive(true);
            
            if (_settingsSaveFailed)
            {
                failureTitle.text = "Unable to Save Settings";
                failureMessage.text = "Changes still apply for this session. Close Options again to retry.";
                loadFailurePopup.SetActive(true);
                _focus.Reset(dismissLoadFailureButton);
            }
            else _focus.Reset(optionsButton);
        }

        private void HandleSettingsSaveFailed()
        {
            _settingsSaveFailed = true;
        }

        public void OnDismissLoadFailureClicked()
        {
            loadFailurePopup.SetActive(false);
            
            if (_settingsSaveFailed) _focus.Reset(optionsButton);
            else _focus.Reset(continueButton.interactable ? continueButton : optionsButton);
            
            _settingsSaveFailed = false;
        }

        public void OnNewRunButtonClicked()
        {
            if (_isLoading) return;

            _isLoading = true;
            
            GameManager.Instance.SetRunStartRequest(GameManager.RunStartRequest.NewRun);
            Loader.Load(Loader.Scene.GameplayScene);
        }

        public void OnContinueButtonClicked()
        {
            if (_isLoading || !SaveManager.HasRunSave()) return;

            _isLoading = true;
            GameManager.Instance.SetRunStartRequest(GameManager.RunStartRequest.Continue);
            Loader.Load(Loader.Scene.GameplayScene);
        }

        public void OnQuitButtonClicked()
        {
            if (_isLoading) return;

            Application.Quit();
        }
    }
}
