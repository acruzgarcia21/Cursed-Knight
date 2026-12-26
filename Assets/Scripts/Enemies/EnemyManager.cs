using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyManager : MonoBehaviour
{
    public GameObject enemyPrefab;

    public Transform enemyContainer;
    
    [Header("Formations (children in spawn order)")]
    [SerializeField] private Transform singleFormation;
    [SerializeField] private Transform doubleFormation;
    [SerializeField] private Transform tripleFormation;
    [SerializeField] private Transform quadFormation;
    [SerializeField] private Transform bossSummonFormation;
    
    [SerializeField, Min(1f)] private float eliteScale = 1.25f;
    [SerializeField, Min(1f)] private float bossScale = 1.35f;

    private Transform _activeFormation;
    
    private readonly List<Enemy> _currentEnemies = new();
    
    private BattleManager _battleManager;
    private TurnManager _turnManager;

    private Player _player;
    private int _enemiesKilled;
    private int _pendingEnemyDeaths;
    
    private void Awake()
    {
        if (_battleManager == null)
        {
            _battleManager = FindAnyObjectByType<BattleManager>();
        }

        _turnManager = FindAnyObjectByType<TurnManager>();
        _player = FindAnyObjectByType<Player>();
    }

    // Previewing a map encounter must never change a running battle's slots.
    private Transform GetFormation(EncounterData encounter)
    {
        if (encounter.formation == EncounterData.Formation.Automatic)
        {
            return encounter.enemies.Count switch
            {
                1 => singleFormation,
                2 => doubleFormation,
                3 => tripleFormation,
                4 => quadFormation,
                _ => null
            };
        }

        return encounter.formation switch
        {
            EncounterData.Formation.Single => singleFormation,
            EncounterData.Formation.Double => doubleFormation,
            EncounterData.Formation.Triple => tripleFormation,
            EncounterData.Formation.Quad => quadFormation,
            EncounterData.Formation.BossSummon => bossSummonFormation,
            _ => null
        };
    }

    public bool CanSpawnEncounter(EncounterData encounter)
    {
        if (encounter == null || encounter.enemies == null || encounter.enemies.Count == 0) return false;
        if (enemyPrefab == null || !enemyPrefab.TryGetComponent<Enemy>(out _)) return false;
        
        var formation = GetFormation(encounter);
        
        if (enemyContainer == null || formation == null || formation.childCount < encounter.enemies.Count)
            return false;

        return !encounter.enemies.Contains(null);
    }

    public void BattleSetup(EncounterData encounter, bool isBossBattle)
    {
        _enemiesKilled = 0;
        _activeFormation = GetFormation(encounter);

        for (var i = 0; i < encounter.enemies.Count; i++)
        {
            var isBoss = isBossBattle && i == 0;
            SpawnEnemy(encounter.enemies[i], _activeFormation.GetChild(i), isBoss);
        }

        // Spread duplicate enemies across their pattern without changing turn order.
        for (int i = 0; i < _currentEnemies.Count; i++)
        {
            var enemy = _currentEnemies[i];
            int offset = 0;
            for (int j = 0; j < i; j++)
                if (_currentEnemies[j].enemyData == enemy.enemyData) offset++;
            enemy.InitializeIntent(offset);
        }
    }

    public bool HasPendingDeaths()
    {
        return _pendingEnemyDeaths > 0;
    }

    private Enemy SpawnEnemy(EnemyData enemyData, Transform spawnPosition, bool isBoss = false)
    {
        // Markers live inside formation groups. Spawned enemies stay siblings of those groups.
        var enemyObject = Instantiate(enemyPrefab, enemyContainer, false);
        enemyObject.transform.position = spawnPosition.position;
        enemyObject.transform.localRotation = Quaternion.identity;
        enemyObject.transform.localScale = Vector3.one;

        var artScale = enemyData.enemyType == EnemyData.EnemyType.Elite ? eliteScale : 1f;
        if (isBoss || enemyData.enemyType == EnemyData.EnemyType.Boss) artScale = bossScale;
        artScale *= enemyData.visualScale;

        // The base sprite box is 200 canvas units wide. Leave clearance between adjacent targets.
        if (_activeFormation == doubleFormation) artScale      = Mathf.Min(artScale, 1.72f);
        else if (_activeFormation == tripleFormation) artScale = Mathf.Min(artScale, 1.55f);
        else if (_activeFormation == quadFormation) artScale   = Mathf.Min(artScale, enemyData.quadScaleLimit);
        else if (_activeFormation == bossSummonFormation)
        {
            // Reserve the center slot for a 490-wide boss and 124-wide summons on either side.
            var bossSlot = spawnPosition == _activeFormation.GetChild(0);
            artScale = Mathf.Min(artScale, bossSlot ? 2.45f : 0.62f);
        }

        enemyObject.GetComponent<EnemyDisplay>().SetArtScale(artScale);

        var enemy = enemyObject.GetComponent<Enemy>();
        
        enemy.enemyData = enemyData;
        enemy.spawnPoint = spawnPosition;
        
        _currentEnemies.Add(enemy);
        enemy.BattleSetup();

        return enemy;
    }

    public void SummonEnemies(Enemy summoner, EnemyData enemyToSummon, int desiredLivingCount)
    {
        if (!_currentEnemies.Contains(summoner)) return;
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

        for (var i = 0; i < actualSummonCount; i++)
        {
            var enemy = SpawnEnemy(enemyToSummon, availableSlots[i]);
            enemy.Summoner = summoner;
            enemy.InitializeIntent();
        }
    }

    public IEnumerator ProcessEnemyTurn(Player player)
    {
        var currentEnemies = GetLivingEnemies();
        // Hide lasts through the player's turn, independent of enemy action order.
        foreach (var enemy in currentEnemies)
        {
            if (enemy != null && enemy.isHidden)
                yield return enemy.RevealAfterPlayerTurn();
        }

        const float seconds = 1.5f;
        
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

        // Only a confirmed kill can trigger Crimson Harvest, once per enemy.
        if (_player != null && !_player.IsDead() && enemyToRemove.HasStatus(StatusEffect.StatusType.Bleed))
        {
            var healing = _player.GetStatusAmount(StatusEffect.StatusType.CrimsonHarvest);
            if (healing > 0) _player.Heal(healing);
        }

        _enemiesKilled++;
        _pendingEnemyDeaths++;
        
        // Keep this death pending until the whole summon chain is queued.
        foreach (var child in GetLivingEnemies())
        {
            if (child.Summoner != enemyToRemove || !_currentEnemies.Contains(child)) continue;
            child.currentEnemyHealth = 0;
            RemoveEnemy(child);
        }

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
        
        _pendingEnemyDeaths--;
        
        // Okay for now, will change later
        if (AllEnemiesDead() && _pendingEnemyDeaths == 0)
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

    private int GetLivingEnemyCount(EnemyData enemyData)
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
        return _enemiesKilled;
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

        if (_activeFormation == null) return availableSpawnSlots;

        foreach (Transform position in _activeFormation)
        {
            var isOccupied = false;
            
            foreach (var enemy in _currentEnemies)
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
