using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RelicRewardDisplay : MonoBehaviour, ITooltipProvider
{
    [SerializeField] private Image relicIcon;
    [SerializeField] private TMP_Text relicNameText;

    private RelicData _relicData;

    public void DisplayRelic(RelicData relicData)
    {
        _relicData = relicData;
        relicIcon.sprite = relicData != null ? relicData.GetRelicSprite() : null;
        relicIcon.enabled = relicIcon.sprite != null;
        relicNameText.text = relicData != null ? relicData.GetRelicName() : string.Empty;
    }
    public TooltipData GetTooltipData()
    {
        if (_relicData == null) return null;
        
        var relicName        = _relicData.GetRelicName();
        var relicDescription = _relicData.GetRelicDescription();
        
        return new TooltipData(relicName, relicDescription);
    }
}
