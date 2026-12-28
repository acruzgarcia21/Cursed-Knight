using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class RelicManager : MonoBehaviour
{
    public event Action OnRelicsChanged;
    
    [SerializeField] private RelicPoolData actOneRelicPool;
    [SerializeField] private RelicPoolData actTwoRelicPool;
    [SerializeField] private RelicPoolData actThreeRelicPool;
    
    [SerializeField] private RelicDatabase relicDatabase;
    
    private readonly List<RelicData> _relicCollection  = new();
    private readonly List<RelicData> _currentRelicPool = new();
    private readonly List<string> _declinedRelicIDs = new();
    private bool _reserveBossRelic;

    public void RunSetup(RunManager.CurrentAct currentAct)
    {
        _relicCollection.Clear();
        _declinedRelicIDs.Clear();

        LoadRelicPool(currentAct);
    }

    public void LoadRelicPool(RunManager.CurrentAct currentAct)
    {
        _currentRelicPool.Clear();
        // Only the first two bosses open the reward screen.
        _reserveBossRelic = currentAct != RunManager.CurrentAct.ActThree;
        
        switch (currentAct)
        {
            case RunManager.CurrentAct.ActOne:
                foreach (var relic in actOneRelicPool.GetRewardPool())
                {
                    _currentRelicPool.Add(relic);
                }
                break;
            case RunManager.CurrentAct.ActTwo:
                foreach (var relic in actTwoRelicPool.GetRewardPool())
                {
                    _currentRelicPool.Add(relic);
                }
                break;
            case RunManager.CurrentAct.ActThree:
                foreach (var relic in actThreeRelicPool.GetRewardPool())
                {
                    _currentRelicPool.Add(relic);
                }
                break;
        }

        RemoveUnavailableRelics();
    }

    private void RemoveUnavailableRelics()
    {
        _currentRelicPool.RemoveAll(relic => relic == null || _relicCollection.Contains(relic) ||
            _declinedRelicIDs.Contains(relic.GetRelicID()));
    }

    public RelicData SelectRelic(bool isBossReward)
    {
        if (_currentRelicPool.Count == 0) return null;
        if (_reserveBossRelic && !isBossReward && _currentRelicPool.Count == 1) return null;
        
        var randomIndex = Random.Range(0, _currentRelicPool.Count);
        return _currentRelicPool[randomIndex];
    }

    public void DeclineRelic(RelicData relic)
    {
        if (relic == null || !_currentRelicPool.Remove(relic)) return;

        _declinedRelicIDs.Add(relic.GetRelicID());
    }

    public IReadOnlyList<string> GetDeclinedRelicIDs()
    {
        return _declinedRelicIDs;
    }

    public bool TryClaimRelic(RelicData relic)
    {
        if (relic == null || !_currentRelicPool.Contains(relic) || _relicCollection.Contains(relic)) return false;

        AddRelicToCollection(relic);
        return true;
    }

    private void AddRelicToCollection(RelicData relic)
    {
        if (relic == null) return;
        if (_relicCollection.Contains(relic)) return;
        
        _relicCollection.Add(relic);

        if (!_currentRelicPool.Contains(relic)) return;
        
        _currentRelicPool.Remove(relic);
        OnRelicsChanged?.Invoke();
    }

    public IReadOnlyList<RelicData> GetRelicCollection()
    {
        return _relicCollection;
    }

    public void TriggerStartOfCombatEffects(Player player, EnemyManager enemyManager)
    {
        if (_relicCollection.Count <= 0) return;
        
        foreach (var relic in _relicCollection)
        {
            if (relic.GetTriggerTime() == RelicData.TriggerTime.StartOfCombat)
            {
                relic.ResolveEffect(player, enemyManager);
            }
        }
    }

    public void TriggerEndOfCombatEffects(Player player, EnemyManager enemyManager)
    {
        if (_relicCollection.Count <= 0) return;
        
        var wonCombat = !player.IsDead();

        foreach (var relic in _relicCollection)
        {
            var trigger = relic.GetTriggerTime();
            if (trigger == RelicData.TriggerTime.EndOfCombat || (wonCombat && trigger == RelicData.TriggerTime.Victory))
            {
                relic.ResolveEffect(player, enemyManager);
            }
        }
    }

    public void TriggerAttackThresholdHitEffect(Player player, EnemyManager enemyManager)
    {
        if (_relicCollection.Count <= 0) return;
        
        foreach (var relic in _relicCollection)
        {
            if (relic.GetRelicType() == RelicData.RelicType.Attack)
            {
                relic.ResolveEffect(player, enemyManager);
            }
        }
    }

    public void TriggerCorruptionOverflowEffect(Player player, EnemyManager enemyManager)
    {
        if (_relicCollection.Count <= 0) return;
        
        foreach (var relic in _relicCollection)
        {
            if (relic.GetTriggerTime() == RelicData.TriggerTime.CorruptionOverflow)
            {
                relic.ResolveEffect(player, enemyManager);
            }
        }
    }

    public void TriggerStartOfTurnEffects(Player player, EnemyManager enemyManager)
    {
        if (_relicCollection.Count <= 0) return;
        
        foreach (var relic in _relicCollection)
        {
            if (relic.GetTriggerTime() == RelicData.TriggerTime.StartOfTurn)
            {
                relic.ResolveEffect(player, enemyManager);
            }
        }
    }
    
    public void TriggerCriticalHealthEffects(Player player, EnemyManager enemyManager)
    {
        if (_relicCollection.Count <= 0) return;
        
        foreach (var relic in _relicCollection)
        {
            if (relic.GetTriggerTime() == RelicData.TriggerTime.CriticalHealth)
            {
                relic.ResolveEffect(player, enemyManager);
            }
        }
    }

    public bool IsKnownRelic(string relicID)
    {
        return relicDatabase != null && relicDatabase.HasRelic(relicID);
    }

    public void RestoreRelicsToRelicCollection(RunManager.CurrentAct currentAct,
        IReadOnlyList<string> savedRelicIDs, IReadOnlyList<string> declinedRelicIDs)
    {
        RunSetup(currentAct);
        _declinedRelicIDs.AddRange(declinedRelicIDs);
        RemoveUnavailableRelics();

        foreach (var savedRelicID in savedRelicIDs)
        {
            if (string.IsNullOrEmpty(savedRelicID))
            {
                Debug.LogError("RelicManager: Saved relic ID is invalid!");
                continue;
            }

            var relic = relicDatabase.GetRelicByID(savedRelicID);

            if (relic == null)
            {
                Debug.LogError($"RelicManager: Could not restore relic with ID: {savedRelicID}");
                continue;
            }

            AddRelicToCollection(relic);
        }
        OnRelicsChanged?.Invoke();
    }
}
