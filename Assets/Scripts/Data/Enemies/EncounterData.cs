using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Encounter")]
public class EncounterData : ScriptableObject
{
    public enum Formation { Automatic, Single, Double, Triple, Quad, BossSummon }

    [Tooltip("Automatic uses the starting enemy count. Override to reserve spaces for summons.")]
    public Formation formation;
    public List<EnemyData> enemies = new();
}
