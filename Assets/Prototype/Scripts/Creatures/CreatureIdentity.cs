using UnityEngine;

public class CreatureIdentity : MonoBehaviour
{
    [SerializeField] private CreatureData creatureData;

    public CreatureData CreatureData => creatureData;

    public CreatureFaction Faction => creatureData != null
        ? creatureData.faction
        : CreatureFaction.Neutral;

    public string DisplayName => creatureData != null
        ? creatureData.displayName
        : gameObject.name;
}