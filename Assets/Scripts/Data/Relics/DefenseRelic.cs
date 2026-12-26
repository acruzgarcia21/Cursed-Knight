using UnityEngine;

[CreateAssetMenu(fileName = "New Defense Relic", menuName = "Relic/DefenseRelic")]

public class DefenseRelic : RelicData
{
    [Space(10)] [Header("Card Block")]
    [SerializeField] private int relicBlock;
    [SerializeField] private int retainedCardBlock;

    public override void ResolveEffect(Player player, EnemyManager enemyManager)
    {
        if (player == null) return;
        
        var block = relicBlock;
        if (retainedCardBlock > 0 && HasRetainedCard()) block += retainedCardBlock;
        if (block > 0) player.GainBlock(block);
        
        if (corruptionCost > 0) player.GainCorruption(corruptionCost);
    }

    // Turn-start relics resolve after discard and before the next draw.
    private static bool HasRetainedCard()
    {
        var hand = FindAnyObjectByType<HandManager>();
        if (hand == null || hand.handTransform == null) return false;

        foreach (Transform slot in hand.handTransform)
        {
            if (slot.TryGetComponent<CardDisplay>(out var display) && display.runtimeCard?.retain == true)
                return true;
        }

        return false;
    }
}
