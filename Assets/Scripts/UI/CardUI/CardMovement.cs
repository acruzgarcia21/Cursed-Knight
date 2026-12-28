using System.Collections.Generic;
using CursedKnight;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;

public class CardMovement : MonoBehaviour,
    IDragHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    IPointerEnterHandler,
    IPointerExitHandler
{
    public event System.Action<RuntimeCard, CardMovement> OnCardViewClicked;
    
    private RectTransform _rectTransform;
    private Canvas        _canvas;
    private RectTransform _canvasRectTransform;

    private Vector2 _originalLocalPointerPosition;
    private Vector3 _originalPanelLocalPosition;
    private Vector3 _originalScale;

    private Player _player;
    
    private bool _cardHasBeenPlayed;
    private bool _playingFromSelection;

    private enum CardState
    {
        Idle,
        Hovering,
        Pressed,
        Dragging,
        Selected,
        Playing,
        RewardSelected,
        RemovalSelected,
        UpgradeSelected
    }

    private enum CardMode
    {
        Combat,
        Reward,
        CardView,
        CardPopupView
    }

    private CardState _currentState = CardState.Idle;

    private CardMode _cardMode = CardMode.Combat;

    private Quaternion _originalRotation;
    private Vector3    _originalPosition;

    private CardDisplay _cardDisplay;
    private HandDisplay _handDisplay;
    
    private CardPlayManager _cardPlayManager;
    private HandManager     _handManager;
    private TurnManager     _turnManager;
    private RewardManager   _rewardManager;
    private AudioManager    _audioManager;
    
    private CardVisualEffects _cardVisualEffects;

    private RectTransform _cardPlayPoint;
    private RectTransform _targetingPlayPoint;

    private int _originalSiblingIndex;

    private float _timeMouseClicked;
    
    [SerializeField] private float targetingDistance = 50f;
    [SerializeField] private float playDistance      = 200f;
    [SerializeField] private float cancelMargin      = 20f;

    private OptionsManager _optionsManager;

    [FormerlySerializedAs("moveSpeed")]
    [SerializeField] private float lerpFactor         = 10f;
    [SerializeField] private float selectedLerpFactor = 25f;
    [SerializeField] private float playLerpFactor     = 17f;
    [SerializeField] private float dragThreshold      = 15f;
    [SerializeField] private float clickThreshold     = 0.3f;
    [SerializeField] private float popupScale         = 1.5f;
    [SerializeField] private float removeCardSelectedScale = 1.15f;
    
    private TooltipDisplay _effectPanel;
    private bool _showingEffects;
    private float _hoverTime;
    private PointerEventData _previewPointer;
    private readonly List<RaycastResult> _targetHits = new();

    private void LateUpdate()
    {
        if (_cardMode == CardMode.Combat && !_cardHasBeenPlayed && _player != null)
        {
            Enemy target = null;
            if (_currentState == CardState.Playing && UsesTargetingArrow() && EventSystem.current != null)
            {
                _previewPointer ??= new PointerEventData(EventSystem.current);
                _previewPointer.position = Input.mousePosition;
                TryGetPlayTarget(_previewPointer, out target);
            }
            _cardDisplay.RefreshCombatValues(_player, target);
        }

        if (_currentState != CardState.Hovering || ArcRenderer.IsTargeting ||
            _cardDisplay.EffectTooltip == null || Time.timeScale == 0f)
        {
            HideEffects();
            return;
        }

        // Let the card lift out of the fan before anchoring its panel.
        _hoverTime += Time.unscaledDeltaTime;
        if (_showingEffects || _hoverTime < 0.2f || _effectPanel == null) return;
        _effectPanel.ShowTooltip(_cardDisplay.EffectTooltip, _rectTransform);
        _showingEffects = true;
    }

    private void HideEffects()
    {
        _hoverTime = 0f;
        if (_showingEffects && _effectPanel != null) _effectPanel.HideTooltip(_rectTransform);
        _showingEffects = false;
    }

    private void OnDisable() => HideEffects();

    private void Awake()
    {
        _optionsManager = FindAnyObjectByType<OptionsManager>();
        _effectPanel = FindAnyObjectByType<TooltipDisplay>(FindObjectsInactive.Include);
        _cardDisplay       = GetComponent<CardDisplay>();
        _rectTransform     = GetComponent<RectTransform>();
        _cardVisualEffects = GetComponent<CardVisualEffects>();

        _canvas = GetComponentInParent<Canvas>();
        if (_canvas == null) return;

        _canvasRectTransform = _canvas.GetComponent<RectTransform>();

        _originalScale    = _rectTransform.localScale;
        _originalPosition = _rectTransform.localPosition;
        _originalRotation = _rectTransform.localRotation;

        _player          = FindAnyObjectByType<Player>();
        
        _cardPlayManager = FindAnyObjectByType<CardPlayManager>();
        _handManager     = FindAnyObjectByType<HandManager>();
        _turnManager     = FindAnyObjectByType<TurnManager>();
        _rewardManager   = FindAnyObjectByType<RewardManager>();
        _audioManager    = FindAnyObjectByType<AudioManager>();
        
        _handDisplay     = FindAnyObjectByType<HandDisplay>();
        
        var playPoint = FindAnyObjectByType<CardPlayPoint>();

        if (playPoint != null)
        {
            _cardPlayPoint = playPoint.GetComponent<RectTransform>();
        }

        var targetPlayPoint = FindAnyObjectByType<TargetingCardPoint>();

        if (targetPlayPoint != null)
        {
            _targetingPlayPoint = targetPlayPoint.GetComponent<RectTransform>();
        }
    }

    private void Update()
    {
        if (_cardMode == CardMode.Combat && !_cardHasBeenPlayed &&
            _currentState != CardState.Idle && _currentState != CardState.Hovering &&
            !_turnManager.CanAct())
        {
            DeselectCard();
            return;
        }

        if ((_currentState == CardState.Selected 
             || (_currentState == CardState.Playing && _playingFromSelection)) && Input.GetMouseButtonDown(1))
        {
            ReturnToIdleState();
            return;
        }
        
        switch (_currentState)
        {
            case CardState.Hovering:

                _cardVisualEffects.HandleHoverState(_rectTransform, _originalScale, lerpFactor);

                if (_cardMode == CardMode.Combat)
                {
                    _cardVisualEffects.HandleRotationToUpright(_rectTransform, lerpFactor);
                    _cardVisualEffects.HandleHoverPosition(_rectTransform, _canvasRectTransform, lerpFactor);
                }
                
                break;

            case CardState.Pressed:
                
                _cardVisualEffects.HandleHoverState(_rectTransform, _originalScale, lerpFactor);
                _cardVisualEffects.HandleRotationToUpright(_rectTransform, lerpFactor);
                
                break;

            case CardState.Dragging:
                
                HandleDragState();
                break;

            case CardState.Selected:
                
                _cardVisualEffects.HandleHoverState(_rectTransform, _originalScale, lerpFactor);
                _cardVisualEffects.HandleRotationToUpright(_rectTransform, lerpFactor);
                
                HandleSelectedState();
                
                break;
            
            case CardState.RewardSelected:
                _cardVisualEffects.HandleGlowEffect(false);
                _cardVisualEffects.HandleScaleToNormal(_rectTransform, _originalScale, lerpFactor);
                break;
            
            case CardState.RemovalSelected:
            case CardState.UpgradeSelected:
                _cardVisualEffects.HandleHoverState(
                    _rectTransform, 
                    _originalScale * removeCardSelectedScale, 
                    lerpFactor
                    );
                break;

            case CardState.Playing:
                
                HandlePlayState();
                break;

            case CardState.Idle:
                
                if (_cardMode == CardMode.CardPopupView) break;
                _cardVisualEffects.HandleScaleToNormal(_rectTransform, _originalScale, lerpFactor);
                
                break;
        }
    }

    public void ReturnToIdleState()
    {
        var returningToHand = _cardMode == CardMode.Combat &&
            _currentState is CardState.Dragging or CardState.Selected or CardState.Playing;
        _currentState = CardState.Idle;
        
        if (_cardMode == CardMode.CardView )
        {
            _cardVisualEffects.HandleGlowEffect(false);
            _cardVisualEffects.ShowPlayArrow(false);
            return;
        }

        if (_cardMode == CardMode.CardPopupView) return;

        if (!returningToHand)
        {
            _rectTransform.localRotation = _originalRotation;
            _rectTransform.localPosition = _originalPosition;
        }

        _playingFromSelection = false;

        if (_cardMode == CardMode.Reward )
        {
            _cardVisualEffects.HandleGlowEffect(false);
            _cardVisualEffects.ShowPlayArrow(false);
            return;
        }

        _handManager.ClearSelectedCard(gameObject);
        _handDisplay.ClearHoveredCard();
        
        _rectTransform.SetSiblingIndex(_originalSiblingIndex);
        
        _handManager.RefreshHandVisuals();
        
        _cardVisualEffects.HandleGlowEffect(false);
        _cardVisualEffects.ShowPlayArrow(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_currentState != CardState.Idle) return;
        
        switch (_cardMode)
        {
            case CardMode.Reward or CardMode.CardView:
                _currentState = CardState.Hovering;
                _audioManager.PlayCardHoverSound();
                return;
            case CardMode.CardPopupView:
                _currentState = CardState.Idle;
                return;
        }

        if (!_handDisplay.CanHoverCard(gameObject)) return;


        _originalPosition     = _rectTransform.localPosition;
        _originalRotation     = _rectTransform.localRotation;
        _originalSiblingIndex = _rectTransform.GetSiblingIndex();

        _handDisplay.SetHoveredCard(_originalSiblingIndex, gameObject);
        _handManager.RefreshHandVisuals();
        
        BringCardToFront();
        _currentState = CardState.Hovering;
        
        _audioManager.PlayCardHoverSound();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_currentState != CardState.Hovering) return;

        ReturnToIdleState();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || Time.timeScale == 0f) return;
        if (_cardMode == CardMode.Combat && !_turnManager.CanAct()) return;

        if (_currentState == CardState.Selected)
        {
            ReturnToIdleState();
            return;
        }

        if (_currentState != CardState.Hovering) return;

        if (_cardMode == CardMode.Reward)
        {
            _currentState = CardState.RewardSelected;

            var rewardCardSelected = _cardDisplay.runtimeCard.cardData;
            _rewardManager.AddSelectedRewardCardToDeck(rewardCardSelected);
            return;
        }

        if (_cardMode == CardMode.CardView)
        {
            _currentState = CardState.Idle;
            _cardVisualEffects.HandleGlowEffect(false);
            
            OnCardViewClicked?.Invoke(_cardDisplay.runtimeCard, this);
            return;
        }
        
        if (_cardMode == CardMode.CardPopupView)
        {
            _currentState = CardState.Idle;
            return;
        }

        if (!TryGetHandPosition(eventData.position, out _originalLocalPointerPosition)) return;

        _handManager.SelectCard(gameObject);
        _timeMouseClicked = Time.time;
        _originalPanelLocalPosition = _rectTransform.localPosition;
        _currentState = CardState.Pressed;
    }

    private bool TryGetHandPosition(Vector2 screenPosition, out Vector2 position)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)_rectTransform.parent, screenPosition, _canvas.rootCanvas.worldCamera, out position);
    }

    private bool CanEnterPlay(Vector2 offset)
    {
        var distance = UsesTargetingArrow() ? targetingDistance : playDistance;

        // Keep the activation line independent of the fan and the hover animation.
        if (_currentState == CardState.Playing) distance -= Mathf.Min(cancelMargin, distance * 0.5f);

        return offset.y >= distance;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (_cardMode != CardMode.Combat || _cardHasBeenPlayed) return;
        if (eventData.button != PointerEventData.InputButton.Left) return;
        if (!_turnManager.CanAct())
        {
            DeselectCard();
            return;
        }

        var runtimeCard = _cardDisplay.runtimeCard;

        if (runtimeCard == null || runtimeCard.cardData == null)
        {
            Debug.LogWarning("Card has no RuntimeCard data.");
            ReturnToIdleState();
            return;
        }

        if (_playingFromSelection || _currentState == CardState.Selected) return;
        if (_currentState != CardState.Pressed && _currentState != CardState.Dragging &&
            _currentState != CardState.Playing) return;

        if (!TryGetHandPosition(eventData.position, out var pointerPosition))
        {
            ReturnToIdleState();
            return;
        }

        // A quick flick can finish before Unity sends another drag event.
        var offset = pointerPosition - _originalLocalPointerPosition;
        if (CanEnterPlay(offset))
        {
            if (!TryGetPlayTarget(eventData, out var targetEnemy) || (UsesTargetingArrow() && targetEnemy == null))
            {
                ReturnToIdleState();
                return;
            }

            var cardWasPlayed = _cardPlayManager.TryPlayCard(
                _player,
                runtimeCard,
                gameObject,
                targetEnemy
            );

            if (cardWasPlayed)
            {
                _cardHasBeenPlayed = true;
            }
            else
            {
                ReturnToIdleState();
            }

            return;
        }

        if (_currentState == CardState.Pressed && offset.magnitude < dragThreshold &&
            Time.time - _timeMouseClicked <= clickThreshold)
        {
            _originalLocalPointerPosition = pointerPosition;
            _handDisplay.LetActiveCardControlPosition();
            _currentState = CardState.Selected;
            return;
        }

        ReturnToIdleState();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !_turnManager.CanAct()) return;
        if (_currentState != CardState.Pressed && _currentState != CardState.Dragging) return;
        if (!TryGetHandPosition(eventData.position, out var pointerPosition)) return;

        var offset = pointerPosition - _originalLocalPointerPosition;
        if (_currentState == CardState.Pressed)
        {
            if (offset.magnitude < dragThreshold) return;

            _handDisplay.LetActiveCardControlPosition();
            _currentState = CardState.Dragging;
        }

        if (CanEnterPlay(offset))
        {
            EnterPlayState();
            return;
        }

        _rectTransform.localPosition = _originalPanelLocalPosition + (Vector3)offset;
    }

    public void SetCardToRemovalSelectedState()
    {
        _currentState = CardState.RemovalSelected;
    }

    public void SetCardToUpgradeSelectedState()
    {
        _currentState = CardState.UpgradeSelected;
    }

    private void HandleDragState()
    {
        _rectTransform.localRotation = Quaternion.identity;
    }

    private void HandlePlayState()
    {
        var playPoint = UsesTargetingArrow() ? _targetingPlayPoint : _cardPlayPoint;
        var targetPosition = _rectTransform.parent.InverseTransformPoint(playPoint.position);
        MoveActiveCard(targetPosition, playLerpFactor);

        if (!TryGetHandPosition(Input.mousePosition, out var pointerPosition)) return;

        var offset = pointerPosition - _originalLocalPointerPosition;
        if (!CanEnterPlay(offset))
        {
            _currentState = _playingFromSelection ? CardState.Selected : CardState.Dragging;
            _playingFromSelection = false;
            _cardVisualEffects.ShowPlayArrow(false);
            _handDisplay.SetCardInPlay(false);
            _handManager.RefreshHandVisuals();

            if (_currentState == CardState.Dragging)
            {
                _rectTransform.localPosition = _originalPanelLocalPosition + (Vector3)offset;
            }
            return;
        }

        if (_playingFromSelection && Input.GetMouseButtonDown(0))
        {
            var runtimeCard = _cardDisplay.runtimeCard;
            var pointerData = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
            if (!TryGetPlayTarget(pointerData, out var targetEnemy))
            {
                ReturnToIdleState();
                return;
            }

            if (UsesTargetingArrow())
            {
                if (targetEnemy == null) return;
    
                if (_cardPlayManager.TryPlayCard(_player, runtimeCard, gameObject, targetEnemy))
                {
                    _cardHasBeenPlayed = true;
                }
    
                return;
            }
    
            if (_cardPlayManager.TryPlayCard(_player, runtimeCard, gameObject, null))
            {
                _cardHasBeenPlayed = true;
            }
        }
    }

    private bool TryGetPlayTarget(PointerEventData eventData, out Enemy enemy)
    {
        enemy = null;
        if (EventSystem.current == null) return false;

        EventSystem.current.RaycastAll(eventData, _targetHits);

        foreach (var result in _targetHits)
        {
            enemy = result.gameObject.GetComponentInParent<Enemy>();
            if (enemy != null) return true;

            // A button or pile opens on release, after the card sees the mouse press.
            if (ExecuteEvents.GetEventHandler<IPointerClickHandler>(result.gameObject) != null) return false;
        }

        // Untargeted cards can be played over empty space.
        return true;
    }

    private bool UsesTargetingArrow()
    {
        var currentCard = _cardDisplay.runtimeCard;

        if (currentCard == null) return false;
        
        return currentCard.cardData.targetType == Card.TargetType.SingleEnemy;
    }

    private void EnterPlayState()
    {
        _currentState = CardState.Playing;

        _handDisplay.LetActiveCardControlPosition();
        _handDisplay.SetCardInPlay(true);
        _handManager.RefreshHandVisuals();
        _cardVisualEffects.ShowPlayArrow(UsesTargetingArrow());
    }

    private void MoveActiveCard(Vector3 targetPosition, float speed)
    {
        var blend = _optionsManager.GetReduceMotion() ? 1f : 1f - Mathf.Exp(-speed * Time.deltaTime);

        _rectTransform.localPosition = Vector3.Lerp(_rectTransform.localPosition, targetPosition, blend);
        _rectTransform.localRotation = Quaternion.identity;
    }

    private void BringCardToFront()
    {
        _rectTransform.SetAsLastSibling();
    }

    private void HandleSelectedState()
    {
        if (!TryGetHandPosition(Input.mousePosition, out var pointerPosition)) return;

        var offset = pointerPosition - _originalLocalPointerPosition;
        if (!CanEnterPlay(offset))
        {
            MoveActiveCard(_originalPanelLocalPosition + (Vector3)offset, selectedLerpFactor);
            return;
        }

        _playingFromSelection = true;
        EnterPlayState();
    }

    public void DeselectCard()
    {
        if (_cardHasBeenPlayed || _cardMode != CardMode.Combat) return;
        if (_currentState == CardState.Idle || _currentState == CardState.Hovering) return;

        ReturnToIdleState();
    }

    public void SetCardToRewardMode()
    {
        _cardMode = CardMode.Reward;
    }

    public void SetCardToCardViewMode()
    {
        _cardMode = CardMode.CardView;
    }

    public void SetCardToCardPopupViewMode()
    {
        _cardMode = CardMode.CardPopupView;
        _rectTransform.localScale = Vector3.one * popupScale;
    }
}
