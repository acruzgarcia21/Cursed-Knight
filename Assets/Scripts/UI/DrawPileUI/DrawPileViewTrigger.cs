using UnityEngine;
using UnityEngine.EventSystems;

public class DrawPileViewTrigger : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private CardViewDisplay cardViewDisplay;
    
    private DrawPileManager _drawPileManager;

    private void Awake()
    {
        _drawPileManager = FindAnyObjectByType<DrawPileManager>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OpenDrawPile();
    }

    public void OpenDrawPile()
    {
        cardViewDisplay.SetTitleText("Draw Pile View");
        cardViewDisplay.SetCurrentViewerToDrawPile();
        cardViewDisplay.DisplayCards(_drawPileManager.GetDrawPile());
    }
}
