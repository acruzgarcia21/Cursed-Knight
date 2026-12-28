using System.Collections.Generic;
using UnityEngine;

public class HandDisplay : MonoBehaviour
{
    public float fanSpread       = 7.5f;
    public float cardSpacing     = 100f;
    public float verticalSpacing = 100f;
    
    private int _hoveredCardIndex = -1;
    
    private GameObject _hoveredCard;

    private bool _activeCardControlsOwnPosition;
    private bool _cardInPlay;

    private readonly Dictionary<GameObject, Vector3>    _cardTargetPositions = new();
    private readonly Dictionary<GameObject, Quaternion> _cardTargetRotations = new();

    [SerializeField] private float handLerpFactor = 10f;
    [SerializeField] private float hoveredCardExtraWidth = 250f;
    [SerializeField] private float edgeHoveredExtraWidth = 250f;

    private OptionsManager _optionsManager;

    private void Awake()
    {
        _optionsManager = FindAnyObjectByType<OptionsManager>();
    }

    public void Update()
    {
        foreach (var (card, targetPosition) in _cardTargetPositions)
        {
            if (card == null) continue;

            if (card == _hoveredCard)
            {
                if (_activeCardControlsOwnPosition) continue;
                
                var currentPosition = card.transform.localPosition;
                var hoveredTargetPosition = new Vector3(targetPosition.x, currentPosition.y, currentPosition.z);

                card.transform.localPosition = Vector3.Lerp(
                    currentPosition,
                    hoveredTargetPosition,
                    _optionsManager.GetReduceMotion() ? 1f : handLerpFactor * Time.deltaTime);

                continue;
            }

            card.transform.localPosition = Vector3.Lerp(
                card.transform.localPosition,
                targetPosition,
                _optionsManager.GetReduceMotion() ? 1f : handLerpFactor * Time.deltaTime);
        }

        foreach (var (card, targetRotation) in _cardTargetRotations)
        {
            if (card == null) continue;
            if (card == _hoveredCard) continue;
            
            card.transform.localRotation = Quaternion.Lerp(
                card.transform.localRotation,
                targetRotation,
                _optionsManager.GetReduceMotion() ? 1f : handLerpFactor * Time.deltaTime);
        }
    }

    public void UpdateHandVisuals(List<GameObject> cardsInHand)
    {
        var cardCount = cardsInHand.Count;
        if (_cardInPlay && cardsInHand.Contains(_hoveredCard)) cardCount--;

        if (cardCount == 0) return;

        var hoveredIndex = _cardInPlay ? -1 : _hoveredCardIndex;
        var totalHandWidth = (cardCount - 1) * cardSpacing;

        if (hoveredIndex >= 0)
        {
            if (hoveredIndex == 0 || hoveredIndex == cardCount - 1)
            {
                totalHandWidth += edgeHoveredExtraWidth;
            }
            else
            {
                totalHandWidth += hoveredCardExtraWidth;
            }
        }

        var currentX = -totalHandWidth / 2f;

        var i = 0;
        foreach (var card in cardsInHand)
        {
            if (_cardInPlay && card == _hoveredCard) continue;

            if (cardCount == 1)
            {
                _cardTargetRotations[card] = Quaternion.identity;
                _cardTargetPositions[card] = Vector3.zero;
                return;
            }

            // Goes through every single card and goes through each rotation
            var rotationAngle = (fanSpread * (i - (cardCount - 1) / 2f));
            
            _cardTargetRotations[card] = Quaternion.Euler(0f, 0f, rotationAngle);

            // Give the hovered card extra room before it
            if (i == hoveredIndex)
            {
                if (hoveredIndex == cardCount - 1)
                {
                    currentX += edgeHoveredExtraWidth;
                }
                else if (hoveredIndex > 0)
                {
                    currentX += hoveredCardExtraWidth / 2f;
                }
            }

            var horizontalOffset = currentX;

            // Normalize card position between -1 and 1
            var normalizedPosition = (2f * i / (cardCount - 1f) - 1f);
            var verticalOffset = verticalSpacing * (1 - normalizedPosition * normalizedPosition);

            // Set card positions
            var targetPosition = new Vector3(horizontalOffset, verticalOffset, 0f);

            _cardTargetPositions[card] = targetPosition;

            // Move to the next normal card slot
            currentX += cardSpacing;

            // Give the hovered card extra room after it
            if (i == hoveredIndex)
            {
                if (hoveredIndex == 0)
                {
                    currentX += edgeHoveredExtraWidth;
                }
                else if (hoveredIndex < cardCount - 1)
                {
                    currentX += hoveredCardExtraWidth / 2f;
                }
            }
            i++;
        }
    }

    public void SetCardInPlay(bool inPlay)
    {
        _cardInPlay = inPlay;
    }

    public void SetHoveredCard(int cardIndex, GameObject hoveredCard)
    {
        _hoveredCardIndex = cardIndex;
        _hoveredCard = hoveredCard;
    }

    public void ClearHoveredCard()
    {
        _hoveredCardIndex = -1;
        _hoveredCard = null;
        
        LetHandControlPosition();
    }

    public void RemoveCard(GameObject card)
    {
        _cardTargetPositions.Remove(card);
        _cardTargetRotations.Remove(card);

        if (card == _hoveredCard)
        {
            _hoveredCardIndex = -1;
            _hoveredCard = null;
            
            LetHandControlPosition();
        }
        
    }

    public void LetActiveCardControlPosition()
    {
        _activeCardControlsOwnPosition = true;      
    }

    private void LetHandControlPosition()
    {
        _activeCardControlsOwnPosition = false;
        _cardInPlay = false;
    }
    
    public bool CanHoverCard(GameObject card)
    {
        return _hoveredCard == null || _hoveredCard == card;
    }
}