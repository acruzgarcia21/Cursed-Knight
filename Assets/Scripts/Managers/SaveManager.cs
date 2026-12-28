using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    public event Action OnSaveFailed;

    private RunManager _runManager;
    private DeckManager _deckManager;
    private RelicManager _relicManager;
    private RewardManager _rewardManager;
    #if UNITY_EDITOR
    private OptionsManager _optionsManager;
    #endif

    private Player _player;

    private static string RunSavePath => Path.Combine(Application.persistentDataPath, "run_save.json");
    private static string RunBackupPath => Path.Combine(Application.persistentDataPath, "run_save_backup.json");
    private static string RunTempPath => Path.Combine(Application.persistentDataPath, "run_save.tmp");

    private bool _canSaveRun;

    private void Awake()
    {
        _runManager     = FindAnyObjectByType<RunManager>();
        _deckManager    = FindAnyObjectByType<DeckManager>();
        _relicManager   = FindAnyObjectByType<RelicManager>();
        _rewardManager  = FindAnyObjectByType<RewardManager>();
        #if UNITY_EDITOR
        _optionsManager = FindAnyObjectByType<OptionsManager>();
        #endif
        
        _player = FindAnyObjectByType<Player>();
    }


    #if UNITY_EDITOR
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
    #endif
    
    public void SaveCheckpoint()
    {
        EnableRunSaving();
        SaveRun();
    }
    
    public static bool HasRunSave()
    {
        return File.Exists(RunSavePath) || File.Exists(RunBackupPath);
    }

    public void DeleteRunSave()
    {
        DeleteFile(RunBackupPath);
        DeleteFile(RunSavePath);
        DeleteFile(RunTempPath);
    }

    private static void DeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogError($"SaveManager: Could not delete {path}. {exception.Message}");
        }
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

    public void SaveActStart(EncounterData encounter)
    {
        var runData = CreateRunData();
        runData.MarkActStart(encounter);
        WriteCheckpoint(runData);
    }

    public bool SaveRun()
    {
        if (!_canSaveRun)
        {
            Debug.LogWarning("SaveManager: Cannot save run outside of a valid checkpoint!");
            return false;
        }

        return WriteCheckpoint(CreateRunData());
    }

    private bool WriteCheckpoint(RunData runData)
    {
        if (!IsRunDataValid(runData))
        {
            Debug.LogError("SaveManager: Invalid checkpoint. Existing saves were left untouched.");
            OnSaveFailed?.Invoke();
            return false;
        }

        try
        {
            var json = JsonUtility.ToJson(runData, true);
            var hasPrimary = File.Exists(RunSavePath);
            var previous = hasPrimary ? File.ReadAllText(RunSavePath) : null;

            // Save & Quit can repeat the last autosave. Keep the older checkpoint.
            if (previous == json) return true;

            var backupPath = ParseRunData(previous) != null ? RunBackupPath : null;
            using (var stream = new FileStream(RunTempPath, FileMode.Create, FileAccess.Write))
            using (var writer = new StreamWriter(stream))
            {
                writer.Write(json);
                writer.Flush();
                stream.Flush(true);
            }

            // A corrupt primary must never replace a usable backup.
            if (hasPrimary) File.Replace(RunTempPath, RunSavePath, backupPath);
            else File.Move(RunTempPath, RunSavePath);

            return true;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogError($"SaveManager: Could not save checkpoint. {exception.Message}");
            DeleteFile(RunTempPath);
            OnSaveFailed?.Invoke();
            return false;
        }
    }

    public void LoadRun()
    {
        var runData = LoadRunData(RunSavePath);
        if (runData == null)
        {
            runData = LoadRunData(RunBackupPath);
            if (runData != null) Debug.LogWarning("SaveManager: Recovered the previous checkpoint from backup.");
        }

        if (runData == null)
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
            runData.GetAcquiredRelicIDs(),
            runData.GetDeclinedRelicIDs());
        
        _rewardManager.ActSetup(runData.GetCurrentAct());
        _rewardManager.RestoreRelicsRewardedThisAct(runData.GetRelicsAwardedThisAct());
        
        _runManager.FinishRunRestoration(runData);
    }
    

    private RunData LoadRunData(string path)
    {
        if (!File.Exists(path)) return null;

        try
        {
            return ParseRunData(File.ReadAllText(path));
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            Debug.LogWarning($"SaveManager: Could not read {path}. {exception.Message}");
            return null;
        }
    }

    private RunData ParseRunData(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            var runData = JsonUtility.FromJson<RunData>(json);
            return IsRunDataValid(runData) ? runData : null;
        }
        catch (ArgumentException exception)
        {
            Debug.LogWarning($"SaveManager: Invalid save JSON. {exception.Message}");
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
            new List<string>(_relicManager.GetDeclinedRelicIDs()),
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

        foreach (var card in cards)
        {
            if (card == null || !_deckManager.IsKnownCard(card.GetCardID())) return false;
        }

        var savedRelics = new HashSet<string>();
        foreach (var relicID in runData.GetAcquiredRelicIDs())
        {
            if (!savedRelics.Add(relicID) || !_relicManager.IsKnownRelic(relicID)) return false;
        }

        foreach (var relicID in runData.GetDeclinedRelicIDs())
        {
            if (!savedRelics.Add(relicID) || !_relicManager.IsKnownRelic(relicID)) return false;
        }

        // Check the saved act without selecting it or changing the live run.
        var map = _runManager.GetActMap(runData.GetCurrentAct());
        if (map == null || mapNodes.Count != map.GetAllMapNodes().Count) return false;

        var savedNodeIDs = new HashSet<string>();
        var currentType = Map.MapNodeType.None;
        foreach (var node in mapNodes)
        {
            if (node == null || !map.HasMapNode(node.GetNodeID())) return false;
            if (!savedNodeIDs.Add(node.GetNodeID())) return false;
            if (!Map.IsPlayableNodeType(node.GetNodeType())) return false;
            if (node.GetNodeID() == runData.GetCurrentNodeID()) currentType = node.GetNodeType();
        }

        if (currentType == Map.MapNodeType.None) return false;
        if (runData.IsActStart())
        {
            var start = map.GetStartingMapNode();
            
            if (start == null || start.GetMapNodeID() != runData.GetCurrentNodeID()) return false;
            if (runData.GetVisitedNodeIDs().Count != 0) return false;
            
            return _runManager.CanRestoreOpening(map, currentType, runData.GetOpeningEncounter());
        }

        // A map checkpoint must leave a playable next step. Boss wins start a new act.
        var current = map.GetMapNodeByID(runData.GetCurrentNodeID());
        
        if (currentType == Map.MapNodeType.Boss || current.nextNodes.Count == 0) return false;
        
        savedNodeIDs.Remove(runData.GetCurrentNodeID());
        
        foreach (var visitedID in runData.GetVisitedNodeIDs())
        {
            if (!savedNodeIDs.Remove(visitedID)) return false;
        }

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
