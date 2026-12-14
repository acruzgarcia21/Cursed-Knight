using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyManager : MonoBehaviour
{
    public GameObject enemyPrefab;

    public Transform enemyContainer;
    
    public List<Transform> enemySpawnPositions = new();
    
    private readonly List<Enemy> _currentEnemies = new();
    
    private BattleManager _battleManager;
    private TurnManager _turnManager;

    private int enemiesKilled;
    private int pendingEnemyDeaths;
    
    private void Awake()
    {
        if (_battleManager == null)
        {
            _battleManager = FindAnyObjectByType<BattleManager>();
        }

        _turnManager = FindAnyObjectByType<TurnManager>();
    }

    public bool CanSpawnEncounter(EncounterData encounter)
    {
        if (encounter == null || encounter.enemies == null || encounter.enemies.Count == 0) return false;
        if (enemyPrefab == null || !enemyPrefab.TryGetComponent<Enemy>(out _)) return false;
        if (enemySpawnPositions == null || encounter.enemies.Count > enemySpawnPositions.Count) return false;

        for (var i = 0; i < encounter.enemies.Count; i++)
        {
            if (encounter.enemies[i] == null || enemySpawnPositions[i] == null) return false;
        }

        return true;
    }

    public void BattleSetup(EncounterData encounter)
    {
        enemiesKilled = 0;
        
        SpawnEncounter(encounter);

        foreach (var enemy in _currentEnemies)
        {
            enemy.InitializeIntent();
        }
    }

    public bool HasPendingDeaths()
    {
        return pendingEnemyDeaths > 0;
    }

    private void SpawnEncounter(EncounterData encounter)
    {
        if (encounter == null) return;

        var actualEnemyCount = Mathf.Min(encounter.enemies.Count, enemySpawnPositions.Count);

        for (var i = 0; i < actualEnemyCount; i++)
        {
            SpawnEnemy(encounter.enemies[i], enemySpawnPositions[i]);
        }
    }

    private Enemy SpawnEnemy(EnemyData enemyData, Transform spawnPosition)
    {
        var enemyObject = Instantiate(enemyPrefab,  spawnPosition.position, spawnPosition.rotation);
        enemyObject.transform.SetParent(enemyContainer, false);
        enemyObject.transform.localPosition = spawnPosition.localPosition;
        enemyObject.transform.localRotation = Quaternion.identity;
        enemyObject.transform.localScale = Vector3.one;
        
        var enemy = enemyObject.GetComponent<Enemy>();
        
        enemy.enemyData = enemyData;
        enemy.spawnPoint = spawnPosition;
        
        _currentEnemies.Add(enemy);
        enemy.BattleSetup();

        return enemy;
    }

    public void SummonEnemies(EnemyData enemyToSummon, int desiredLivingCount)
    {
        if (enemyToSummon == null || desiredLivingCount <= 0)
        {
            return;
        }

        var currentLivingCount = GetLivingEnemyCount(enemyToSummon);
        var enemiesNeeded = desiredLivingCount - currentLivingCount;

        if (enemiesNeeded <= 0)
        {
            return;
        }

        var availableSlots = GetAvailableSpawnSlots();
        var actualSummonCount = Mathf.Min(enemiesNeeded, availableSlots.Count);

        if (actualSummonCount <= 0)
        {
            Debug.LogWarning(
                $"Summon failed: no available spawn slots for " +
                $"{enemyToSummon.enemyName}."
            );

            return;
        }

        Debug.Log(
            $"Summoning {enemyToSummon.enemyName} | " +
            $"Currently alive: {currentLivingCount} | " +
            $"Desired count: {desiredLivingCount} | " +
            $"Actual summons: {actualSummonCount}"
        );

        for (var i = 0; i < actualSummonCount; i++)
        {
            var enemy = SpawnEnemy(enemyToSummon, availableSlots[i]);
            enemy.InitializeIntent();
        }
    }

    public IEnumerator ProcessEnemyTurn(Player player)
    {
        var currentEnemies = GetLivingEnemies();
        var seconds = 1.5f;
        
        foreach (var enemy in currentEnemies)
        {
            if (enemy == null) continue;
            
            yield return new WaitUntil(() => !HasPendingDeaths());
            
            if (!_turnManager.IsCombatActive() || player.IsDead()) yield break;
            
            if (enemy == null) continue;
            if (!_currentEnemies.Contains(enemy)) continue;

            yield return enemy.TakeTurn(player);
            
            yield return new WaitUntil(() => !HasPendingDeaths());

            if (!_turnManager.IsCombatActive() || player.IsDead()) yield break;

            yield return new WaitForSeconds(seconds);
        }

        yield return new WaitUntil(() => !HasPendingDeaths());
        
        if (!_turnManager.IsCombatActive() || player.IsDead()) yield break;
        
        foreach (var enemy in currentEnemies)
        {
            if (!_currentEnemies.Contains(enemy)) continue;
            
            enemy.SelectNextAction();
        }
    }

    public void RemoveEnemy(Enemy enemyToRemove)
    {
        if (!_currentEnemies.Remove(enemyToRemove)) return;

        enemiesKilled++;
        pendingEnemyDeaths++;
        
        StartCoroutine(ResolveEnemyDeath(enemyToRemove));
        
        RefreshEnemyIntents();
    }

    private IEnumerator ResolveEnemyDeath(Enemy enemy)
    {
        var enemyDisplay = enemy.GetComponent<EnemyVisualEffects>();

        if (enemyDisplay != null)
        {
            yield return enemyDisplay.FadeEnemy();   
        }
        
        Destroy(enemy.gameObject);
        
        pendingEnemyDeaths--;
        
        // Okay for now, will change later
        if (AllEnemiesDead() && pendingEnemyDeaths == 0)
        {
            BattleManager.Instance.WinBattle();
        }
    }

    public List<Enemy> GetLivingEnemies()
    {
        var livingEnemies = new List<Enemy>(_currentEnemies);
        return livingEnemies;
    }

    public Enemy GetLowestHealthAlly(Enemy healer)
    {
        Enemy healingTarget = null;
        
        var lowestHealthPercentage = 1f;
        var livingEnemies = GetLivingEnemies();

        foreach (var enemy in livingEnemies)
        {
            if (enemy == healer) continue;
            if (enemy.currentEnemyHealth >= enemy.enemyData.enemyMaxHealth) continue;

            var healthPercentage = (float)enemy.currentEnemyHealth / enemy.enemyData.enemyMaxHealth;

            if (healthPercentage >= lowestHealthPercentage) continue;

            lowestHealthPercentage = healthPercentage;
            healingTarget = enemy;
        }
        
        return healingTarget;
    }
    
    public Enemy GetRandomLivingAlly(Enemy requester)
    {
        var validAllies = new List<Enemy>();

        foreach (var enemy in GetLivingEnemies())
        {
            if (enemy == null) continue;
            if (enemy == requester) continue;

            validAllies.Add(enemy);
        }

        if (validAllies.Count == 0)
        {
            return null;
        }

        var randomIndex = Random.Range(0, validAllies.Count);
        return validAllies[randomIndex];
    }
    
    public bool HasInjuredAlly(Enemy requester)
    {
        return GetLowestHealthAlly(requester) != null;
    }

    public bool HasOtherLivingAlly(Enemy requester)
    {

        foreach (var enemy in GetLivingEnemies())
        {
            if (enemy == null) continue;
            if (enemy == requester) continue;

            return true;
        }

        return false;
    }
    
    public bool HasAvailableSpawnSlots(int requiredSlots)
    {
        return GetAvailableSpawnSlots().Count >= requiredSlots;
    }
    
    public int GetLivingEnemyCount(EnemyData enemyData)
    {
        if (enemyData == null)
        {
            return 0;
        }

        var livingCount = 0;

        foreach (var enemy in GetLivingEnemies())
        {
            if (enemy == null) continue;
            if (enemy.enemyData != enemyData) continue;

            livingCount++;
        }

        return livingCount;
    }

    public int GetNumEnemiesKilled()
    {
        return enemiesKilled;
    }

    public bool CanSummonToDesiredCount(EnemyData enemyToSummon, int desiredLivingCount)
    {
        if (enemyToSummon == null || desiredLivingCount <= 0)
        {
            return false;
        }

        var currentLivingCount = GetLivingEnemyCount(enemyToSummon);

        if (currentLivingCount >= desiredLivingCount)
        {
            return false;
        }

        return GetAvailableSpawnSlots().Count > 0;
    }

    public bool DoesAnyEnemyHaveStatus(StatusEffect.StatusType statusType)
    {
        foreach (var enemy in GetLivingEnemies())
        {
            if (!enemy.HasStatus(statusType)) continue;

            return true;
        }
        
        return false;
    }

    public void RefreshEnemyDisplays()
    {
        foreach (var enemy in GetLivingEnemies())
        {
            enemy.UpdateEnemyDisplay();
        }
    }

    private void RefreshEnemyIntents()
    {
        foreach (var enemy in GetLivingEnemies())
        {
            if (enemy == null) continue;

            enemy.RefreshIntentIfInvalid();
        }
    }
    
    private List<Transform> GetAvailableSpawnSlots()
    {
        var availableSpawnSlots = new List<Transform>();

        foreach (var position in enemySpawnPositions)
        {
            var isOccupied = false;
            
            foreach (var enemy in GetLivingEnemies())
            {
                if (enemy.spawnPoint != position) continue;

                isOccupied = true;
                break;
            }

            if (!isOccupied)
            {
                availableSpawnSlots.Add(position);
            }
        }

        return availableSpawnSlots;
    }

    private bool AllEnemiesDead()
    {
        return _currentEnemies.Count == 0;
    }
}
