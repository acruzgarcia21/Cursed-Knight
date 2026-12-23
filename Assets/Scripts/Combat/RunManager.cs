using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RunManager : MonoBehaviour
{
    public event System.Action<MapNode> OnNodeChanged;
    public event System.Action OnRouteUnavailable;
    public event System.Action OnRunEnded;
    
    [Header("Displays")]
    [SerializeField] private Map currentMap;

    [Space(10)] [Header("Act Maps")] 
    [SerializeField] private Map actOneMap;
    [SerializeField] private Map actTwoMap;
    [SerializeField] private Map actThreeMap;
    
    [Space(10)] [Header("Run Displays")]
    [SerializeField] private MapDisplay mapDisplay;
    
    [SerializeField] private RestScreenDisplay restScreenDisplay;
    
    [SerializeField] private BattleRewardDisplay battleRewardDisplay;
    
    [SerializeField] private RunCompleteScreenDisplay runCompleteScreenDisplay;

    [SerializeField] private ScreenTransitionDisplay screenTransitionDisplay;

    private MapNode _currentNode;
    
    private readonly HashSet<MapNode> _visitedNodes = new();

    private readonly List<MapNodeDisplay> _nodeDisplays = new();

    private BattleManager _battleManager;
    private DeckManager   _deckManager;
    private RestManager   _restManager;
    private RelicManager  _relicManager;
    private RewardManager _rewardManager;
    private SaveManager _saveManager;
    private AudioManager _audioManager;
    
    public bool IsTransitioning => _isMovingToNode || screenTransitionDisplay.IsFading;

    private bool _isMovingToNode;
    private bool _runEnded;

    private Player _player;
    
    public enum CurrentAct
    {
        ActOne,
        ActTwo,
        ActThree
    }

    private CurrentAct _currentAct;
    
    private void Awake()
    {
        _battleManager = FindAnyObjectByType<BattleManager>();
        _deckManager   = FindAnyObjectByType<DeckManager>();
        _restManager   = FindAnyObjectByType<RestManager>();
        _relicManager  = FindAnyObjectByType<RelicManager>();
        _rewardManager = FindAnyObjectByType<RewardManager>();
        _saveManager   = FindAnyObjectByType<SaveManager>();
        _audioManager  = FindAnyObjectByType<AudioManager>();
        
        _player = FindAnyObjectByType<Player>();
    }
    
    public bool CanRestoreOpening(Map map, Map.MapNodeType type, string encounterName)
    {
        if (type == Map.MapNodeType.Rest) return string.IsNullOrEmpty(encounterName);
        var encounter = map.GetOpeningEncounter(type, encounterName);
        return _battleManager.EnemyManager != null && _battleManager.EnemyManager.CanSpawnEncounter(encounter);
    }

    public void FinishRunRestoration(RunData data)
    {
        if (data.IsActStart())
        {
            EnterCurrentNode(currentMap.GetOpeningEncounter(_currentNode.nodeType, data.GetOpeningEncounter()));
            return;
        }

        mapDisplay.OpenSelectMode();
        _saveManager.EnableRunSaving();
    }

    public void RestoreRun(CurrentAct currentAct, string currentNodeID, IReadOnlyList<string> visitedNodeIDs)
    {
        _runEnded = false;
        _currentAct = currentAct;

        var currentNode = currentMap.GetMapNodeByID(currentNodeID);

        if (currentNode == null)
        {
            Debug.LogError($"RunManager: {currentNode} is null, cannot finish restoring run!");
            return;
        }

        _currentNode = currentNode;
        
        _visitedNodes.Clear();

        foreach (var visitedNodeID in visitedNodeIDs)
        {
            if (string.IsNullOrEmpty(visitedNodeID))
            {
                Debug.LogError($"Run Manager: {visitedNodeID} is null or empty!");
                continue;
            }

            var visitedNode = currentMap.GetMapNodeByID(visitedNodeID);
            
            if (visitedNode == null)
            {
                Debug.LogError($"RunManager: {visitedNode} is null, cannot finish restoring run!");
                continue;
            }
            
            _visitedNodes.Add(visitedNode);
        }
    }

    public CurrentAct GetCurrentAct()
    {
        return _currentAct;
    }

    public Map GetCurrentMap()
    {
        return currentMap;
    }

    public string GetCurrentNodeID()
    {
        return _currentNode.GetMapNodeID();
    }

    public bool IsCurrentNode(MapNode node)
    {
        return node == _currentNode;
    }

    public bool HasVisitedNode(MapNode node)
    {
        return _visitedNodes.Contains(node);
    }

    public HashSet<MapNode> GetVisitedNodes()
    {
        return _visitedNodes;
    }

    public Map GetActMap(CurrentAct currentAct)
    {
        return currentAct switch
        {
            CurrentAct.ActOne => actOneMap,
            CurrentAct.ActTwo => actTwoMap,
            CurrentAct.ActThree => actThreeMap,
            _ => null
        };
    }

    public void SelectActMap(CurrentAct currentAct)
    {
        _currentAct = currentAct;
        currentMap = GetActMap(currentAct);

        if (currentMap == null)
        {
            Debug.LogError("The map for the current act has not been assigned!");
            return;
        }
        
        SubscribeToNodeClicks();
        
        mapDisplay.SetMap(currentMap);
    }

    private void StartAct()
    {
        _visitedNodes.Clear();
        currentMap.InitializeMap();
        _currentNode = currentMap.GetStartingMapNode();
        if (!TryPrepareNode(_currentNode, out var encounter))
        {
            // There is no previous node to return to at the start of an act.
            Time.timeScale = 1f;
            Loader.Load(Loader.Scene.MainMenuScene);
            return;
        }

        // Capture boss rewards and the new map before combat applies any start effects.
        if (_currentAct != CurrentAct.ActOne) _saveManager.SaveActStart(encounter);
        EnterCurrentNode(encounter);
    }

    private bool TryPrepareNode(MapNode node, out EncounterData encounter)
    {
        encounter = null;
        if (node == null || !Map.IsPlayableNodeType(node.nodeType))
        {
            Debug.LogError("Cannot enter a missing or unplayable map node.");
            return false;
        }

        if (node.nodeType == Map.MapNodeType.Rest) return true;

        if (_battleManager.EnemyManager == null) return false;
        encounter = currentMap.GenerateRandomEncounter(node, _battleManager.EnemyManager.CanSpawnEncounter);
        if (encounter != null) return true;

        Debug.LogError($"No playable {node.nodeType} encounter for {_currentAct}, node {node.GetMapNodeID()}.");
        return false;
    }

    private void EnterCurrentNode(EncounterData encounter)
    {
        _saveManager.DisableRunSaving();
        
        var isFinalStage = _currentNode.nextNodes.Exists(
            node => node.nodeType == Map.MapNodeType.Boss);
        
        switch (_currentNode.nodeType)
        {
            case Map.MapNodeType.Battle:
            case Map.MapNodeType.Elite:
            case Map.MapNodeType.Boss:
                _battleManager.StartBattle(encounter, _currentNode.nodeType, isFinalStage);
                break;
            case Map.MapNodeType.Rest:
                _restManager.StartRestNode();
                break;
        }
    }

    public bool HasRunEnded()
    {
        return _runEnded;
    }

    public void EndRun()
    {
        if (_runEnded) return;

        _runEnded = true;
        _saveManager.DisableRunSaving();
        _saveManager.DeleteRunSave();
        OnRunEnded?.Invoke();
    }

    public void StartNewRun()
    {
        _runEnded = false;
        _saveManager.DeleteRunSave();
        
        SelectActMap(CurrentAct.ActOne);

        if (currentMap == null) return;
        
        _deckManager.InitializeRunDeck();
        
        _relicManager.RunSetup(_currentAct);
        
        _rewardManager.ActSetup(_currentAct);
        
        _player.StartRun();
        
        StartAct();
    }

    private void SubscribeToNodeClicks()
    {
        UnsubscribeFromNodeClicks();

        if (currentMap == null) return;
        
        foreach (var node in currentMap.GetAllMapNodes())
        {
            var nodeDisplay = node.GetComponent<MapNodeDisplay>();
            nodeDisplay.OnNodeClicked += HandleNodeClicked;
            _nodeDisplays.Add(nodeDisplay);
        }
    }

    private void UnsubscribeFromNodeClicks()
    {
        foreach (var nodeDisplay in _nodeDisplays)
        {
            if (nodeDisplay != null)
            {
                nodeDisplay.OnNodeClicked -= HandleNodeClicked;
            }
            
        }
        _nodeDisplays.Clear();
    }
    
    private void OnDestroy()
    {
        UnsubscribeFromNodeClicks();
    }

    private void HandleNodeClicked(MapNode clickedNode)
    {
        if (!mapDisplay.IsSelectionMode() || _isMovingToNode) return;
        if (!CanMoveToNode(clickedNode)) return;
        
        _isMovingToNode = true;
        StartCoroutine(ResolveNodeSelection(clickedNode));
    }
    
    private IEnumerator ResolveNodeSelection(MapNode clickedNode)
    {
        try
        {
            _audioManager.PlayMapNodeSelectSound();
            screenTransitionDisplay.BlockInput();
            yield return clickedNode.GetComponent<MapNodeDisplay>().PlaySelectionPulse();

            yield return screenTransitionDisplay.FadeToBlack();
            
            MoveToNode(clickedNode);
            
            yield return screenTransitionDisplay.FadeToInvisible();
        }
        finally
        {
            _isMovingToNode = false;
        }
    }

    private bool CanMoveToNode(MapNode node)
    {
        return _currentNode.nextNodes.Contains(node);
    }

    private void MoveToNode(MapNode requestedNode)
    {
        // Keep the map and the previous checkpoint intact if this route cannot start.
        if (!TryPrepareNode(requestedNode, out var encounter))
        {
            OnRouteUnavailable?.Invoke();
            return;
        }

        MarkCurrentNodeVisited();
        _currentNode = requestedNode;
        
        mapDisplay.HandlePostSelectNode();
        
        EnterCurrentNode(encounter);
        
        OnNodeChanged?.Invoke(_currentNode);
    }

    private void MarkCurrentNodeVisited()
    {
        _visitedNodes.Add(_currentNode);
    }

    private void OnEnable()
    {
        _restManager.OnRestCompleted += OnRestCompleted;
        battleRewardDisplay.OnRewardSelectionCompleted += OnRewardSelectionCompleted;
    }

    private void OnDisable()
    {
        _restManager.OnRestCompleted -= OnRestCompleted;
        battleRewardDisplay.OnRewardSelectionCompleted -= OnRewardSelectionCompleted;
    }

    private void OnRestCompleted()
    {
        if (_isMovingToNode) return;

        _isMovingToNode = true;
        StartCoroutine(ResolveReturnToMap(true));
    }

    private void OnRewardSelectionCompleted()
    {
        if (_isMovingToNode) return;

        _isMovingToNode = true;
        StartCoroutine(ResolveReturnToMap(false));
    }

    private IEnumerator ResolveReturnToMap(bool fromRest)
    {
        try
        {
            yield return screenTransitionDisplay.FadeToBlack();

            if (fromRest)
            {
                restScreenDisplay.HideRestScreen();
                mapDisplay.OpenSelectMode();
                _saveManager.SaveCheckpoint();
            }
            else
            {
                battleRewardDisplay.HideVictoryScreen();

                if (_currentNode.nodeType == Map.MapNodeType.Boss)
                {
                    MoveToNextAct();
                }
                else
                {
                    mapDisplay.OpenSelectMode();
                    _saveManager.SaveCheckpoint();
                }
            }

            yield return screenTransitionDisplay.FadeToInvisible();
        }
        finally
        {
            _isMovingToNode = false;
        }
    }

    public void FadeToRunComplete()
    {
        StartCoroutine(ResolveRunComplete());
    }

    private IEnumerator ResolveRunComplete()
    {
        // An immediate kill can happen while the encounter is still fading in.
        while (_isMovingToNode) yield return null;

        yield return screenTransitionDisplay.FadeToBlack();
        runCompleteScreenDisplay.DisplayRunCompleteScreen();
        yield return screenTransitionDisplay.FadeToInvisible();
    }

    private void RecoverBetweenActs()
    {
        int missingHealth = _player.GetMaxHealth() - _player.GetPlayerCurrentHealth();
        if (missingHealth > 0)
            _player.Heal((missingHealth + 1) / 2); // Round half HP up.
    }

    private void MoveToNextAct()
    {
        switch (_currentAct)
        {
            case CurrentAct.ActOne:
                SelectActMap(CurrentAct.ActTwo);
                
                if (currentMap == null) return;
                
                _relicManager.LoadRelicPool(_currentAct);
                _rewardManager.ActSetup(_currentAct);
                
                RecoverBetweenActs();
                StartAct();
                break;
            
            case CurrentAct.ActTwo:
                SelectActMap(CurrentAct.ActThree);

                if (currentMap == null) return;

                _relicManager.LoadRelicPool(_currentAct);
                _rewardManager.ActSetup(_currentAct);

                RecoverBetweenActs();
                StartAct();
                break;
        }
    }
}
