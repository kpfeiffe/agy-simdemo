using System;

namespace SimDemo.Domain;

public class SimEntity
{
    public uint EntityId { get; set; }
    public string Name { get; set; } = string.Empty;
    public EntityAffiliation Affiliation { get; set; }
    public EntityDomain Domain { get; set; }
    public EntityKind Kind { get; set; }

    // Spatial State
    public GeoLocation Location { get; set; }
    public double HeadingDegrees { get; set; }
    public double SpeedMetersPerSecond { get; set; }
    public double ClimbRateMetersPerSecond { get; set; }

    // Physical / RF Properties
    public double RcsSquareMeters { get; set; } = 5.0;
    public bool IsActive { get; set; } = true;
    private bool _isDestroyed = false;
    public bool IsDestroyed
    {
        get => _isDestroyed;
        set
        {
            _isDestroyed = value;
            if (value)
            {
                SpeedMetersPerSecond = 0.0;
                ClimbRateMetersPerSecond = 0.0;
                RadarEmitting = false;
                JammerEmitting = false;
            }
        }
    }

    // Radar Systems
    public bool HasRadar { get; set; }
    public bool RadarEmitting { get; set; }
    public double RadarPowerWatts { get; set; } = 50000.0;
    public double RadarFrequencyHz { get; set; } = 3.0e9;
    public double RadarGainDb { get; set; } = 35.0;
    public double RadarMaxRangeMeters { get; set; } = 150000.0;
    public double EffectiveRadarRangeMeters { get; set; } = 150000.0;

    // EO/IR (Electro-Optical / Infrared Thermal) Systems
    public bool HasEoirSensor { get; set; } = true;
    public double EoirMaxRangeMeters { get; set; } = 30000.0; // 30 km base EO/IR
    public double EffectiveEoirRangeMeters { get; set; } = 30000.0;

    // Acoustic / Sonar Systems
    public bool HasAcousticSensor { get; set; } = false;
    public double AcousticMaxRangeMeters { get; set; } = 15000.0; // 15 km base Acoustic
    public double EffectiveAcousticRangeMeters { get; set; } = 15000.0;

    // Electronic Warfare (EW) Jammer Systems
    public bool HasJammer { get; set; }
    public bool JammerEmitting { get; set; }
    public double JammerPowerWatts { get; set; } = 1000.0;
    public double EffectiveJammingRangeMeters { get; set; } = 50000.0;

    // IR Flare Countermeasures & MAWS Policy
    public bool HasFlares { get; set; } = false;
    public int FlareCount { get; set; } = 0;
    public bool AutoDispenseFlares { get; set; } = true;
    public double AutoDispenseRangeMeters { get; set; } = 15000.0;
    public double LastFlareTimeSeconds { get; set; } = -999.0;
    public GeoLocation? ActiveFlareDecoyLocation { get; set; }

    // Weapon Payload & Threat Ring Parameters
    public int MissileCount { get; set; } = 0;
    public double WeaponMaxRangeMeters { get; set; } = 0.0;
    public bool IsInFlightMissile { get; set; } = false;
    public uint TargetEntityId { get; set; } = 0;
    public GeoLocation LaunchLocation { get; set; }
    public double FlightTimeSeconds { get; set; } = 0.0;
    public double MaxFlightTimeSeconds { get; set; } = 60.0;

    // Simulation Metadata
    public uint CurrentTargetId { get; set; } = 0;
    public bool TargetDetected { get; set; } = false;
    public double LastSnrDb { get; set; } = -999.0;

    public SimEntity(uint id, string name, EntityAffiliation affiliation, EntityDomain domain, EntityKind kind, GeoLocation initialLoc)
    {
        EntityId = id;
        Name = name;
        Affiliation = affiliation;
        Domain = domain;
        Kind = kind;
        Location = initialLoc;
        LaunchLocation = initialLoc;

        ConfigureDefaults();
    }

    private void ConfigureDefaults()
    {
        switch (Kind)
        {
            case EntityKind.AirDefenseRadar:
                HasRadar = true;
                RadarEmitting = true;
                RcsSquareMeters = 25.0;
                RadarPowerWatts = 100000.0;
                RadarMaxRangeMeters = 200000.0;
                EoirMaxRangeMeters = 35000.0;
                break;

            case EntityKind.SurfaceToAirMissile:
                HasRadar = true;
                RadarEmitting = true;
                MissileCount = 8;
                RcsSquareMeters = 15.0;
                RadarMaxRangeMeters = 80000.0;
                WeaponMaxRangeMeters = 60000.0; // 60 km SAM Engagement Ring
                EoirMaxRangeMeters = 25000.0;
                break;

            case EntityKind.StrikeAircraft:
                RcsSquareMeters = 3.0;
                SpeedMetersPerSecond = 280.0;
                MissileCount = 4;
                WeaponMaxRangeMeters = 40000.0;
                EoirMaxRangeMeters = 35000.0;
                HasFlares = true;
                FlareCount = 30;
                AutoDispenseFlares = true;
                AutoDispenseRangeMeters = 15000.0;
                break;

            case EntityKind.ReconPlatform:
                RcsSquareMeters = 1.5;
                SpeedMetersPerSecond = 220.0;
                HasJammer = true;
                JammerEmitting = false;
                JammerPowerWatts = 5000.0;
                EoirMaxRangeMeters = 45000.0;
                EffectiveJammingRangeMeters = 75000.0;
                HasFlares = true;
                FlareCount = 20;
                AutoDispenseFlares = true;
                AutoDispenseRangeMeters = 15000.0;
                break;

            case EntityKind.GroundUnit:
                RcsSquareMeters = 10.0;
                SpeedMetersPerSecond = 15.0;
                HasAcousticSensor = true;
                AcousticMaxRangeMeters = 12000.0;
                EoirMaxRangeMeters = 15000.0;
                break;

            case EntityKind.Submarine:
                RcsSquareMeters = 0.01; // Ultra-low acoustic & magnetic signature
                HasAcousticSensor = true;
                AcousticMaxRangeMeters = 45000.0;
                EoirMaxRangeMeters = 0.0;
                RadarEmitting = false;
                HasRadar = false;
                break;
        }
    }

    public bool DispenseFlares(double currentTimeSeconds)
    {
        if (!HasFlares || FlareCount <= 0 || (currentTimeSeconds - LastFlareTimeSeconds) < 2.0)
            return false;

        FlareCount--;
        LastFlareTimeSeconds = currentTimeSeconds;

        const double MetersPerDegreeLat = 111139.0;
        double radHeading = HeadingDegrees * (Math.PI / 180.0);
        double deltaLat = (-200.0 * Math.Cos(radHeading)) / MetersPerDegreeLat;
        double metersPerDegreeLon = MetersPerDegreeLat * Math.Cos(Location.Latitude * (Math.PI / 180.0));
        double deltaLon = (-200.0 * Math.Sin(radHeading)) / metersPerDegreeLon;

        ActiveFlareDecoyLocation = new GeoLocation(
            Location.Latitude + deltaLat,
            Location.Longitude + deltaLon,
            Math.Max(0.0, Location.AltitudeMeters - 50.0)
        );

        return true;
    }

    public void UpdateMissileGuidance(SimEntity target, double deltaSeconds)
    {
        if (!IsInFlightMissile || IsDestroyed || target.IsDestroyed) return;

        FlightTimeSeconds += deltaSeconds;
        if (FlightTimeSeconds > MaxFlightTimeSeconds)
        {
            IsDestroyed = true;
            return;
        }

        GeoLocation aimPoint = (target.ActiveFlareDecoyLocation != null) ? target.ActiveFlareDecoyLocation.Value : target.Location;

        double deltaLat = aimPoint.Latitude - Location.Latitude;
        double deltaLon = aimPoint.Longitude - Location.Longitude;
        double targetBearingRad = Math.Atan2(deltaLon, deltaLat);
        double targetBearingDeg = targetBearingRad * (180.0 / Math.PI);
        if (targetBearingDeg < 0) targetBearingDeg += 360.0;

        HeadingDegrees = targetBearingDeg;

        double altDiff = aimPoint.AltitudeMeters - Location.AltitudeMeters;
        ClimbRateMetersPerSecond = Math.Clamp(altDiff * 0.5, -300.0, 300.0);
    }

    public void UpdateKinematics(double deltaSeconds)
    {
        if (IsDestroyed || SpeedMetersPerSecond <= 0.0) return;

        const double MetersPerDegreeLat = 111139.0;
        double radHeading = HeadingDegrees * (Math.PI / 180.0);

        double distanceTraveled = SpeedMetersPerSecond * deltaSeconds;
        double deltaLat = (distanceTraveled * Math.Cos(radHeading)) / MetersPerDegreeLat;
        double metersPerDegreeLon = MetersPerDegreeLat * Math.Cos(Location.Latitude * (Math.PI / 180.0));
        double deltaLon = (distanceTraveled * Math.Sin(radHeading)) / metersPerDegreeLon;

        double newAlt = Location.AltitudeMeters + (ClimbRateMetersPerSecond * deltaSeconds);

        Location = new GeoLocation(
            Location.Latitude + deltaLat,
            Location.Longitude + deltaLon,
            Math.Max(0.0, newAlt)
        );
    }
}
