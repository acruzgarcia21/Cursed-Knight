using System.Collections;
using System.Collections.Generic;
using CursedKnight;
using UnityEngine;

public class BattleRewardDisplay : MonoBehaviour
{
    public event System.Action OnRewardSelectionCompleted;
    
    [Header("Reward Screen Attributes")]
    [SerializeField] private GameObject victoryScreen;
    [SerializeField] private GameObject combatHand;
    [SerializeField] private GameObject rewardsContainer;
    [SerializeField] private GameObject continueButton;
    [SerializeField] private GameObject victoryText;
    [SerializeField] private GameObject cardsRewardScreen;
    [SerializeField] private GameObject cardRewardsButton;

    [Space(10)] [Header("Card Reward Attributes")]
    [SerializeField] private List<RectTransform> rewardCardPoints;

    [SerializeField] private GameObject cardPrefab;

    private readonly List<GameObject> _rewardCardObjects = new();
    private RewardManager _rewardManager;
    private AudioManager _audioManager;
    private OptionsManager _optionsManager;
    private int _pendingCardReveals;
    
    [Space(10)] [Header("Card Reward Spawn Animation")]
    [SerializeField] private float revealDuration = 0.25f;

    [SerializeField] private float startingHeight = 60f;

    [Space(10)] [Header("Relic Reward Attributes")] 
    [SerializeField] private GameObject relicRewardsButton;

    [SerializeField] private RelicRewardDisplay relicRewardDisplay;
    
    private void Awake()
    {
        _audioManager = FindAnyObjectByType<AudioManager>();
        _optionsManager = FindAnyObjectByType<OptionsManager>();
        victoryScreen.SetActive(false);
    }

    public void DisplayVictoryScreen(RelicData relicData, RewardManager rewardManager)
    {
        _rewardManager = rewardManager;
        combatHand.SetActive(false);
        victoryScreen.SetActive(true);
        relicRewardsButton.SetActive(relicData != null);
        relicRewardDisplay.DisplayRelic(relicData);
        ShowRewardSummary(true);
    }

    public void OnRelicChoice(bool takeRelic)
    {
        if (!relicRewardsButton.activeInHierarchy || Time.timeScale == 0f) return;

        relicRewardsButton.SetActive(false);
        _rewardManager.ResolveRelicReward(takeRelic);
        _audioManager.PlayButtonClickedSound();
    }

    private void ShowRewardSummary(bool offerCard)
    {
        cardsRewardScreen.SetActive(false);
        victoryText.SetActive(true);
        rewardsContainer.SetActive(true);
        continueButton.SetActive(true);
        cardRewardsButton.SetActive(offerCard);
    }
    
    public void DisplayCardRewardsScreen()
    {
        rewardsContainer.SetActive(false);
        continueButton.SetActive(false);
        victoryText.SetActive(false);
        cardsRewardScreen.SetActive(true);
    }

    public void DisplayRewardCard(List<Card> cardPool)
    {
        if (IsRevealingCards()) return;
        if (cardPrefab == null || !cardPrefab.TryGetComponent<CardDisplay>(out _) ||
            !cardPrefab.TryGetComponent<CardMovement>(out _) || !cardPrefab.TryGetComponent<CanvasGroup>(out _) ||
            !cardPrefab.TryGetComponent<RectTransform>(out _))
        {
            Debug.LogError("Cannot display rewards. Check the reward card prefab.");
            CompleteCardRewardSelection();
            return;
        }

        for (var i = 0; i < cardPool.Count; i++)
        {
            if (rewardCardPoints != null && i < rewardCardPoints.Count && rewardCardPoints[i] != null) continue;
            Debug.LogError("Missing card reward positions.");
            CompleteCardRewardSelection();
            return;
        }

        // Only occupied slots should participate in the centered layout group.
        for (int i = 0; i < rewardCardPoints.Count; i++)
            if (rewardCardPoints[i] != null) rewardCardPoints[i].gameObject.SetActive(i < cardPool.Count);

        _pendingCardReveals = cardPool.Count;
        
        for (var i = 0; i < cardPool.Count; i++)
        {
            var newCard = Instantiate(
                cardPrefab, 
                rewardCardPoints[i].position, 
                Quaternion.identity, 
                rewardCardPoints[i]);

            var rectTransform = newCard.GetComponent<RectTransform>();
            
            var canvasGroup = newCard.GetComponent<CanvasGroup>();
            
            var finalPosition = newCard.transform.localPosition;
            
            var startingPosition = new Vector3(finalPosition.x, finalPosition.y + startingHeight, finalPosition.z);

            newCard.transform.localPosition = startingPosition;
            
            canvasGroup.alpha = 0;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            
            _rewardCardObjects.Add(newCard);
            
            var cardDisplay = newCard.GetComponent<CardDisplay>();
            var cardMovement = newCard.GetComponent<CardMovement>();
            
            cardMovement.SetCardToRewardMode();

            var runtimeCard = new RuntimeCard(cardPool[i]);

            cardDisplay.runtimeCard = runtimeCard;
            
            StartCoroutine(
                RevealRewardCardAnimation(rectTransform, canvasGroup, finalPosition, i * 0.08f)
            );
        }
    }

    public IEnumerator RevealRewardCardAnimation(
        RectTransform rectTransform,
        CanvasGroup canvasGroup,
        Vector3 finalPosition,
        float delay
    )
    {
        yield return new WaitForSeconds(delay);
        _audioManager.PlayRewardCardRevealSound();

        if (_optionsManager.GetReduceMotion()) rectTransform.localPosition = finalPosition;

        var startingPosition = rectTransform.localPosition;
        var elapsedTime = 0f;

        while (elapsedTime < revealDuration)
        {
            elapsedTime += Time.deltaTime;
            var progress = Mathf.Clamp01(elapsedTime / revealDuration);

            rectTransform.localPosition = Vector3.Lerp(startingPosition, finalPosition, progress);
            canvasGroup.alpha = progress;

            yield return null;
        }

        rectTransform.localPosition = finalPosition;
        canvasGroup.alpha = 1f;
        _pendingCardReveals--;

        if (IsRevealingCards()) yield break;

        foreach (var card in _rewardCardObjects)
        {
            var cardCanvasGroup = card.GetComponent<CanvasGroup>();
            cardCanvasGroup.interactable = true;
            cardCanvasGroup.blocksRaycasts = true;
        }
    }

    public bool IsRevealingCards()
    {
        return _pendingCardReveals > 0;
    }

    public void CompleteCardRewardSelection()
    {
        ShowRewardSummary(false);

        CleanUpCardSelection();
    }

    public void OnSkipRewardCardSelection()
    {
        if (IsRevealingCards()) return;

        CompleteCardRewardSelection();
    }

    public void ContinueAfterRewards()
    {
        if (IsRevealingCards()) return;

        _rewardManager.ResolveRelicReward(false);
        relicRewardsButton.SetActive(false);
        OnRewardSelectionCompleted?.Invoke();
    }
    public void HideVictoryScreen()
    {
        victoryScreen.SetActive(false);
        combatHand.SetActive(true);
    }

    private void CleanUpCardSelection()
    {
        foreach (var card in _rewardCardObjects)
        {
            Destroy(card);
        }
        
        _rewardCardObjects.Clear();
    }
}
