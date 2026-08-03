using System;
using SimDemo.Domain;

namespace SimDemo.Sensors;

public static class SensorRangeCalculator
{
    public static double GetRadarAttenuationFactor(WeatherCondition weather) => WeatherConfigManager.GetRadarAttenuationFactor(weather);

    public static void UpdateDynamicSensorRanges(SimEntity entity, AtmosphereEnvironment environment)
    {
        if (entity.IsDestroyed) return;

        var weatherProfile = WeatherConfigManager.GetProfile(environment.CurrentWeather);

        // 1. METOC Radar Range Attenuation (from config/weather_profiles.json)
        entity.EffectiveRadarRangeMeters = entity.RadarMaxRangeMeters * weatherProfile.RadarAttenuationFactor;

        // 2. METOC EO/IR (Thermal / Visible) Attenuation (Beer-Lambert Optical Extinction from JSON config)
        entity.EffectiveEoirRangeMeters = entity.EoirMaxRangeMeters * weatherProfile.EoirAttenuationFactor;

        // 3. METOC Acoustic / Sonar Range Attenuation (Sea State & Wind Noise from JSON config)
        entity.EffectiveAcousticRangeMeters = entity.AcousticMaxRangeMeters * weatherProfile.AcousticAttenuationFactor;

        // 4. EW Standoff Jamming Footprint
        if (entity.HasJammer && entity.JammerEmitting)
        {
            entity.EffectiveJammingRangeMeters = 75000.0 * (entity.JammerPowerWatts / 5000.0);
        }
    }
}
