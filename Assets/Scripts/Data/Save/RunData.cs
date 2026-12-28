using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class RunData
{
    [SerializeField] private RunManager.CurrentAct currentAct;

    [SerializeField] private string currentNodeID;
    [SerializeField] private bool pendingActStart;
    [SerializeField] private string openingEncounter;
    
    [SerializeField] private int playerHp;

    [SerializeField] private int playerMaxHp;

    [SerializeField] private int playerCorruption;
    
    [SerializeField] private int relicsAwardedThisAct;
    
    [SerializeField] private List<string> visitedNodeIDs = new();
    
    [SerializeField] private List<string> acquiredRelicIDs = new();
    [SerializeField] private List<string> declinedRelicIDs = new();

    [SerializeField] private List<CardSaveData> cardSaveDataCollection = new();

    [SerializeField] private List<MapNodeSaveData> mapNodeSaveDataCollection = new();
    
    public RunData(
        RunManager.CurrentAct currentAct,
        string currentNodeID,
        int playerHp,
        int playerMaxHp,
        int playerCorruption,
        int relicsAwardedThisAct,
        List<string> visitedNodeIDs,
        List<string> acquiredRelicIDs,
        List<string> declinedRelicIDs,
        List<CardSaveData> cardSaveDataCollection,
        List<MapNodeSaveData> mapNodeSaveDataCollection)
    {
        this.currentAct                = currentAct;
        this.currentNodeID             = currentNodeID;
        this.playerHp                  = playerHp;
        this.playerMaxHp               = playerMaxHp;
        this.playerCorruption          = playerCorruption;
        this.relicsAwardedThisAct      = relicsAwardedThisAct;
        this.visitedNodeIDs            = visitedNodeIDs;
        this.acquiredRelicIDs          = acquiredRelicIDs;
        this.declinedRelicIDs          = declinedRelicIDs;
        this.cardSaveDataCollection    = cardSaveDataCollection;
        this.mapNodeSaveDataCollection = mapNodeSaveDataCollection;
    }
    
    public void MarkActStart(EncounterData encounter)
    {
        pendingActStart = true;
        openingEncounter = encounter != null ? encounter.name : string.Empty;
    }

    public bool IsActStart() => pendingActStart;
    public string GetOpeningEncounter() => openingEncounter;

    public RunManager.CurrentAct GetCurrentAct()
    {
        return currentAct;
    }

    public string GetCurrentNodeID()
    {
        return currentNodeID;
    }

    public int GetPlayerHp()
    {
        return playerHp;
    }

    public int GetPlayerMaxHp()
    {
        return playerMaxHp;
    }

    public int GetPlayerCorruption()
    {
        return playerCorruption;
    }

    public int GetRelicsAwardedThisAct()
    {
        return relicsAwardedThisAct;
    }

    public IReadOnlyList<string> GetVisitedNodeIDs()
    {
        return visitedNodeIDs;
    }

    public IReadOnlyList<string> GetAcquiredRelicIDs()
    {
        return acquiredRelicIDs;
    }

    public IReadOnlyList<string> GetDeclinedRelicIDs()
    {
        // Older checkpoints only stored collected relics.
        return declinedRelicIDs ??= new List<string>();
    }

    public IReadOnlyList<CardSaveData> GetCardSaveDataCollection()
    {
        return cardSaveDataCollection;
    }

    public IReadOnlyList<MapNodeSaveData> GetMapNodeSaveDataCollection()
    {
        return mapNodeSaveDataCollection;
    }
}
