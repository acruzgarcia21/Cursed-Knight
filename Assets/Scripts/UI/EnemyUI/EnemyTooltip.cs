using UnityEngine;

public sealed class EnemyTooltip : MonoBehaviour, ITooltipProvider
{
    [SerializeField] private Enemy enemy;

    public TooltipData GetTooltipData()
    {
        if (enemy == null || enemy.enemyData == null || enemy.currentEnemyHealth <= 0) return null;

        return new TooltipData(enemy.enemyData.enemyName,
            $"Health: {enemy.currentEnemyHealth} / {enemy.enemyData.enemyMaxHealth}\nBlock: {enemy.currentEnemyBlock}");
    }
}
