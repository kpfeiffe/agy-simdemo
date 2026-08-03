using Godot;
using SimDemo.Domain;

namespace SimDemo.Visualization;

public partial class MilStd2525Renderer : Node2D
{
    public SimEntity? TrackedEntity { get; set; }

    private readonly Color BlueFrame = new Color(0.16f, 0.46f, 0.83f); // Friendly Blue
    private readonly Color RedFrame = new Color(0.83f, 0.16f, 0.16f);  // Hostile Red
    private readonly Color NeutralFrame = new Color(0.16f, 0.75f, 0.35f); // Neutral Green
    private readonly Color DarkBackground = new Color(0.08f, 0.10f, 0.14f, 0.85f);

    public override void _Draw()
    {
        if (TrackedEntity == null) return;

        Color frameColor = TrackedEntity.Affiliation switch
        {
            EntityAffiliation.Friendly => BlueFrame,
            EntityAffiliation.Hostile => RedFrame,
            _ => NeutralFrame
        };

        if (TrackedEntity.IsDestroyed)
        {
            frameColor = new Color(0.4f, 0.4f, 0.4f, 0.6f); // Dim grey for destroyed
        }

        Vector2 center = Vector2.Zero;
        float size = 32.0f;

        // Draw MIL-STD-2525 Outer Frame
        if (TrackedEntity.Affiliation == EntityAffiliation.Friendly)
        {
            // Friendly Rectangle Frame
            Rect2 rect = new Rect2(center - new Vector2(size, size * 0.75f), new Vector2(size * 2.0f, size * 1.5f));
            DrawRect(rect, DarkBackground, true);
            DrawRect(rect, frameColor, false, 3.0f);
        }
        else
        {
            // Hostile Diamond Frame
            Vector2[] diamond = new Vector2[]
            {
                center + new Vector2(0, -size * 1.1f),
                center + new Vector2(size * 1.2f, 0),
                center + new Vector2(0, size * 1.1f),
                center + new Vector2(-size * 1.2f, 0)
            };
            DrawColoredPolygon(diamond, DarkBackground);
            DrawPolyline(new Vector2[] { diamond[0], diamond[1], diamond[2], diamond[3], diamond[0] }, frameColor, 3.0f);
        }

        // Draw Entity Type Text Label inside MIL-STD-2525 Frame
        string labelText = TrackedEntity.Kind switch
        {
            EntityKind.AirDefenseRadar => "RADAR",
            EntityKind.SurfaceToAirMissile => "SAM",
            EntityKind.StrikeAircraft => "STRIKE",
            EntityKind.ReconPlatform => "RECON",
            EntityKind.GroundUnit => "GND",
            _ => "UNIT"
        };

        DrawString(ThemeDB.FallbackFont, center + new Vector2(-size * 0.8f, 4.0f), labelText, HorizontalAlignment.Left, -1, 11, frameColor);

        // Draw Entity Name above symbol
        DrawString(ThemeDB.FallbackFont, center + new Vector2(-size, -size * 1.3f), TrackedEntity.Name, HorizontalAlignment.Left, -1, 12, Colors.White);

        // Draw Radar Range Ring if emitting
        if (TrackedEntity.RadarEmitting && !TrackedEntity.IsDestroyed)
        {
            float visualRadius = (float)(TrackedEntity.RadarMaxRangeMeters / 1000.0) * 2.5f; // Scale km to pixels
            Color ringColor = TrackedEntity.TargetDetected ? new Color(1.0f, 0.84f, 0.0f, 0.35f) : new Color(frameColor.R, frameColor.G, frameColor.B, 0.2f);
            DrawArc(center, visualRadius, 0, Mathf.Tau, 64, ringColor, 1.5f);
        }
    }
}
