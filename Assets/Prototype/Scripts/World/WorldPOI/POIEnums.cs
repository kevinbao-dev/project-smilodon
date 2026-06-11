using UnityEngine;

public enum POICategory
{
    Minor,
    Camp,
    Ruin,
    Cave,
    Merchant,
    BossArena,
    DungeonEntrance,
    Special
}

public enum POIFlattenMode
{
    None,
    Circle,
    Rectangle,
    Oval
}

public enum POIGuaranteeScope
{
    PerWorld,
    PerBiomeTypePerWorld,
    PerVoronoiBiomeRegion,
    NearSpawn
}