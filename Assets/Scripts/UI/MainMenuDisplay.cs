using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class MainMenuDisplay : MonoBehaviour
    {
        [SerializeField] private Button continueButton;
        [SerializeField] private GameObject loadFailurePopup;
        [SerializeField] private Button dismissLoadFailureButton;

        private bool _isLoading;

        private void Start()
        {
            continueButton.interactable = SaveManager.HasRunSave();
            GameManager.Instance.AudioManager.PlayMainMenuMusic();

            if (GameManager.Instance.ConsumeRunLoadFailed())
            {
                loadFailurePopup.SetActive(true);
                dismissLoadFailureButton.Select();
            }
        }

        public void OnDismissLoadFailureClicked()
        {
            loadFailurePopup.SetActive(false);
            if (continueButton.interactable) continueButton.Select();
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
