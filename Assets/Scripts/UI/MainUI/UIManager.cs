using UnityEngine;

public class UIManager : MonoBehaviour
{
    private GameObject _endTurnConfirmationScreen;

    private RunManager _runManager;
    private TurnManager _turnManager;

    public bool IsTransitioning => _runManager.IsTransitioning;
    private MapDisplay _mapDisplay;
    private CardViewDisplay _cardViewDisplay;
    private OptionsManager _optionsManager;

    private void Awake()
    {
        _endTurnConfirmationScreen = FindAnyObjectByType<EndTurnConfirmationDisplay>(FindObjectsInactive.Include).gameObject;
        _runManager = FindAnyObjectByType<RunManager>();
        _turnManager = FindAnyObjectByType<TurnManager>();
        _mapDisplay = FindAnyObjectByType<MapDisplay>(FindObjectsInactive.Include);
        _cardViewDisplay = FindAnyObjectByType<CardViewDisplay>(FindObjectsInactive.Include);
        _optionsManager = FindAnyObjectByType<OptionsManager>();
        _endTurnConfirmationScreen.SetActive(false);
    }

    public bool IsConfirmingEndTurn()
    {
        return _endTurnConfirmationScreen.activeSelf;
    }

    public bool IsCombatInputBlocked()
    {
        return Time.timeScale == 0f || IsTransitioning || _mapDisplay.IsMapOpen() ||
               _cardViewDisplay.IsCardViewOpen() || IsConfirmingEndTurn();
    }

    public void OnEndTurnButtonClicked()
    {
        if (!_turnManager.CanAct()) return;

        if (_optionsManager.GetConfirmEndTurn())
        {
            _endTurnConfirmationScreen.SetActive(true);
            return;
        }

        _turnManager.EndTurn();
    }

    public void ConfirmEndTurn()
    {
        if (!IsConfirmingEndTurn() || Time.timeScale == 0f) return;

        _endTurnConfirmationScreen.SetActive(false);
        _turnManager.EndTurn();
    }

    public void CancelEndTurn()
    {
        _endTurnConfirmationScreen.SetActive(false);
    }
}
