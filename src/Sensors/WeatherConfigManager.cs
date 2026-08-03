using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using SimDemo.Domain;

namespace SimDemo.Sensors;

public static class WeatherConfigManager
{
    private static readonly Dictionary<string, WeatherProfile> _profiles = new(StringComparer.OrdinalIgnoreCase);

    static WeatherConfigManager()
    {
        LoadWeatherProfiles();
    }

    public static void LoadWeatherProfiles(string configFilePath = "config/weather_profiles.json")
    {
        _profiles.Clear();
        try
        {
            if (File.Exists(configFilePath))
            {
                string json = File.ReadAllText(configFilePath);
                var container = JsonSerializer.Deserialize<WeatherConfigContainer>(json);
                if (container != null && container.WeatherProfiles != null)
                {
                    foreach (var p in container.WeatherProfiles)
                    {
                        _profiles[p.Name] = p;
                    }
                    Console.WriteLine($"[Weather Config] Loaded {_profiles.Count} METOC weather profiles from '{configFilePath}'.");
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Weather Config] Warning: Error loading '{configFilePath}': {ex.Message}. Falling back to default built-in profiles.");
        }

        PopulateDefaultFallbackProfiles();
    }

    private static void PopulateDefaultFallbackProfiles()
    {
        _profiles["Clear"] = new WeatherProfile { Name = "Clear", DisplayName = "Clear", RadarAttenuationFactor = 1.0, EoirAttenuationFactor = 1.0, AcousticAttenuationFactor = 1.0 };
        _profiles["MarineFog"] = new WeatherProfile { Name = "MarineFog", DisplayName = "Marine Fog", RadarAttenuationFactor = 0.85, EoirAttenuationFactor = 0.40, AcousticAttenuationFactor = 0.80, RfAttenuationDbPerKm = 0.15 };
        _profiles["LightRain"] = new WeatherProfile { Name = "LightRain", DisplayName = "Light Rain", RadarAttenuationFactor = 0.75, EoirAttenuationFactor = 0.50, AcousticAttenuationFactor = 0.70, RfAttenuationDbPerKm = 0.35 };
        _profiles["HeavyRain"] = new WeatherProfile { Name = "HeavyRain", DisplayName = "Heavy Rain", RadarAttenuationFactor = 0.55, EoirAttenuationFactor = 0.30, AcousticAttenuationFactor = 0.50, RfAttenuationDbPerKm = 1.25 };
        _profiles["DenseStorm"] = new WeatherProfile { Name = "DenseStorm", DisplayName = "Dense Storm", RadarAttenuationFactor = 0.35, EoirAttenuationFactor = 0.15, AcousticAttenuationFactor = 0.30, RfAttenuationDbPerKm = 3.50 };
    }

    public static WeatherProfile GetProfile(WeatherCondition condition) => GetProfile(condition.ToString());

    public static WeatherProfile GetProfile(string name)
    {
        if (_profiles.TryGetValue(name, out var profile))
        {
            return profile;
        }

        return _profiles.TryGetValue("Clear", out var defaultProfile) ? defaultProfile : new WeatherProfile();
    }

    public static double GetRadarAttenuationFactor(WeatherCondition weather) => GetProfile(weather).RadarAttenuationFactor;
    public static double GetEoirAttenuationFactor(WeatherCondition weather) => GetProfile(weather).EoirAttenuationFactor;
    public static double GetAcousticAttenuationFactor(WeatherCondition weather) => GetProfile(weather).AcousticAttenuationFactor;
    public static double GetRfDbPerKm(WeatherCondition weather) => GetProfile(weather).RfAttenuationDbPerKm;
}
