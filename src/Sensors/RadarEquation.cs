using System;
using SimDemo.Domain;

namespace SimDemo.Sensors;

public enum WeatherCondition
{
    Clear,
    LightRain,
    HeavyRain,
    MarineFog,
    DenseStorm,
    ModerateEvaporativeDuct,
    StrongEvaporativeDuct,
    StrongThermocline,
    RoughSeaState,
    ConvergenceZone
}

public class AtmosphereEnvironment
{
    public WeatherCondition CurrentWeather { get; set; } = WeatherCondition.Clear;
    public double RainRateMmPerHour { get; set; } = 0.0;
    public double FogDensityGramPerM3 { get; set; } = 0.0;

    /// <summary>
    /// Returns atmospheric attenuation coefficient in dB/km at specified frequency (Hz).
    /// </summary>
    public double GetAttenuationDbPerKm(double frequencyHz)
    {
        double freqGhz = frequencyHz / 1.0e9;
        
        // Base atmospheric attenuation (oxygen + water vapor)
        double baseDbPerKm = 0.01 * Math.Pow(freqGhz, 0.5);

        double jsonConfigDbPerKm = WeatherConfigManager.GetRfDbPerKm(CurrentWeather);
        double weatherDbPerKm = jsonConfigDbPerKm > 0.0 
            ? jsonConfigDbPerKm * Math.Pow(freqGhz, 1.1)
            : 0.0;

        return baseDbPerKm + weatherDbPerKm;
    }
}

public static class RadarEquation
{
    /// <summary>
    /// Evaluates line-of-sight and computes Signal-to-Noise Ratio (SNR in dB) of a radar target.
    /// Incorporates free-space loss, atmospheric attenuation, RCS, and standoff EW jamming.
    /// </summary>
    public static (bool Detected, double SnrDb, double RangeMeters, bool LosObstructed) EvaluateDetection(
        SimEntity radar, 
        SimEntity target, 
        AtmosphereEnvironment environment, 
        SimEntity? activeJammer = null)
    {
        if (!radar.RadarEmitting || radar.IsDestroyed || target.IsDestroyed)
        {
            return (false, -999.0, 0.0, true);
        }

        double distanceMeters = radar.Location.DistanceToMeters(target.Location);
        
        // 1. Line-Of-Sight (LOS) check with Earth curvature
        double maxHorizonMeters = GeoLocation.CalculateRadarHorizonMeters(radar.Location.AltitudeMeters, target.Location.AltitudeMeters);
        if (distanceMeters > maxHorizonMeters || distanceMeters > radar.RadarMaxRangeMeters)
        {
            return (false, -998.0, distanceMeters, true);
        }

        // 2. Radar Equation Math
        double distanceKm = distanceMeters / 1000.0;
        double wavelengthMeters = 3.0e8 / radar.RadarFrequencyHz;
        double gainLinear = Math.Pow(10.0, radar.RadarGainDb / 10.0);

        // Signal Power received Pr = (Pt * G^2 * lambda^2 * sigma) / ((4pi)^3 * R^4)
        double pt = radar.RadarPowerWatts;
        double sigma = target.RcsSquareMeters;
        double numerator = pt * gainLinear * gainLinear * wavelengthMeters * wavelengthMeters * sigma;
        double denominator = Math.Pow(4.0 * Math.PI, 3.0) * Math.Pow(distanceMeters, 4.0);
        double prWatts = numerator / denominator;

        // Two-way atmospheric attenuation (dB)
        double attnDbPerKm = environment.GetAttenuationDbPerKm(radar.RadarFrequencyHz);
        double totalAttnDb = 2.0 * attnDbPerKm * distanceKm;
        double prAttenuatedWatts = prWatts / Math.Pow(10.0, totalAttnDb / 10.0);

        // Thermal Noise Power Pn = k * T * B (k=1.38e-23, T=290K, Bandwidth=5 MHz)
        const double NoisePowerWatts = 1.38e-23 * 290.0 * 5.0e6;

        // 3. Electronic Warfare / Standoff Jamming Noise Addition
        double jammingNoisePowerWatts = 0.0;
        if (activeJammer != null && activeJammer.JammerEmitting && !activeJammer.IsDestroyed)
        {
            double jammerDistMeters = activeJammer.Location.DistanceToMeters(radar.Location);
            if (jammerDistMeters > 0)
            {
                // One-way jamming equation Pj = (Pj_tx * Gj * Gr * lambda^2) / ((4pi)^2 * Rj^2)
                double jammerGainLinear = Math.Pow(10.0, 10.0 / 10.0); // 10 dBi jammer antenna
                double jNum = activeJammer.JammerPowerWatts * jammerGainLinear * gainLinear * wavelengthMeters * wavelengthMeters;
                double jDen = Math.Pow(4.0 * Math.PI, 2.0) * Math.Pow(jammerDistMeters, 2.0);
                jammingNoisePowerWatts = jNum / jDen;
            }
        }

        double totalNoisePowerWatts = NoisePowerWatts + jammingNoisePowerWatts;
        double snrLinear = prAttenuatedWatts / totalNoisePowerWatts;
        double snrDb = 10.0 * Math.Log10(Math.Max(1.0e-15, snrLinear));

        // Detection threshold: Detection occurs if SNR >= 12.0 dB
        const double DetectionThresholdDb = 12.0;
        bool detected = snrDb >= DetectionThresholdDb;

        return (detected, snrDb, distanceMeters, false);
    }
}
