using UnityEngine;

public class RestManager : MonoBehaviour
{
    public event System.Action OnRestCompleted;
    
    private Player _player;
    private bool _restAvailable;
    
    private const int RestHealPercent = 35;
    
    private CardRemovalManager _cardRemovalManager;
    private CardUpgradeManager _cardUpgradeManager;

    [SerializeField] private RestScreenDisplay restScreenDisplay;

    private void Awake()
    {
        _player = FindAnyObjectByType<Player>();
        
        _cardRemovalManager = FindAnyObjectByType<CardRemovalManager>();
        _cardUpgradeManager = FindAnyObjectByType<CardUpgradeManager>();
    }

    public void OnHealSelection()
    {
        if (!_restAvailable || _player == null || Time.timeScale == 0f) return;
        CompleteRest(heal: true);
    }

    private void CompleteRest(bool heal)
    {
        if (!_restAvailable) return;
        _restAvailable = false;
        if (heal)
        {
            // Round up once, without floating-point drift at whole HP values.
            _player.Heal((_player.GetMaxHealth() * RestHealPercent + 99) / 100);
        }
        OnRestCompleted?.Invoke();
    }

    private void OnEnable()
    {
        if (_cardRemovalManager != null)
            _cardRemovalManager.OnCardRemoved += HandleCardManipulation;

        if (_cardUpgradeManager != null)
            _cardUpgradeManager.OnCardUpgraded += HandleCardManipulation;
    }

    private void OnDisable()
    {
        if (_cardRemovalManager != null)
            _cardRemovalManager.OnCardRemoved -= HandleCardManipulation;

        if (_cardUpgradeManager != null)
            _cardUpgradeManager.OnCardUpgraded -= HandleCardManipulation;
    }

    private void HandleCardManipulation()
    {
        CompleteRest(heal: false);
    }
    
    public void StartRestNode()
    {
        _restAvailable = true;
        restScreenDisplay.DisplayRestScreen();
    }
}
