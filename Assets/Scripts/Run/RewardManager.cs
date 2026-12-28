using System.Collections.Generic;
using CursedKnight;
using UnityEngine;
using Random = UnityEngine.Random;

public class RewardManager : MonoBehaviour
{
    [SerializeField] private BattleRewardDisplay battleRewardDisplay;

    [SerializeField] private RewardPoolData rewardPoolData;

    [SerializeField] private RewardPoolData actOneRewardPool;
    [SerializeField] private RewardPoolData actTwoRewardPool;
    [SerializeField] private RewardPoolData actThreeRewardPool;

    private readonly List<Card> _rewardPool = new();

    private DeckManager _deckManager;
    private RelicManager _relicManager;

    private bool _rewardCardHasBeenCollected;

    [Space(10)] [Header("Relic Rewards")]
    [SerializeField] private float relicRewardChance = 0.2f;

    private RelicData _pendingRelic;
    private bool _isBossReward;
    private int _relicsAwardedThisAct;
    private const int RandomRelicLimitPerAct = 2;

    private void Awake()
    {
        _deckManager  = FindAnyObjectByType<DeckManager>();
        _relicManager = FindAnyObjectByType<RelicManager>();
    }

    public void ActSetup(RunManager.CurrentAct currentAct)
    {
        _relicsAwardedThisAct = 0;

        rewardPoolData = currentAct switch
        {
            RunManager.CurrentAct.ActOne => actOneRewardPool,
            RunManager.CurrentAct.ActTwo => actTwoRewardPool,
            RunManager.CurrentAct.ActThree => actThreeRewardPool,
            _ => null
        };

        if (rewardPoolData == null)
        {
            Debug.LogError("Reward pool data is null!");
            return;
        }
    }

    public int GetRelicsAwardedThisAct()
    {
        return _relicsAwardedThisAct;
    }

    public void StartRewards(Map.MapNodeType currentNode, bool isFinalStage)
    {
        _rewardCardHasBeenCollected = false;

        _pendingRelic = null;
        _isBossReward = currentNode == Map.MapNodeType.Boss;

        if (_isBossReward || currentNode == Map.MapNodeType.Elite ||
            (isFinalStage && _relicsAwardedThisAct == 0) || RollRelicSelection())
        {
            _pendingRelic = _relicManager.SelectRelic(_isBossReward);
        }

        battleRewardDisplay.DisplayVictoryScreen(_pendingRelic, this);
    }

    public void ResolveRelicReward(bool takeRelic)
    {
        if (_pendingRelic == null) return;

        var relic = _pendingRelic;
        _pendingRelic = null;

        if (!takeRelic)
        {
            _relicManager.DeclineRelic(relic);
            return;
        }

        if (!_relicManager.TryClaimRelic(relic)) return;
        if (!_isBossReward) _relicsAwardedThisAct++;
    }

    public void OnOpenCardRewards()
    {
        if (_rewardCardHasBeenCollected || battleRewardDisplay.IsRevealingCards()) return;

        const int maxRewards = 3;
        _rewardPool.Clear();
        var pool = rewardPoolData != null ? rewardPoolData.GetRewardPool() : null;
        if (pool != null)
        {
            foreach (var card in pool)
            {
                if (card != null && !_rewardPool.Contains(card)) _rewardPool.Add(card);
            }
        }

        if (_rewardPool.Count == 0)
        {
            Debug.LogWarning("No valid card rewards available. Skipping card selection.");
            battleRewardDisplay.CompleteCardRewardSelection();
            return;
        }

        // Shuffle only the slots we will offer, without modifying the act's pool.
        var count = Mathf.Min(maxRewards, _rewardPool.Count);
        for (var i = 0; i < count; i++)
        {
            var index = Random.Range(i, _rewardPool.Count);
            (_rewardPool[i], _rewardPool[index]) = (_rewardPool[index], _rewardPool[i]);
        }

        _rewardPool.RemoveRange(count, _rewardPool.Count - count);
        battleRewardDisplay.DisplayCardRewardsScreen();
        battleRewardDisplay.DisplayRewardCard(_rewardPool);
    }

    public void AddSelectedRewardCardToDeck(Card card)
    {
        if (battleRewardDisplay.IsRevealingCards()) return;
        if (_rewardCardHasBeenCollected) return;
        
        _deckManager.AddCardToDeck(card);

        _rewardCardHasBeenCollected = true;
        
        battleRewardDisplay.CompleteCardRewardSelection();
    }

    public void RestoreRelicsRewardedThisAct(int relicsRewardedThisAct)
    {
        _relicsAwardedThisAct = relicsRewardedThisAct;
    }

    private bool RollRelicSelection()
    {
        if (_relicsAwardedThisAct >= RandomRelicLimitPerAct) return false;
        
        var randomFloat = Random.Range(0f, 1f);
        return randomFloat < relicRewardChance;
    }
}
