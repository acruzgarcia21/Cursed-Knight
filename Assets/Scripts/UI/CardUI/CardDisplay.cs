using CursedKnight;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardDisplay : MonoBehaviour
{
    [System.NonSerialized] public RuntimeCard runtimeCard;

    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Text Attributes")]
    [SerializeField] private TMP_Text cardName;
    [SerializeField] private TMP_Text cardEnergyCost;
    [SerializeField] private TMP_Text cardDescription;
    [SerializeField] private TMP_Text cardCorruptionGain;
    [SerializeField] private TMP_Text cardType;

    [Space(10)] [Header("Frame Attributes")] 
    [SerializeField] private Image cardFrame;

    [SerializeField] private Image cardArt;
    [SerializeField] private Sprite attackCardFrame;
    [SerializeField] private Sprite defenseCardFrame;
    [SerializeField] private Sprite utilityCardFrame;
    [SerializeField] private Sprite powerCardFrame;

    [SerializeField] private Image cardBackground;
    [SerializeField] private Sprite attackBackground;
    [SerializeField] private Sprite defenseBackground;
    [SerializeField] private Sprite utilityBackground;
    [SerializeField] private Sprite powerBackground;

    private DisplayState _displayState = DisplayState.Current;

    private enum DisplayState
    {
        Current,
        UpgradePreview
    }

    private int _shownCost;
    private int _shownDamage;
    public TooltipData EffectTooltip { get; private set; }

    internal void RefreshCombatValues(Player player, Enemy target)
    {
        if (_displayState != DisplayState.Current || runtimeCard == null) return;
        var data = runtimeCard.cardData;
        int cost = CardPlayManager.GetEnergyCost(player, runtimeCard);
        if (_shownCost != cost)
        {
            _shownCost = cost;
            cardEnergyCost.text = FormatValue(cost, data.GetCardEnergyCost(runtimeCard.isUpgraded), true);
        }

        if (data is not Attack attack) return;
        int damage = CardPlayManager.GetAttackDamage(player, runtimeCard);
        if (target != null && !target.isHidden && target.currentEnemyHealth > 0)
            damage = target.GetModifiedIncomingDamage(damage);
        if (_shownDamage == damage) return;
        _shownDamage = damage;
        cardDescription.text = Highlight(GetCardDescription(attack, runtimeCard.isUpgraded, damage));
    }

    private static string FormatValue(int value, int original, bool lowerIsBetter = false)
    {
        if (value == original) return value.ToString();
        string color = (value < original) == lowerIsBetter ? "#91F5A4" : "#FF928C";
        return $"<color={color}>{value}</color>";
    }

    private static readonly Dictionary<string, string> Effects = new()
    {
        ["Weak"] = "Each stack reduces attack damage by 1 per hit.",
        ["Bleed"] = "The enemy loses HP equal to its Bleed after acting, bypassing Block.",
        ["Vulnerable"] = "Incoming attacks deal 50% more damage, rounded down.",
        ["Strength"] = "Each stack adds 1 damage to every attack hit.",
        ["Corruption"] = "Filling the meter resets it and deals damage you can Block.",
        ["Retain"] = "Stays in your hand when your turn ends.",
        ["Exhaust"] = "Leaves play for the rest of this battle.",
        ["Spectral"] = "Exhausts at the end of your turn if still in hand.",
        ["Block"] = "Absorbs incoming damage before you lose HP.",
        ["Energy"] = "Spend Energy to play cards. It refreshes each turn.",
        ["Draw"] = "Take cards from your draw pile into your hand.",
        ["Discard"] = "Discarded cards can return when the draw pile is replenished."
    };

    private static readonly Regex Keywords = new(
        @"\b(" + string.Join("|", Effects.Keys) + @"|bleeding|Exhausted)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string Highlight(string text) => Keywords.Replace(text, "<color=#D9A6FF>$&</color>");

    private static TooltipData BuildTooltip(string text)
    {
        var entries = new List<string>();
        foreach (Match match in Keywords.Matches(text))
        {
            string term = match.Value.ToLowerInvariant();
            string key = term switch
            {
                "bleeding" => "Bleed",
                "exhausted" => "Exhaust",
                _ => char.ToUpperInvariant(term[0]) + term.Substring(1)
            };
            if (!entries.Contains(key)) entries.Add(key);
        }
        if (entries.Count == 0) return null;
        if (entries.Count == 1) return new TooltipData(Highlight(entries[0]), Effects[entries[0]]);
        return new TooltipData("Card Effects", string.Join("\n\n",
            entries.ConvertAll(key => $"<color=#D9A6FF>{key}</color> — {Effects[key]}")));
    }

    private void Start()
    {
        UpdateCardDisplay();
    }

    public CanvasGroup GetCanvasGroup()
    {
        return canvasGroup;
    }

    public void SetToUpgradePreview()
    {
        _displayState = DisplayState.UpgradePreview;
        UpdateCardDisplay();
    }

    private void UpdateCardDisplay()
    {
        if (runtimeCard == null || runtimeCard.cardData == null)
        {
            Debug.LogWarning("CardDisplay has no RuntimeCard data.");
            return;
        }

        var cardData = runtimeCard.cardData;

        var isUpgraded = _displayState == DisplayState.UpgradePreview || runtimeCard.isUpgraded;

        cardName.text = isUpgraded ? $"{cardData.cardName}+" : cardData.cardName;

        _shownCost = cardData.GetCardEnergyCost(isUpgraded);
        _shownDamage = cardData is Attack attack ? attack.GetAttackDamage(isUpgraded) : 0;
        cardEnergyCost.text = _shownCost.ToString();
        var description = GetCardDescription(cardData, isUpgraded, _shownDamage);
        EffectTooltip = BuildTooltip(description);
        cardDescription.text = Highlight(description);
        cardCorruptionGain.text = cardData.GetCardCorruptionGain(isUpgraded).ToString();
        cardType.text = cardData.cardType.ToString();

        if (cardFrame != null)
        {
            cardFrame.sprite = cardData.cardType switch
            {
                Card.CardType.Attack => attackCardFrame,
                Card.CardType.Defense => defenseCardFrame,
                Card.CardType.Utility => utilityCardFrame,
                Card.CardType.Power => powerCardFrame,
                _ => cardFrame.sprite
            };
        }

        if (cardBackground != null)
        {
            cardBackground.sprite = cardData.cardType switch
            {
                Card.CardType.Attack => attackBackground,
                Card.CardType.Defense => defenseBackground,
                Card.CardType.Utility => utilityBackground,
                Card.CardType.Power => powerBackground,
                _ => cardBackground.sprite
            };
        }

        cardArt.sprite = cardData.cardSprite;
        cardArt.enabled = cardData.cardSprite != null;
    }

    private string GetCardDescription(Card cardData, bool isUpgraded, int damage)
    {
        var description = cardData.cardDescription;
        if (cardData is Attack { scalesWithCorruption: true })
            description = description.Replace("Increase this damage by {corruptionDamage} for each Corruption you have.",
                "Scales by {corruptionDamage} per Corruption.");

        description = description
            .Replace("{corruption}", cardData.GetCardCorruptionGain(isUpgraded).ToString())
            .Replace("{draw}", cardData.GetCardsToDraw(isUpgraded).ToString())
            .Replace("{discard}", cardData.GetCardsToDiscardRandomly(isUpgraded).ToString())
            .Replace("{drawFromDiscard}", cardData.GetCardsToDrawFromDiscard(isUpgraded).ToString())
            .Replace("{healthGain}", cardData.GetCardHealthGain(isUpgraded).ToString())
            .Replace("{healthLoss}", cardData.GetCardHealthLoss(isUpgraded).ToString())
            .Replace("{energyGain}", cardData.GetCardEnergyGain(isUpgraded).ToString())
            .Replace("{statusAmount}", cardData.GetStatusAmount(isUpgraded).ToString())
            .Replace("{statusDuration}", cardData.GetStatusDuration(isUpgraded).ToString())
            .Replace("{cardsCreated}", cardData.GetCardsToCreate(isUpgraded).ToString())
            .Replace("{energyReduction}", cardData.GetEnergyToReduce(isUpgraded).ToString());

        if (cardData is Attack attack)
        {
            description = description
                .Replace("{damage}", FormatValue(damage, attack.GetAttackDamage(isUpgraded)))
                .Replace("{hitCount}", attack.GetHitCount(isUpgraded).ToString())
                .Replace("{corruptionDamage}", attack.GetCorruptionDamagePerPoint(isUpgraded).ToString());
        }

        if (cardData is Defense defense)
        {
            description = description
                .Replace("{block}", defense.GetCardBlock(isUpgraded).ToString())
                .Replace("{bonusBlock}", defense.GetBonusBlockIfEnemyHasBleed(isUpgraded).ToString());
        }

        if (cardData is Power power && power.statusToCreate != null)
        {
            description = description
                .Replace("{powerStatusAmount}", power.statusToCreate.GetStatusAmount(isUpgraded).ToString())
                .Replace("{powerStatusDuration}", power.statusToCreate.GetStatusDuration(isUpgraded).ToString());
        }

        return description;
    }
}