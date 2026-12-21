using UnityEngine;

public class ShortcutManager : MonoBehaviour
{
    [SerializeField] private MapDisplay mapDisplay;
    [SerializeField] private CardViewDisplay cardViewDisplay;
    [SerializeField] private DeckViewTrigger deckViewTrigger;
    [SerializeField] private DrawPileViewTrigger drawPileViewTrigger;
    [SerializeField] private DiscardPileViewTrigger discardPileViewTrigger;
    [SerializeField] private ExhaustPileViewTrigger exhaustPileViewTrigger;
    [SerializeField] private UIManager uiManager;

    private PauseManager _pauseManager;
    private TurnManager _turnManager;

    private void Update()
    {
        if (!CanUseShortcuts()) return;
        
        if (Input.GetKeyDown(KeyCode.E)) uiManager.OnEndTurnButtonClicked();
        else if (Input.GetKeyDown(KeyCode.M)) ToggleMap();
        else if (Input.GetKeyDown(KeyCode.D)) ToggleCardView(CardViewDisplay.CurrentViewer.Deck);
        else if (Input.GetKeyDown(KeyCode.A)) ToggleCardView(CardViewDisplay.CurrentViewer.DrawPile);
        else if (Input.GetKeyDown(KeyCode.S)) ToggleCardView(CardViewDisplay.CurrentViewer.DiscardPile);
        else if (Input.GetKeyDown(KeyCode.X)) ToggleCardView(CardViewDisplay.CurrentViewer.ExhaustPile);
    }

    private void Awake()
    {
        _pauseManager = FindAnyObjectByType<PauseManager>();
        _turnManager = FindAnyObjectByType<TurnManager>(); 
    }

    private void ToggleMap()
    {
        if (cardViewDisplay.IsCardViewOpen()) cardViewDisplay.OnExitButton();

        if (mapDisplay.IsMapOpen()) mapDisplay.OnCloseButton();
        else mapDisplay.OpenViewMode();
    }

    private void ToggleCardView(CardViewDisplay.CurrentViewer viewer)
    {
        if (mapDisplay.IsMapOpen()) mapDisplay.OnCloseButton();

        if (cardViewDisplay.IsViewerOpen(viewer))
        {
            cardViewDisplay.OnExitButton();
            return;
        }

        if (cardViewDisplay.IsCardViewOpen()) cardViewDisplay.OnCardPopupExitButton();
        
        switch (viewer)
        {
            case CardViewDisplay.CurrentViewer.Deck:
                deckViewTrigger.OpenDeckView();
                break;
            case CardViewDisplay.CurrentViewer.DrawPile:
                drawPileViewTrigger.OpenDrawPile();
                break;
            case CardViewDisplay.CurrentViewer.DiscardPile:
                discardPileViewTrigger.OpenDiscardPile();
                break;
            case CardViewDisplay.CurrentViewer.ExhaustPile:
                exhaustPileViewTrigger.OpenExhaustPile();
                break;
        }
    }

    private bool CanUseShortcuts()
    {
        if (_pauseManager.GetIsGamePaused() || uiManager.IsTransitioning) return false;
        if (uiManager.IsConfirmingEndTurn()) return false;
        if (!_turnManager.IsCombatActive()) return false;

        return true;
    }
}
