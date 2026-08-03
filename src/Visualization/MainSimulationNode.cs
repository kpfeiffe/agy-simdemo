using Godot;
using System;
using System.Collections.Generic;

using SimDemo.Core;
using SimDemo.Domain;
using SimDemo.Sensors;

namespace SimDemo.Visualization;

public partial class MainSimulationNode : Node2D
{
    private SimulationManager? _simManager;
    private readonly Dictionary<uint, MilStd2525Renderer> _symbolRenderers = new();
    private Label? _hudLabel;

    private readonly double OriginLat = 32.0;
    private readonly double OriginLon = -117.0;
    private readonly float ScalePixelsPerKm = 3.5f;

    public override void _Ready()
    {
        _simManager = new SimulationManager(disPort: 3000, controlPort: 3002);

        SetupScenario();

        _hudLabel = new Label();
        _hudLabel.Position = new Vector2(20, 20);
        _hudLabel.AddThemeColorOverride("font_color", new Color(0.9f, 0.95f, 1.0f));
        AddChild(_hudLabel);

        _simManager.OnStateSnapshotUpdated += OnSnapshotUpdated;
    }

    private void SetupScenario()
    {
        if (_simManager == null) return;

        var blueRadar = new SimEntity(101, "Blue-HQ-Radar", EntityAffiliation.Friendly, EntityDomain.Surface, EntityKind.AirDefenseRadar, new GeoLocation(OriginLat, OriginLon, 50.0));
        var blueSam = new SimEntity(102, "Blue-SAM-Bat1", EntityAffiliation.Friendly, EntityDomain.Surface, EntityKind.SurfaceToAirMissile, new GeoLocation(OriginLat + 0.1, OriginLon - 0.05, 30.0));

        var redStrike = new SimEntity(201, "Red-Viper1", EntityAffiliation.Hostile, EntityDomain.Air, EntityKind.StrikeAircraft, new GeoLocation(OriginLat + 0.9, OriginLon + 0.5, 8000.0))
        {
            HeadingDegrees = 220.0,
            SpeedMetersPerSecond = 270.0
        };

        var redRecon = new SimEntity(202, "Red-ShadowJammer", EntityAffiliation.Hostile, EntityDomain.Air, EntityKind.ReconPlatform, new GeoLocation(OriginLat + 0.85, OriginLon + 0.6, 10000.0))
        {
            HeadingDegrees = 220.0,
            SpeedMetersPerSecond = 220.0,
            JammerEmitting = true
        };

        var redGround = new SimEntity(203, "Red-ArmorPlatoon", EntityAffiliation.Hostile, EntityDomain.Land, EntityKind.GroundUnit, new GeoLocation(OriginLat + 0.5, OriginLon + 0.3, 100.0))
        {
            HeadingDegrees = 210.0,
            SpeedMetersPerSecond = 15.0
        };

        _simManager.AddEntity(blueRadar);
        _simManager.AddEntity(blueSam);
        _simManager.AddEntity(redStrike);
        _simManager.AddEntity(redRecon);
        _simManager.AddEntity(redGround);

        _simManager.SetWeather(WeatherCondition.MarineFog);

        foreach (var entity in _simManager.GetAllEntities())
        {
            var renderer = new MilStd2525Renderer
            {
                TrackedEntity = entity,
                Position = GeoToScreen(entity.Location)
            };
            AddChild(renderer);
            _symbolRenderers[entity.EntityId] = renderer;
        }
    }

    private void OnSnapshotUpdated(double simTime, List<SimEntity> entities)
    {
        CallThreadSafe(nameof(UpdateVisualPositions), simTime);
    }

    private void UpdateVisualPositions(double simTime)
    {
        if (_simManager == null) return;

        var entities = _simManager.GetAllEntities();
        int activeCount = 0;
        int destroyedCount = 0;
        string engagementStatus = "SCANNING";

        foreach (var entity in entities)
        {
            if (entity.IsDestroyed) destroyedCount++; else activeCount++;

            if (_symbolRenderers.TryGetValue(entity.EntityId, out var renderer))
            {
                renderer.Position = GeoToScreen(entity.Location);
                renderer.QueueRedraw();
            }

            if (entity.TargetDetected)
            {
                engagementStatus = $"TARGET DETECTED (SNR: {entity.LastSnrDb:F1} dB)";
            }
        }

        if (_hudLabel != null)
        {
            _hudLabel.Text = $"=== SIMDEMO CONSTRUCTIVE ENGINE (Godot + C#) ===\n" +
                             $"Sim Clock: {simTime:F1}s | Speed: {_simManager.TimeScale:F0}x | Weather: Marine Fog\n" +
                             $"DIS Network Broadcast: ACTIVE (Port 3000 | IEEE 1278.1)\n" +
                             $"Entities: {activeCount} Active, {destroyedCount} Destroyed\n" +
                             $"Sensor Status: {engagementStatus}";
        }
    }

    private Vector2 GeoToScreen(GeoLocation loc)
    {
        const float CenterX = 640.0f;
        const float CenterY = 360.0f;

        double deltaLatKm = (loc.Latitude - OriginLat) * 111.1;
        double deltaLonKm = (loc.Longitude - OriginLon) * 111.1 * Math.Cos(OriginLat * (Math.PI / 180.0));

        float x = CenterX + (float)(deltaLonKm * ScalePixelsPerKm);
        float y = CenterY - (float)(deltaLatKm * ScalePixelsPerKm);

        return new Vector2(x, y);
    }

    public override void _ExitTree()
    {
        _simManager?.Dispose();
    }
}
