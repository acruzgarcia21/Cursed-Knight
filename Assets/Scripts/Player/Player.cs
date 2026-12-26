using System;
using System.Collections;
using CursedKnight;
using UnityEngine;

public class Player : MonoBehaviour
{
    // =========================================================
    // PLAYER STATS
    // =========================================================

    [SerializeField] private float statusFeedbackPause = 0.25f;

    public int playerHealth;
    public int playerMaxHealth = 100;

    public int playerEnergy        = 3;
    public int playerEnergyPerTurn = 3;

    public int playerBlock;

    public int playerCorruption;
    public int playerMaxCorruption = 10;
    public int corruptionDamage    = 8;

    public int nextAttackEnergyReduction;

    public bool endlessAssaultTriggeredThisTurn;

    private int storedDamageToUse;

    private bool criticalHealthTriggered;

    private float criticalHealthThreshold = 0.3f;

    // =========================================================
    // REFERENCES
    // =========================================================

    private PlayerDisplay _playerDisplay;
    private UIDisplay _uiDisplay;
    private StatusManager _statusManager;
    private EnemyManager _enemyManager;
    private CombatFeedbackManager _combatFeedbackManager;
    private RelicManager _relicManager;
    private CardPlayManager _cardPlayManager;
    
    private CorruptionVisualEffects _corruptionVisualEffects;

    private void Awake()
    {
        _playerDisplay         = GetComponent<PlayerDisplay>();
        _statusManager         = GetComponent<StatusManager>();
        _combatFeedbackManager = GetComponent<CombatFeedbackManager>();

        _uiDisplay = FindAnyObjectByType<UIDisplay>();
        
        _enemyManager    = FindAnyObjectByType<EnemyManager>();
        _relicManager    = FindAnyObjectByType<RelicManager>();
        _cardPlayManager = FindAnyObjectByType<CardPlayManager>();
        
        _corruptionVisualEffects = FindAnyObjectByType<CorruptionVisualEffects>();

    }

    // =========================================================
    // BATTLE / TURN LIFECYCLE
    // =========================================================
    
    public void BattleSetup()
    {
        ClearNextAttackEnergyReduction();
        ResetEndlessAssaultTrigger();
        ClearBlock();
        ResetEnergy();
        
        criticalHealthTriggered = false;
    }
    
    public void StartRun()
    {
        playerHealth     = playerMaxHealth;
        playerCorruption = 0;
    }

    public void StartCombat()
    {
        _relicManager.TriggerStartOfCombatEffects(this, _enemyManager);
        _relicManager.TriggerStartOfTurnEffects(this, _enemyManager);
        
        _uiDisplay.UpdatePlayerEnergyText(this);
        _uiDisplay.UpdatePlayerCorruptionText(this);
    }

    public void StartTurn()
    {
        ClearBlock();
        ResetEnergy();
        ResetEndlessAssaultTrigger();
        
        ProcessStartTurnEffects();
        
        _relicManager.TriggerStartOfTurnEffects(this, _enemyManager);

        _uiDisplay.UpdatePlayerEnergyText(this);
        _uiDisplay.UpdatePlayerCorruptionText(this);
    }

    public IEnumerator EndTurn()
    {
        var hasPoison = HasStatus(StatusEffect.StatusType.Poison);
        ProcessEndTurnStatuses();
        if (IsDead()) yield break;
        if (hasPoison) yield return new WaitForSeconds(statusFeedbackPause);
        _statusManager.TickDurations();
        _uiDisplay.UpdatePlayerCorruptionText(this);

        if (!HasStatus(StatusEffect.StatusType.Corruption))
        {
            _corruptionVisualEffects.SetPlayerIsNotCorrupted();
        }
        
        _enemyManager.RefreshEnemyDisplays();
    }

    public void EndCombat()
    {
        _relicManager.TriggerEndOfCombatEffects(this, _enemyManager);
        _statusManager.ClearStatuses();
        _uiDisplay.UpdatePlayerCorruptionText(this);
        _corruptionVisualEffects.SetPlayerIsNotCorrupted();
    }
    
    // =========================================================
    // HEALTH
    // =========================================================

    public int GetPlayerCurrentHealth()
    {
        return playerHealth;
    }
    
    public void TakeDamage(int damage)
    {
        ApplyBlockableDamage(GetModifiedIncomingDamage(damage));
    }

    private void ApplyBlockableDamage(int modifiedDamage)
    {
        var initialHp = playerHealth;

        if (playerBlock > 0)
        {
            if (playerBlock >= modifiedDamage)
            {
                playerBlock -= modifiedDamage;
            }
            else
            {
                modifiedDamage -= playerBlock;
                playerBlock = 0;
                playerHealth -= modifiedDamage;
            }
        }
        else
        {
            playerHealth -= modifiedDamage;
        }

        playerHealth = Mathf.Clamp(playerHealth, 0, playerMaxHealth);


        if (playerHealth <= playerMaxHealth * criticalHealthThreshold && !criticalHealthTriggered)
        {
            criticalHealthTriggered = true;
            _relicManager.TriggerCriticalHealthEffects(this, _enemyManager);
        }

        var healthLost = initialHp - playerHealth;

        _combatFeedbackManager.ShowDamageNumber(healthLost);

        if (PlayerIsDead())
        {
            BattleManager.Instance.LoseBattle();
        }

        _playerDisplay.UpdatePlayerDisplay();
    }

    public void LoseHealth(int healthToLose)
    {
        var initialHp = playerHealth;

        playerHealth = Mathf.Max(0, playerHealth - healthToLose);

        var healthLost = initialHp - playerHealth;
        _combatFeedbackManager.ShowDamageNumber(healthLost);

        if (PlayerIsDead())
        {
            BattleManager.Instance.LoseBattle();
        }

        _playerDisplay.UpdatePlayerDisplay();
    }

    public void Heal(int heal)
    {
        playerHealth += heal;
        
        playerHealth = Mathf.Clamp(playerHealth, 0, playerMaxHealth);

        _playerDisplay.UpdatePlayerDisplay();
    }

    private bool PlayerIsDead()
    {
        return playerHealth == 0;
    }


    // =========================================================
    // BLOCK
    // =========================================================

    public void GainBlock(int block)
    {
        playerBlock += block;

        _playerDisplay.UpdatePlayerDisplay();
    }

    private void ClearBlock()
    {
        playerBlock = 0;

        _playerDisplay.UpdatePlayerDisplay();
    }


    // =========================================================
    // ENERGY
    // =========================================================

    public void SpendEnergy(int amount)
    {
        playerEnergy -= amount;
        playerEnergy = Mathf.Max(playerEnergy, 0);

        _playerDisplay.UpdatePlayerDisplay();
        _uiDisplay.UpdatePlayerEnergyText(this);
    }

    public void GainEnergy(int energy)
    {
        playerEnergy += energy;

        _playerDisplay.UpdatePlayerDisplay();
        _uiDisplay.UpdatePlayerEnergyText(this);
    }

    private void ResetEnergy()
    {
        playerEnergy = playerEnergyPerTurn;

        _uiDisplay.UpdatePlayerEnergyText(this);
    }


    // =========================================================
    // NEXT ATTACK ENERGY REDUCTION
    // =========================================================

    public void AddNextAttackEnergyReduction(int amount)
    {
        if (amount < 0) return;

        nextAttackEnergyReduction += amount;
    }

    public void ClearNextAttackEnergyReduction()
    {
        nextAttackEnergyReduction = 0;
    }


    // =========================================================
    // CORRUPTION
    // =========================================================

    public int GetCorruption()
    {
        return playerCorruption;
    }
    
    public void GainCorruption(int corruption)
    {
        if (corruption <= 0 || IsDead()) return;
        playerCorruption += corruption;

        _playerDisplay.UpdatePlayerDisplay();
        _uiDisplay.UpdatePlayerCorruptionText(this);

        if (playerCorruption < playerMaxCorruption) return;

        ProcessMaxCorruptionTriggeredEffects();
        TriggerCorruptionOverflow();
        if (IsDead()) return;
        
        _corruptionVisualEffects.PlayActivationPulse();
        _corruptionVisualEffects.SetPlayerIsCorrupted();

        if (HasStatus(StatusEffect.StatusType.Corruption))
        {
            _enemyManager.RefreshEnemyDisplays();
        }
    }

    private void TriggerCorruptionOverflow()
    {
        playerCorruption = 0;
        // Overflow is blockable, but is not an enemy hit amplified by Vulnerable.
        ApplyBlockableDamage(corruptionDamage);
        if (IsDead()) return;

        var corruptedStatus = new StatusEffect
        {
            statusType = StatusEffect.StatusType.Corruption,
            amount = 1,
            duration = 2
        };

        ApplyStatus(corruptedStatus);

        _relicManager.TriggerCorruptionOverflowEffect(this, _enemyManager);

        _playerDisplay.UpdatePlayerDisplay();
        _uiDisplay.UpdatePlayerCorruptionText(this);
    }


    // =========================================================
    // DAMAGE MODIFIERS
    // =========================================================

    public int GetModifiedAttackDamage(int baseDamage)
    {
        var modifiedDamage = baseDamage;

        if (_statusManager.HasStatus(StatusEffect.StatusType.Strength))
        {
            var strength =
                _statusManager.GetStatusAmount(StatusEffect.StatusType.Strength);

            modifiedDamage += strength;
        }

        if (_statusManager.HasStatus(StatusEffect.StatusType.Weak))
        {
            var weak =
                _statusManager.GetStatusAmount(StatusEffect.StatusType.Weak);

            modifiedDamage -= weak;
        }

        if (_statusManager.HasStatus(StatusEffect.StatusType.CorruptedSoul))
        {
            var damageIncrease =
                _statusManager.GetStatusAmount(StatusEffect.StatusType.CorruptedSoul);

            var corruptionScale = playerCorruption * damageIncrease;

            modifiedDamage += corruptionScale;
        }

        if (storedDamageToUse > 0)
        {
            modifiedDamage += storedDamageToUse;
        }

        if (modifiedDamage < 0)
        {
            modifiedDamage = 0;
        }
        
        return modifiedDamage;
    }

    public int GetModifiedBleedDamage(int baseBleedDamage)
    {
        var modifiedBleedDamage = baseBleedDamage;

        if (!_statusManager.HasStatus(StatusEffect.StatusType.BloodMoon))
        {
            return modifiedBleedDamage;
        }

        modifiedBleedDamage =
            Mathf.FloorToInt(modifiedBleedDamage * 1.5f);

        return modifiedBleedDamage;
    }

    private int GetModifiedIncomingDamage(int baseDamage)
    {
        var modifiedDamage = baseDamage;

        if (_statusManager.HasStatus(StatusEffect.StatusType.Vulnerable))
        {
            modifiedDamage =
                Mathf.FloorToInt(modifiedDamage * 1.5f);
        }

        return modifiedDamage;
    }


    // =========================================================
    // STATUS ACCESS
    // =========================================================

    public void ApplyStatus(StatusEffect statusEffect)
    {
        if (statusEffect == null) return;

        // Cap player penalties only. Reapplication still refreshes duration.
        var limit = statusEffect.statusType switch
        {
            StatusEffect.StatusType.Corruption => 1,
            StatusEffect.StatusType.Bleed => 3,
            StatusEffect.StatusType.Poison => 5,
            _ => int.MaxValue
        };
        if (limit != int.MaxValue)
        {
            var remaining = Mathf.Max(0, limit - GetStatusAmount(statusEffect.statusType));
            statusEffect = new StatusEffect
            {
                statusType = statusEffect.statusType,
                amount = Mathf.Min(remaining, statusEffect.amount),
                duration = statusEffect.duration
            };
        }

        _statusManager.ApplyStatus(statusEffect);
    }

    public int GetStatusDuration(StatusEffect.StatusType statusType)
    {
        return _statusManager.GetStatusDuration(statusType);
    }

    public bool HasStatus(StatusEffect.StatusType statusType)
    {
        return _statusManager.HasStatus(statusType);
    }

    public int GetStatusAmount(StatusEffect.StatusType statusType)
    {
        return _statusManager.GetStatusAmount(statusType);
    }

    public StatusEffect GetStatus(StatusEffect.StatusType statusType)
    {
        return _statusManager.GetStatus(statusType);
    }


    // =========================================================
    // STATUS PROCESSING
    // =========================================================

    private void ProcessStartTurnEffects()
    {
        if (_statusManager.HasStatus(StatusEffect.StatusType.DarkMomentum))
        {
            var energyToGain =
                _statusManager.GetStatusAmount(StatusEffect.StatusType.DarkMomentum);

            GainEnergy(energyToGain);
        }
    }

    private void ProcessEndTurnStatuses()
    {
        if (_statusManager.HasStatus(StatusEffect.StatusType.Poison))
        {
            var healthBefore = playerHealth;

            var statusAmount =
                _statusManager.GetStatusAmount(StatusEffect.StatusType.Poison);

            playerHealth = Mathf.Max(0, playerHealth - statusAmount);

            var healthLost = healthBefore - playerHealth;
            _combatFeedbackManager.ShowDamageNumber(healthLost);
        }

        if (PlayerIsDead())
        {
            BattleManager.Instance.LoseBattle();
        }

        _playerDisplay.UpdatePlayerDisplay();
    }

    public IEnumerator ProcessOnActionStatuses()
    {
        if (_statusManager.HasStatus(StatusEffect.StatusType.Bleed))
        {
            var healthBefore = playerHealth;

            var statusAmount =
                _statusManager.GetStatusAmount(StatusEffect.StatusType.Bleed);

            playerHealth = Mathf.Max(0, playerHealth - statusAmount);

            var healthLost = healthBefore - playerHealth;
            _combatFeedbackManager.ShowDamageNumber(healthLost);
            _playerDisplay.UpdatePlayerDisplay();

            if (PlayerIsDead())
            {
                BattleManager.Instance.LoseBattle();
                yield break;
            }

            if (healthLost > 0) yield return new WaitForSeconds(statusFeedbackPause);
        }

        if (_statusManager.HasStatus(StatusEffect.StatusType.Corruption))
        {
            var healthBefore = playerHealth;

            var statusAmount =
                _statusManager.GetStatusAmount(StatusEffect.StatusType.Corruption);

            playerHealth = Mathf.Max(0, playerHealth - statusAmount);

            var healthLost = healthBefore - playerHealth;
            _combatFeedbackManager.ShowDamageNumber(healthLost);
            _playerDisplay.UpdatePlayerDisplay();

            if (PlayerIsDead())
            {
                BattleManager.Instance.LoseBattle();
                yield break;
            }

            if (healthLost > 0) yield return new WaitForSeconds(statusFeedbackPause);
        }

        if (PlayerIsDead())
        {
            BattleManager.Instance.LoseBattle();
        }

        _playerDisplay.UpdatePlayerDisplay();
    }


    // =========================================================
    // POWER / TRIGGERED EFFECTS
    // =========================================================

    public void TriggerEndlessAssault()
    {
        endlessAssaultTriggeredThisTurn = true;
    }

    public int GetMaxHealth()
    {
        return playerMaxHealth;
    }

    public int GetCurrentBlockAmount()
    {
        return playerBlock;
    }
    public void ProcessCardTypeTriggeredEffects(Card.CardType cardType)
    {
        if (cardType != Card.CardType.Attack) return;

        if (_statusManager.HasStatus(StatusEffect.StatusType.ViciousResolve))
        {
            var blockToGain =
                _statusManager.GetStatusAmount(StatusEffect.StatusType.ViciousResolve);

            GainBlock(blockToGain);
        }
    }

    public void ProcessBleedAppliedTriggerEffects(Enemy enemy)
    {
        if (enemy == null) return;
        if (!_statusManager.HasStatus(StatusEffect.StatusType.BloodCurse)) return;

        var bleedBonusDamage = _statusManager.GetStatusAmount(StatusEffect.StatusType.BloodCurse);
        
        if (bleedBonusDamage < 0) return;
        enemy.LoseHealth(bleedBonusDamage);
    }

    public void StoreRelicDamage(int damageToStore)
    {
        storedDamageToUse = damageToStore;
    }

    public void ResetRelicDamage()
    {
        storedDamageToUse = 0;
    }
    
    public int GetStoredRelicDamage()
    {
        return storedDamageToUse;
    }

    public void RestoreRunState(int savedHealth, int savedMaxHealth, int savedCorruption)
    {
        playerHealth     = savedHealth;
        playerMaxHealth  = savedMaxHealth;
        playerCorruption = savedCorruption;
    }

    public bool IsDead()
    {
        return playerHealth <= 0;
    }

    private void ProcessMaxCorruptionTriggeredEffects()
    {
        var statusEffect =
            _statusManager.GetStatus(StatusEffect.StatusType.DarkCommunion);

        if (statusEffect == null) return;
        if (statusEffect.hasTriggered) return;
        if (statusEffect.statusToCreate == null) return;

        var statusToCreate = new StatusEffect
        {
            statusType = statusEffect.statusToCreate.statusType,
            amount     = statusEffect.statusToCreate.amount,
            duration   = statusEffect.statusToCreate.duration
        };

        ApplyStatus(statusToCreate);

        statusEffect.hasTriggered = true;
    }

    private void ResetEndlessAssaultTrigger()
    {
        endlessAssaultTriggeredThisTurn = false;
    }

    private void OnEnable()
    {
        _cardPlayManager.OnAttackThresholdHit += TriggerAttackThresholdHitEffect;
    }

    private void OnDisable()
    {
        _cardPlayManager.OnAttackThresholdHit -= TriggerAttackThresholdHitEffect;
    }

    private void TriggerAttackThresholdHitEffect()
    {
        _relicManager.TriggerAttackThresholdHitEffect(this, _enemyManager);
    }
}