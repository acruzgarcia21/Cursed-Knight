using System.Collections.Generic;
using UnityEngine;
using CursedKnight;

public class HandManager : MonoBehaviour
{
    public GameObject  cardPrefab;
    private GameObject _selectedCard;
    
    public Transform handTransform;
    
    public int maxCardsInHand;
    
    private readonly List<GameObject> _cardsInHand = new();
    
    private DiscardManager  _discardManager;
    private DrawPileManager _drawPileManager;
    private HandDisplay     _handDisplay;
    private ExhaustManager  _exhaustManager;

    private void Awake()
    {
        _discardManager  = FindAnyObjectByType<DiscardManager>();
        _drawPileManager = FindAnyObjectByType<DrawPileManager>();
        _handDisplay     = FindAnyObjectByType<HandDisplay>();
        _exhaustManager  = FindAnyObjectByType<ExhaustManager>();
    }
    
    public void BattleSetup(int setMaxHandSize)
    {
        ResetHand();

        _selectedCard  = null;
        maxCardsInHand = setMaxHandSize;
    }

    public void AddCardToHand(RuntimeCard runtimeCard)
    {
        if (runtimeCard == null) return;
        if (_cardsInHand.Count >= maxCardsInHand) return;
        
        // Instantiate card
        // 1. GameObject
        // 2. GameObject Position
        // 3. GameObject Rotation (Quaternion.identity = no rotation)
        // 4. Transform Parent
        var newCard = Instantiate(
            cardPrefab, 
            handTransform.position, 
            Quaternion.identity, 
            handTransform);
        
        var cardDisplay = newCard.GetComponent<CardDisplay>();

        if (cardDisplay == null)
        {
            Destroy(newCard);
            Debug.LogError("Card prefab is missing CardDisplay.");
            return;
        }

        cardDisplay.runtimeCard = runtimeCard;

        _cardsInHand.Add(newCard);
        _handDisplay.UpdateHandVisuals(_cardsInHand);
    }
    
    public void PrepareHandForTurn(int targetHandSize)
    {
        var numCardsInHand = _cardsInHand.Count;
        var numCardsToDraw = targetHandSize - numCardsInHand;

        if (numCardsToDraw <= 0) return;
        
        DrawCards(numCardsToDraw);
    }

    public void DrawCards(int numCardsToDraw)
    {
        for (var i = 0; i < numCardsToDraw; i++)
        {
            if (IsHandFull()) break;

            var cardToDraw = _drawPileManager.DrawCard();

            if (cardToDraw == null) break;

            AddCardToHand(cardToDraw);
        }
    }

    public void DiscardHand()
    {
        var cardsToRemove = new List<GameObject>();

        foreach (var cardObject in _cardsInHand)
        {
            var cardDisplay = cardObject.GetComponent<CardDisplay>();

            if (cardDisplay == null || cardDisplay.runtimeCard == null)
            {
                cardsToRemove.Add(cardObject);
                continue;
            }

            var runtimeCard = cardDisplay.runtimeCard;

            if (runtimeCard.retain) continue;
            if (runtimeCard.spectral)
            {
                _exhaustManager.AddToExhaustPile(runtimeCard);
                
            }
            else
            {
                _discardManager.AddToDiscardPile(runtimeCard);
            }

            cardsToRemove.Add(cardObject);
        }

        foreach (var cardObject in cardsToRemove)
        {
            _cardsInHand.Remove(cardObject);
            _handDisplay.RemoveCard(cardObject);
            Destroy(cardObject);
        }

        _handDisplay.UpdateHandVisuals(_cardsInHand);
    }

    public void DiscardRandomCards(int numCardsToDiscard, GameObject playedCard)
    {
        for (var i = 0; i < numCardsToDiscard; i++)
        {
            // The resolving card still occupies a hand slot until its effects finish.
            var excludedIndex = _cardsInHand.IndexOf(playedCard);
            var eligibleCount = _cardsInHand.Count - (excludedIndex >= 0 ? 1 : 0);
            if (eligibleCount == 0) break;

            var randomCardIndex = Random.Range(0, eligibleCount);
            if (excludedIndex >= 0 && randomCardIndex >= excludedIndex) randomCardIndex++;
            var cardObject = _cardsInHand[randomCardIndex];
            var cardDisplay = cardObject.GetComponent<CardDisplay>();

            if (cardDisplay != null && cardDisplay.runtimeCard != null)
            {
                _discardManager.AddToDiscardPile(cardDisplay.runtimeCard);
            }

            _cardsInHand.RemoveAt(randomCardIndex);
            _handDisplay.RemoveCard(cardObject);
            Destroy(cardObject);
        }

        _handDisplay.UpdateHandVisuals(_cardsInHand);
    }

    public void RemoveCardFromHand(GameObject cardToRemove)
    {
        if (cardToRemove == null) return;

        _cardsInHand.Remove(cardToRemove);
        ClearSelectedCard(cardToRemove);
        _handDisplay.RemoveCard(cardToRemove);
        _handDisplay.UpdateHandVisuals(_cardsInHand);
    }

    public bool IsHandFull()
    {
        return _cardsInHand.Count >= maxCardsInHand;
    }

    public void RefreshHandVisuals()
    {
        _handDisplay.UpdateHandVisuals(_cardsInHand);
    }
    
    public void CancelCardSelection()
    {
        if (_selectedCard == null) return;

        var movement = _selectedCard.GetComponent<CardMovement>();
        _selectedCard = null;
        if (movement != null) movement.DeselectCard();
    }

    public void SelectCard(GameObject card)
    {
        if (card == null || _selectedCard == card) return;

        CancelCardSelection();

        _selectedCard = card;
    }

    public void ClearSelectedCard(GameObject card)
    {
        if (_selectedCard != card) return;

        _selectedCard = null;
    }

    private void ResetHand()
    {
        var cardsToRemove = new List<GameObject>();

        foreach (var cardObject in _cardsInHand)
        {
            cardsToRemove.Add(cardObject);
        }

        foreach (var cardObject in cardsToRemove)
        {
            _cardsInHand.Remove(cardObject);
            _handDisplay.RemoveCard(cardObject);
            Destroy(cardObject);
        }

        _handDisplay.UpdateHandVisuals(_cardsInHand);
    }
}
