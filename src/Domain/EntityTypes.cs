namespace SimDemo.Domain;

public enum EntityAffiliation
{
    Friendly, // Blue force
    Hostile,  // Red force
    Neutral,
    Unknown
}

public enum EntityDomain
{
    Air,
    Land,
    Surface,
    Subsurface,
    Space
}

public enum EntityKind
{
    AirDefenseRadar,
    SurfaceToAirMissile,
    StrikeAircraft,
    GroundUnit,
    ReconPlatform,
    Submarine
}
