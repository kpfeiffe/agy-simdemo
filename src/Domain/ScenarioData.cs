using System.Collections.Generic;
using System.Text.Json.Serialization;
using SimDemo.Domain;

namespace SimDemo.Domain;

public class ScenarioPlaybox
{
    [JsonPropertyName("origin_latitude")]
    public double OriginLatitude { get; set; } = 32.0;

    [JsonPropertyName("origin_longitude")]
    public double OriginLongitude { get; set; } = -117.0;

    [JsonPropertyName("width_km")]
    public double WidthKm { get; set; } = 200.0;

    [JsonPropertyName("height_km")]
    public double HeightKm { get; set; } = 200.0;

    [JsonPropertyName("min_altitude_m")]
    public double MinAltitudeMeters { get; set; } = 0.0;

    [JsonPropertyName("max_altitude_m")]
    public double MaxAltitudeMeters { get; set; } = 25000.0;
}

public class ScenarioMetoc
{
    [JsonPropertyName("weather_condition")]
    public string WeatherCondition { get; set; } = "Clear";

    [JsonPropertyName("rain_rate_mm_hr")]
    public double RainRateMmPerHour { get; set; } = 0.0;

    [JsonPropertyName("fog_density_g_m3")]
    public double FogDensityGramPerM3 { get; set; } = 0.0;

    [JsonPropertyName("sea_state")]
    public int SeaState { get; set; } = 1;

    [JsonPropertyName("air_temperature_c")]
    public double AirTemperatureCelsius { get; set; } = 20.0;

    [JsonPropertyName("wind_heading_deg")]
    public double WindHeadingDegrees { get; set; } = 0.0;

    [JsonPropertyName("wind_speed_m_s")]
    public double WindSpeedMetersPerSecond { get; set; } = 0.0;
}

public class ScenarioEntityDto
{
    [JsonPropertyName("id")]
    public uint Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("affiliation")]
    public string Affiliation { get; set; } = "Friendly";

    [JsonPropertyName("domain")]
    public string Domain { get; set; } = "Air";

    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "StrikeAircraft";

    [JsonPropertyName("latitude")]
    public double Latitude { get; set; }

    [JsonPropertyName("longitude")]
    public double Longitude { get; set; }

    [JsonPropertyName("altitude_m")]
    public double AltitudeMeters { get; set; }

    [JsonPropertyName("heading_deg")]
    public double HeadingDegrees { get; set; }

    [JsonPropertyName("speed_m_s")]
    public double SpeedMetersPerSecond { get; set; }

    [JsonPropertyName("rcs_m2")]
    public double RcsSquareMeters { get; set; } = 5.0;

    [JsonPropertyName("radar_emitting")]
    public bool RadarEmitting { get; set; } = false;

    [JsonPropertyName("radar_power_w")]
    public double RadarPowerWatts { get; set; } = 50000.0;

    [JsonPropertyName("radar_frequency_hz")]
    public double RadarFrequencyHz { get; set; } = 3.0e9;

    [JsonPropertyName("radar_max_range_m")]
    public double RadarMaxRangeMeters { get; set; } = 150000.0;

    [JsonPropertyName("has_jammer")]
    public bool HasJammer { get; set; } = false;

    [JsonPropertyName("jammer_emitting")]
    public bool JammerEmitting { get; set; } = false;

    [JsonPropertyName("jammer_power_w")]
    public double JammerPowerWatts { get; set; } = 1000.0;

    [JsonPropertyName("missile_count")]
    public int MissileCount { get; set; } = 0;

    [JsonPropertyName("weapon_max_range_m")]
    public double WeaponMaxRangeMeters { get; set; } = 0.0;

    [JsonPropertyName("has_flares")]
    public bool HasFlares { get; set; } = false;

    [JsonPropertyName("flare_count")]
    public int FlareCount { get; set; } = 0;

    [JsonPropertyName("auto_dispense_flares")]
    public bool AutoDispenseFlares { get; set; } = true;

    [JsonPropertyName("auto_dispense_range_m")]
    public double AutoDispenseRangeMeters { get; set; } = 15000.0;
}

public class ScenarioData
{
    [JsonPropertyName("scenario_name")]
    public string ScenarioName { get; set; } = "Default Scenario";

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("playbox")]
    public ScenarioPlaybox Playbox { get; set; } = new();

    [JsonPropertyName("metoc")]
    public ScenarioMetoc Metoc { get; set; } = new();

    [JsonPropertyName("entities")]
    public List<ScenarioEntityDto> Entities { get; set; } = new();
}
