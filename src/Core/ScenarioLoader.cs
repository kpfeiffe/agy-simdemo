using System;
using System.IO;
using System.Text.Json;
using SimDemo.Domain;
using SimDemo.Sensors;

namespace SimDemo.Core;

public static class ScenarioLoader
{
    public static ScenarioData LoadScenarioFromJson(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"Scenario JSON file not found: {filePath}");
        }

        string jsonContent = File.ReadAllText(filePath);
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip
        };

        var scenario = JsonSerializer.Deserialize<ScenarioData>(jsonContent, options);
        if (scenario == null)
        {
            throw new InvalidDataException($"Failed to parse scenario JSON file: {filePath}");
        }

        return scenario;
    }

    public static void PopulateSimulationFromScenario(SimulationManager simManager, ScenarioData scenario)
    {
        // Parse Weather
        if (Enum.TryParse<WeatherCondition>(scenario.Metoc.WeatherCondition, true, out var weather))
        {
            simManager.SetWeather(weather);
        }

        // Populate Entities
        foreach (var dto in scenario.Entities)
        {
            Enum.TryParse<EntityAffiliation>(dto.Affiliation, true, out var affiliation);
            Enum.TryParse<EntityDomain>(dto.Domain, true, out var domain);
            Enum.TryParse<EntityKind>(dto.Kind, true, out var kind);

            var loc = new GeoLocation(dto.Latitude, dto.Longitude, dto.AltitudeMeters);
            var entity = new SimEntity(dto.Id, dto.Name, affiliation, domain, kind, loc)
            {
                HeadingDegrees = dto.HeadingDegrees,
                SpeedMetersPerSecond = dto.SpeedMetersPerSecond,
                RcsSquareMeters = dto.RcsSquareMeters,
                RadarEmitting = dto.RadarEmitting,
                RadarPowerWatts = dto.RadarPowerWatts,
                RadarFrequencyHz = dto.RadarFrequencyHz,
                RadarMaxRangeMeters = dto.RadarMaxRangeMeters,
                HasJammer = dto.HasJammer,
                JammerEmitting = dto.JammerEmitting,
                JammerPowerWatts = dto.JammerPowerWatts,
                MissileCount = dto.MissileCount,
                WeaponMaxRangeMeters = dto.WeaponMaxRangeMeters,
                HasFlares = dto.HasFlares,
                FlareCount = dto.FlareCount,
                AutoDispenseFlares = dto.AutoDispenseFlares,
                AutoDispenseRangeMeters = dto.AutoDispenseRangeMeters
            };

            simManager.AddEntity(entity);
            simManager.BroadcastEntityState(entity);
        }

        Console.WriteLine($"[Scenario Loader] Successfully loaded '{scenario.ScenarioName}' with {scenario.Entities.Count} entities, Playbox Origin ({scenario.Playbox.OriginLatitude}, {scenario.Playbox.OriginLongitude}), Weather: {scenario.Metoc.WeatherCondition}");
    }
}
