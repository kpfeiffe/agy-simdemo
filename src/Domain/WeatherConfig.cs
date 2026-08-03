using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace SimDemo.Domain;

public class WeatherProfile
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "Clear";

    [JsonPropertyName("display_name")]
    public string DisplayName { get; set; } = "Clear";

    [JsonPropertyName("radar_attenuation_factor")]
    public double RadarAttenuationFactor { get; set; } = 1.0;

    [JsonPropertyName("eoir_attenuation_factor")]
    public double EoirAttenuationFactor { get; set; } = 1.0;

    [JsonPropertyName("acoustic_attenuation_factor")]
    public double AcousticAttenuationFactor { get; set; } = 1.0;

    [JsonPropertyName("rf_attenuation_db_per_km")]
    public double RfAttenuationDbPerKm { get; set; } = 0.0;

    [JsonPropertyName("optical_extinction_coeff")]
    public double OpticalExtinctionCoeff { get; set; } = 0.05;

    [JsonPropertyName("sea_state")]
    public int SeaState { get; set; } = 1;

    [JsonPropertyName("rain_rate_mm_hr")]
    public double RainRateMmHr { get; set; } = 0.0;

    [JsonPropertyName("fog_density_g_m3")]
    public double FogDensityGM3 { get; set; } = 0.0;
}

public class WeatherConfigContainer
{
    [JsonPropertyName("weather_profiles")]
    public List<WeatherProfile> WeatherProfiles { get; set; } = new();
}
