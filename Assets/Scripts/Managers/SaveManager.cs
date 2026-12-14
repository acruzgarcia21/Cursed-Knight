using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    private RunManager _runManager;
    private DeckManager _deckManager;
    private RelicManager _relicManager;
    private RewardManager _rewardManager;
    private OptionsManager _optionsManager;

    private Player _player;

    private string _runSavePath;

    private bool _canSaveRun;

    private void Awake()
    {
        _runManager     = FindAnyObjectByType<RunManager>();
        _deckManager    = FindAnyObjectByType<DeckManager>();
        _relicManager   = FindAnyObjectByType<RelicManager>();
        _rewardManager  = FindAnyObjectByType<RewardManager>();
        _optionsManager = FindAnyObjectByType<OptionsManager>();
        
        _player = FindAnyObjectByType<Player>();

        _runSavePath      = Path.Combine(Application.persistentDataPath, "run_save.json");
    }


    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1))
        {
            _runManager.StartNewRun();
        }
        
        if (Input.GetKeyDown(KeyCode.F2))
        {
            _optionsManager.SetMutingAudio(!_optionsManager.GetMutingAudio());
            _optionsManager.SaveSettings();
        }

        if (Input.GetKeyDown(KeyCode.F5))
        {
            SaveRun();
        }

        if (Input.GetKeyDown(KeyCode.F9))
        {
            LoadRun();
        }
    }
    
    public void SaveCheckpoint()
    {
        EnableRunSaving();
        SaveRun();
    }
    
    public static bool HasRunSave()
    {
        var runSavePath = Path.Combine(Application.persistentDataPath, "run_save.json");
        return File.Exists(runSavePath);
    }

    public void DeleteRunSave()
    {
        if (!File.Exists(_runSavePath))
        {
            return;
        }

        File.Delete(_runSavePath);

        Debug.Log("SaveManager: Run save deleted.");
    }
    
    public void EnableRunSaving()
    {
        _canSaveRun = true;
    }

    public void DisableRunSaving()
    {
        _canSaveRun = false;
    }

    public bool CanSaveRun()
    {
        return _canSaveRun;
    }

    public void SaveRun()
    {
        if (!_canSaveRun)
        {
            Debug.LogWarning("SaveManager: Cannot save run outside of a valid checkpoint!");
            return;
        }

        var runData = CreateRunData();

        var json = JsonUtility.ToJson(runData, true);

        File.WriteAllText(_runSavePath, json);

        Debug.Log($"Run saved to: {_runSavePath}");
    }

    public void LoadRun()
    {
        if (!HasRunSave())
        {
            Debug.LogWarning("SaveManager: No run save exists!");
            
            HandleLoadFailure();
            
            return;
        }
        
        var runData = LoadRunData();

        if (!IsRunDataValid(runData))
        {
            Debug.LogError("SaveManager: Run data is not valid! Unable to load run");
            
            HandleLoadFailure();
            
            return;
        }

        _runManager.SelectActMap(runData.GetCurrentAct());
        var currentMap = _runManager.GetCurrentMap();

        if (currentMap == null)
        {
            Debug.LogError("SaveManager: Current map is null! Unable to load run");
            
            HandleLoadFailure();
            
            return;
        }
        
        currentMap.RestoreMapNodeTypes(runData.GetMapNodeSaveDataCollection());
        
        _runManager.RestoreRun(
            runData.GetCurrentAct(), 
            runData.GetCurrentNodeID(), 
            runData.GetVisitedNodeIDs());
        
        _player.RestoreRunState(
            runData.GetPlayerHp(), 
            runData.GetPlayerMaxHp(), 
            runData.GetPlayerCorruption());
        
        _deckManager.RestorePlayerDeck(runData.GetCardSaveDataCollection());
        
        _relicManager.RestoreRelicsToRelicCollection(
            runData.GetCurrentAct(), 
            runData.GetAcquiredRelicIDs());
        
        _rewardManager.ActSetup(runData.GetCurrentAct());
        _rewardManager.RestoreRelicsRewardedThisAct(runData.GetRelicsAwardedThisAct());
        
        _runManager.FinishRunRestoration();
        
        EnableRunSaving();
    }
    

    private RunData LoadRunData()
    {
        if (!File.Exists(_runSavePath))
        {
            Debug.LogError("_runSavePath does not exist!");
            return null;
        }

        try
        {
            var json = File.ReadAllText(_runSavePath);

            if (string.IsNullOrWhiteSpace(json)) return null;
            
            var runData = JsonUtility.FromJson<RunData>(json);

            return runData;
        }
        catch (IOException exception)
        {
            Debug.LogError(exception.Message);
            return null;
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.LogError(exception.Message);
            return null;
        }
        catch (ArgumentException exception)
        {
            Debug.LogError(exception.Message);
            return null;
        }
    }

    private RunData CreateRunData()
    {
        var visitedNodeIDs   = new List<string>();
        var acquiredRelicIDs = new List<string>();
        
        var cardSaveDataCollection = new List<CardSaveData>();

        var map = _runManager.GetCurrentMap();
        
        var mapNodeSaveDataCollection = new List<MapNodeSaveData>();
        
        foreach (var runtimeCard in _deckManager.GetPlayerDeck())
        {
            if (runtimeCard == null)
            {
                Debug.LogError("SaveManager: Card is Null!");
                continue;
            }

            var cardSaveData = new CardSaveData(runtimeCard.cardData.GetCardID(), runtimeCard.isUpgraded);
            
            cardSaveDataCollection.Add(cardSaveData);
        }

        foreach (var relic in _relicManager.GetRelicCollection())
        {
            if (relic == null)
            {
                Debug.LogError("SaveManager: Relic is Null!");
                continue;
            }

            var relicID = relic.GetRelicID();
            
            acquiredRelicIDs.Add(relicID);
        }

        foreach (var mapNode in map.GetAllMapNodes())
        {
            if (mapNode == null)
            {
                Debug.LogError("SaveManager: MapNode is Null!");
                continue;
            }

            var mapNodeSaveData = new MapNodeSaveData(mapNode.GetMapNodeID(), mapNode.nodeType);
            
            mapNodeSaveDataCollection.Add(mapNodeSaveData);
        }

        foreach (var visitedNode in _runManager.GetVisitedNodes())
        {
            if (visitedNode == null)
            {
                Debug.LogError("SaveManager: VisitedNode is Null!");
                continue;
            }

            var visitedNodeID = visitedNode.GetMapNodeID();
            
            visitedNodeIDs.Add(visitedNodeID);
        }

        var currentAct = _runManager.GetCurrentAct();
        var currentNodeID = _runManager.GetCurrentNodeID();
        var playerHp = _player.GetPlayerCurrentHealth();
        var playerMaxHp = _player.GetMaxHealth();
        var playerCorruption = _player.GetCorruption();
        var relicsAwardedThisAct = _rewardManager.GetRelicsAwardedThisAct();
        
        
        return new RunData(
            currentAct, 
            currentNodeID, 
            playerHp, 
            playerMaxHp, 
            playerCorruption, 
            relicsAwardedThisAct, 
            visitedNodeIDs, 
            acquiredRelicIDs,
            cardSaveDataCollection,
            mapNodeSaveDataCollection);
    }

    private bool IsRunDataValid(RunData runData)
    {
        if (runData == null) return false;
        if (!Enum.IsDefined(typeof(RunManager.CurrentAct), runData.GetCurrentAct())) return false;
        if (string.IsNullOrWhiteSpace(runData.GetCurrentNodeID())) return false;

        var hp = runData.GetPlayerHp();
        var maxHp = runData.GetPlayerMaxHp();
        if (maxHp <= 0 || hp <= 0 || hp > maxHp) return false;

        var corruption = runData.GetPlayerCorruption();
        if (corruption < 0 || corruption >= _player.playerMaxCorruption) return false;
        if (runData.GetRelicsAwardedThisAct() < 0) return false;

        if (runData.GetVisitedNodeIDs() == null || runData.GetAcquiredRelicIDs() == null) return false;

        var cards = runData.GetCardSaveDataCollection();
        var mapNodes = runData.GetMapNodeSaveDataCollection();
        if (cards == null || cards.Count == 0) return false;
        if (mapNodes == null || mapNodes.Count == 0) return false;

        return true;
    }

    private void HandleLoadFailure()
    {
        DisableRunSaving();
        Time.timeScale = 1;
        
        GameManager.Instance.SetRunLoadFailure();
        
        Loader.Load(Loader.Scene.MainMenuScene);
    }
}
