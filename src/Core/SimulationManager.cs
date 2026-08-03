using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SimDemo.Domain;
using SimDemo.Networking;
using SimDemo.Sensors;

namespace SimDemo.Core;

public class SimulationManager : IDisposable
{
    private readonly ConcurrentDictionary<uint, SimEntity> _entities = new();
    private readonly AtmosphereEnvironment _atmosphere = new();
    private readonly DisService _disService;
    private readonly CancellationTokenSource _cts = new();
    private UdpClient? _controlListener;
    private uint _nextMissileId = 301;
    private ScenarioData? _activeScenario;

    public double SimulationTimeSeconds { get; private set; } = 0.0;
    public double TimeScale { get; set; } = 1.0;
    public int TargetTickRateHz { get; set; } = 100;
    public bool IsRunning { get; private set; } = true;
    public bool IsPaused { get; set; } = true;

    public event Action<double, List<SimEntity>>? OnStateSnapshotUpdated;

    public SimulationManager(int disPort = 3000, int controlPort = 3002)
    {
        _disService = new DisService(disPort);

        try
        {
            _controlListener = new UdpClient();
            _controlListener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _controlListener.Client.Bind(new IPEndPoint(IPAddress.Any, controlPort));
            Task.Run(ControlLoopAsync, _cts.Token);
            Console.WriteLine($"[Sim Core] Listening for remote commands on UDP Port {controlPort}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Sim Core] Control listener setup warning: {ex.Message}");
        }
    }

    public void SetActiveScenario(ScenarioData scenario)
    {
        _activeScenario = scenario;
    }

    public void ResetScenario()
    {
        _entities.Clear();
        SimulationTimeSeconds = 0.0;
        _nextMissileId = 301;
        IsPaused = true;

        if (_activeScenario != null)
        {
            ScenarioLoader.PopulateSimulationFromScenario(this, _activeScenario);
            Console.WriteLine($"[Sim Core] Scenario '{_activeScenario.ScenarioName}' RESET successfully. Waiting for Godot UI Start button...");
        }

        foreach (var entity in _entities.Values)
        {
            _disService.BroadcastEntityState(entity);
        }
    }

    public void BroadcastEntityState(SimEntity entity)
    {
        _disService.BroadcastEntityState(entity);
    }

    private async Task ControlLoopAsync()
    {
        if (_controlListener == null) return;

        while (!_cts.Token.IsCancellationRequested)
        {
            try
            {
                var result = await _controlListener.ReceiveAsync(_cts.Token);
                string cmd = Encoding.UTF8.GetString(result.Buffer).Trim();
                
                if (cmd == "START" || cmd == "RESUME")
                {
                    IsPaused = false;
                    Console.WriteLine("[Sim Core] Simulation STARTED via Godot UI!");
                }
                else if (cmd.StartsWith("SPEED:"))
                {
                    if (double.TryParse(cmd.Substring(6), out double newScale))
                    {
                        TimeScale = Math.Clamp(newScale, 0.0, 32.0);
                        IsPaused = (TimeScale == 0.0);
                        Console.WriteLine($"[Sim Core] Time Acceleration updated: {TimeScale}x real-time");
                    }
                }
                else if (cmd.StartsWith("WEATHER:"))
                {
                    string wStr = cmd.Substring(8).Trim();
                    if (Enum.TryParse<WeatherCondition>(wStr, true, out var wCond))
                    {
                        SetWeather(wCond);
                        Console.WriteLine($"[Sim Core] METOC Weather updated to: {wCond}");
                    }
                }
                else if (cmd == "PAUSE")
                {
                    IsPaused = !IsPaused;
                    Console.WriteLine($"[Sim Core] Simulation {(IsPaused ? "PAUSED" : "RESUMED")}");
                }
                else if (cmd == "RESET")
                {
                    ResetScenario();
                }
                else if (cmd == "GET_SCENARIO" || cmd == "QUERY_SCENARIO")
                {
                    if (_activeScenario != null)
                    {
                        string resp = $"SCENARIO_SYNC:{_activeScenario.ScenarioName}";
                        byte[] respBytes = Encoding.UTF8.GetBytes(resp);
                        await _controlListener.SendAsync(respBytes, respBytes.Length, result.RemoteEndPoint);
                        Console.WriteLine($"[Sim Core] Sent scenario sync response: {_activeScenario.ScenarioName}");
                    }
                }
                else if (cmd.StartsWith("LOAD_SCENARIO:"))
                {
                    string scPath = cmd.Substring(14).Trim().Replace("res://", "");
                    if (System.IO.File.Exists(scPath))
                    {
                        var scData = ScenarioLoader.LoadScenarioFromJson(scPath);
                        if (scData != null)
                        {
                            SetActiveScenario(scData);
                            ResetScenario();
                            Console.WriteLine($"[Sim Core] Remote LOAD_SCENARIO executed: '{scData.ScenarioName}'");
                        }
                    }
                }
                else if (cmd == "FLARES")
                {
                    foreach (var entity in _entities.Values.Where(e => e.HasFlares && !e.IsDestroyed))
                    {
                        if (entity.DispenseFlares(SimulationTimeSeconds))
                        {
                            Console.WriteLine($"🔥 [COUNTERMEASURE] Time {SimulationTimeSeconds:F1}s: {entity.Name} DISPENSED IR FLARES! (Flares remaining: {entity.FlareCount})");
                        }
                    }
                }
                else if (cmd.StartsWith("RADAR:"))
                {
                    string idStr = cmd.Substring(6).Trim();
                    if (uint.TryParse(idStr, out uint targetId))
                    {
                        var entity = GetEntity(targetId);
                        if (entity != null)
                        {
                            entity.RadarEmitting = !entity.RadarEmitting;
                            Console.WriteLine($"📡 [RADAR CONTROL] Time {SimulationTimeSeconds:F1}s: {entity.Name} RADAR Emitter set to: {(entity.RadarEmitting ? "ON" : "OFF / EMCON")}");
                        }
                    }
                }
                else if (cmd.StartsWith("JAMMER:"))
                {
                    string idStr = cmd.Substring(7).Trim();
                    if (uint.TryParse(idStr, out uint targetId))
                    {
                        var entity = GetEntity(targetId);
                        if (entity != null && entity.HasJammer)
                        {
                            entity.JammerEmitting = !entity.JammerEmitting;
                            Console.WriteLine($"📻 [EW CONTROL] Time {SimulationTimeSeconds:F1}s: {entity.Name} EW JAMMER set to: {(entity.JammerEmitting ? "EMITTING" : "OFF")}");
                        }
                    }
                }
                else if (cmd.StartsWith("ENGAGE:"))
                {
                    string idStr = cmd.Substring(7).Trim();
                    if (uint.TryParse(idStr, out uint targetId))
                    {
                        var target = GetEntity(targetId);
                        var defender = GetEntity(101); // USS Carney
                        if (target != null && !target.IsDestroyed && defender != null && defender.MissileCount > 0)
                        {
                            uint missileId = _nextMissileId++;
                            var missile = new SimEntity(
                                missileId,
                                $"SM2-BlockIIIA-{missileId}",
                                defender.Affiliation,
                                EntityDomain.Air,
                                EntityKind.SurfaceToAirMissile,
                                defender.Location
                            )
                            {
                                IsInFlightMissile = true,
                                TargetEntityId = target.EntityId,
                                SpeedMetersPerSecond = 1400.0,
                                MaxFlightTimeSeconds = 120.0,
                                RcsSquareMeters = 0.1,
                                LaunchLocation = defender.Location
                            };

                            AddEntity(missile);
                            defender.MissileCount--;
                            Console.WriteLine($"🎯 [MANUAL ENGAGEMENT] Time {SimulationTimeSeconds:F1}s: {defender.Name} LAUNCHED {missile.Name} targeting {target.Name} (VLS remaining: {defender.MissileCount})!");
                        }
                    }
                }
                else if (cmd.StartsWith("WAYPOINT:"))
                {
                    var parts = cmd.Substring(9).Split(':');
                    if (parts.Length == 3 && uint.TryParse(parts[0], out uint entityId) &&
                        double.TryParse(parts[1], out double lat) && double.TryParse(parts[2], out double lon))
                    {
                        var entity = GetEntity(entityId);
                        if (entity != null && !entity.IsDestroyed)
                        {
                            entity.Location = new GeoLocation(lat, lon, entity.Location.AltitudeMeters);
                            Console.WriteLine($"📍 [WAYPOINT REPOSITION] Time {SimulationTimeSeconds:F1}s: {entity.Name} repositioned to ({lat:F4}°N, {lon:F4}°E)");
                        }
                    }
                }
                else if (cmd == "QUIT" || cmd == "EXIT" || cmd == "SHUTDOWN")
                {
                    Console.WriteLine("[Sim Core] Received QUIT command from Godot UI. Terminating C# engine process...");
                    _cts.Cancel();
                    Environment.Exit(0);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Sim Control Error] {ex.Message}");
            }
        }
    }

    public void AddEntity(SimEntity entity)
    {
        _entities[entity.EntityId] = entity;
    }

    public SimEntity? GetEntity(uint id)
    {
        _entities.TryGetValue(id, out var entity);
        return entity;
    }

    public List<SimEntity> GetAllEntities() => _entities.Values.ToList();

    public void SetWeather(WeatherCondition weather)
    {
        _atmosphere.CurrentWeather = weather;
    }

    public void StepSimulation(double baseDeltaSeconds)
    {
        if (IsPaused) return;

        double deltaSeconds = baseDeltaSeconds * TimeScale;
        SimulationTimeSeconds += deltaSeconds;

        var entityList = _entities.Values.ToList();

        // 0. Update Hostile Strike Guidance & Target Seeking
        foreach (var entity in entityList)
        {
            if (entity.Affiliation == EntityAffiliation.Hostile && (entity.Kind == EntityKind.StrikeAircraft || entity.Kind == EntityKind.Submarine) && !entity.IsInFlightMissile && !entity.IsDestroyed)
            {
                // Submarines and strike units seek the primary surface defender (DDG - Entity 101) or high-value unit
                uint targetId = (entity.Kind == EntityKind.Submarine) ? (uint)101 : ((entity.EntityId == 201 || entity.EntityId == 204) ? (uint)102 : (uint)101);
                var attackTarget = GetEntity(targetId) ?? GetEntity(101);
                if (attackTarget != null && !attackTarget.IsDestroyed)
                {
                    double dLat = attackTarget.Location.Latitude - entity.Location.Latitude;
                    double dLon = attackTarget.Location.Longitude - entity.Location.Longitude;
                    double bearingRad = Math.Atan2(dLon, dLat);
                    double bearingDeg = bearingRad * (180.0 / Math.PI);
                    if (bearingDeg < 0) bearingDeg += 360.0;
                    entity.HeadingDegrees = bearingDeg;

                    // Kamikaze proximity impact only for aerial suicide drones/strike aircraft
                    if (entity.Kind == EntityKind.StrikeAircraft)
                    {
                        double distToTargetMeters = entity.Location.DistanceToMeters(attackTarget.Location);
                        if (distToTargetMeters <= 3500.0)
                        {
                            entity.IsDestroyed = true;
                            attackTarget.IsDestroyed = true;
                            Console.WriteLine($"💥 [KAMIKAZE IMPACT] Time {SimulationTimeSeconds:F1}s: {entity.Name} DIRECT IMPACT ON {attackTarget.Name} - TARGET DESTROYED!");
                        }
                    }
                }
            }
        }

        // 1. Update Kinematics & METOC Sensor Threat Rings
        foreach (var entity in entityList)
        {
            if (entity.IsDestroyed) continue;

            SensorRangeCalculator.UpdateDynamicSensorRanges(entity, _atmosphere);

            if (entity.IsInFlightMissile && entity.TargetEntityId != 0)
            {
                var target = GetEntity(entity.TargetEntityId);
                if (target != null && !target.IsDestroyed)
                {
                    entity.UpdateMissileGuidance(target, deltaSeconds);
                }
            }

            entity.UpdateKinematics(deltaSeconds);
        }

        SimEntity? activeJammer = entityList.FirstOrDefault(e => e.HasJammer && e.JammerEmitting && !e.IsDestroyed);

        // 2. Evaluate Sensors & Weapon Engagements
        foreach (var entity in entityList)
        {
            if (entity.IsDestroyed) continue;

            if (entity.IsInFlightMissile && entity.TargetEntityId != 0)
            {
                var target = GetEntity(entity.TargetEntityId);
                if (target != null && !target.IsDestroyed)
                {
                    double distToTargetMeters = entity.Location.DistanceToMeters(target.Location);

                    // MAWS CMDS Policy: Auto-dispense IR flares when missile enters specified threshold range from JSON
                    if (target.HasFlares && target.AutoDispenseFlares && target.FlareCount > 0 && entity.Affiliation != target.Affiliation)
                    {
                        if (distToTargetMeters <= target.AutoDispenseRangeMeters)
                        {
                            if (target.DispenseFlares(SimulationTimeSeconds))
                            {
                                Console.WriteLine($"🔥 [AUTO CMDS MAWS] Time {SimulationTimeSeconds:F1}s: {target.Name} AUTOMATICALLY DISPENSED IR FLARES! (Flares remaining: {target.FlareCount})");
                            }
                        }
                    }

                    // Proximity Detonation against decoy flare or aircraft
                    if (target.ActiveFlareDecoyLocation != null)
                    {
                        double distToDecoy = entity.Location.DistanceToMeters(target.ActiveFlareDecoyLocation.Value);
                        if (distToDecoy <= 150.0)
                        {
                            entity.IsDestroyed = true;
                            target.ActiveFlareDecoyLocation = null;
                            Console.WriteLine($"💥 [FLARE DECOY SUCCESSFUL] Time {SimulationTimeSeconds:F1}s: {entity.Name} locked onto and intercepted IR FLARE decoy! {target.Name} ESCAPED! (SAM Battery re-evaluating target for SECOND SHOT)");
                        }
                    }
                    else if (distToTargetMeters <= 150.0)
                    {
                        target.IsDestroyed = true;
                        target.RadarEmitting = false; // Disables radar upon destruction
                        entity.IsDestroyed = true;
                        Console.WriteLine($"💥 [MISSILE INTERCEPT] Time {SimulationTimeSeconds:F1}s: {entity.Name} hit and destroyed {target.Name} (Proximity: {distToTargetMeters:F1}m)!");
                    }
                }
            }

            bool isWeaponPlatform = (entity.MissileCount > 0 && entity.WeaponMaxRangeMeters > 0) || (entity.HasRadar && entity.RadarEmitting);

            if (isWeaponPlatform && !entity.IsInFlightMissile)
            {
                SimEntity? bestTarget = null;
                double maxSnr = -999.0;
                bool targetDetected = false;

                foreach (var candidate in entityList)
                {
                    if (candidate.IsDestroyed || candidate.Affiliation == entity.Affiliation || candidate.IsInFlightMissile) continue;

                    if (entity.HasRadar && entity.RadarEmitting)
                    {
                        var eval = RadarEquation.EvaluateDetection(entity, candidate, _atmosphere, activeJammer);
                        double dist = entity.Location.DistanceToMeters(candidate.Location);
                        if ((eval.Detected || dist <= entity.WeaponMaxRangeMeters) && eval.SnrDb > maxSnr)
                        {
                            maxSnr = Math.Max(eval.SnrDb, 20.0);
                            bestTarget = candidate;
                            targetDetected = true;
                        }
                    }
                }

                entity.TargetDetected = targetDetected;
                entity.LastSnrDb = maxSnr;
                if (bestTarget != null) entity.CurrentTargetId = bestTarget.EntityId;

                // Multi-Target Concurrent Salvo Engagement (Attenuated METOC Engagement Envelope)
                if (entity.MissileCount > 0 && entity.WeaponMaxRangeMeters > 0)
                {
                    double metocFactor = SensorRangeCalculator.GetRadarAttenuationFactor(_atmosphere.CurrentWeather);
                    double effectiveWpnRange = entity.WeaponMaxRangeMeters * metocFactor;

                    foreach (var candidate in entityList)
                    {
                        if (candidate.IsDestroyed || candidate.Affiliation == entity.Affiliation || candidate.IsInFlightMissile) continue;

                        // Domain-Specific Weapon Targeting Policy:
                        if (entity.Kind == EntityKind.Submarine || entity.Domain == EntityDomain.Subsurface)
                        {
                            // Submarines fire Anti-Ship Cruise Missiles & Torpedoes at Surface warships or Subsurface targets, NOT aircraft!
                            if (candidate.Domain == EntityDomain.Air) continue;
                        }
                        else if (entity.Kind == EntityKind.SurfaceToAirMissile || entity.Name.Contains("Patriot") || entity.Name.Contains("SkyBow"))
                        {
                            // SAMs target Air threats
                            if (candidate.Domain != EntityDomain.Air) continue;
                        }

                        double distToTarget = entity.Location.DistanceToMeters(candidate.Location);
                        if (distToTarget <= effectiveWpnRange)
                        {
                            bool alreadyFiredAtTarget = entityList.Any(e => e.IsInFlightMissile && e.TargetEntityId == candidate.EntityId && !e.IsDestroyed);
                            if (!alreadyFiredAtTarget && entity.MissileCount > 0)
                            {
                                uint missileId = _nextMissileId++;
                                string mPrefix = entity.Kind == EntityKind.Submarine ? "YJ18-SubSSM" : ((entity.Name.Contains("Carney") || entity.Kind == EntityKind.SurfaceToAirMissile) ? "SM2-BlockIIIA" : "Red-ASM");
                                var missile = new SimEntity(
                                    missileId,
                                    $"{mPrefix}-{missileId}",
                                    entity.Affiliation,
                                    EntityDomain.Air,
                                    EntityKind.SurfaceToAirMissile,
                                    entity.Location
                                )
                                {
                                    IsInFlightMissile = true,
                                    TargetEntityId = candidate.EntityId,
                                    SpeedMetersPerSecond = 1400.0, // High Velocity Mach 4 Interceptor
                                    MaxFlightTimeSeconds = 120.0,
                                    RcsSquareMeters = 0.1,
                                    LaunchLocation = entity.Location
                                };

                                AddEntity(missile);
                                entity.MissileCount--;
                                Console.WriteLine($"🚀 [WEAPON LAUNCH] Time {SimulationTimeSeconds:F1}s: {entity.Name} LAUNCHED {missile.Name} targeting {candidate.Name} (Dist: {distToTarget/1000.0:F1} km | Eff METOC Range: {effectiveWpnRange/1000.0:F1} km | VLS remaining: {entity.MissileCount})!");
                            }
                        }
                    }
                }
            }

            _disService.BroadcastEntityState(entity);
        }

        OnStateSnapshotUpdated?.Invoke(SimulationTimeSeconds, entityList);
    }

    public void Dispose()
    {
        _cts.Cancel();
        _controlListener?.Dispose();
        _disService.Dispose();
        _cts.Dispose();
    }
}
