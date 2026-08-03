using System;
using System.IO;
using System.Text;
using SimDemo.Domain;

namespace SimDemo.Networking;

public static class DisPduSerializer
{
    public const int EntityStatePduLength = 144;

    /// <summary>
    /// Serializes a SimEntity into a standard 144-byte IEEE 1278.1 DIS Entity State PDU.
    /// </summary>
    public static byte[] SerializeEntityStatePdu(SimEntity entity, uint exerciseId = 1, uint siteId = 1, uint appId = 1)
    {
        byte[] buffer = new byte[EntityStatePduLength];
        using var stream = new MemoryStream(buffer);
        using var writer = new BinaryWriter(stream);

        // --- PDU HEADER (8 bytes) ---
        writer.Write((byte)6); // Protocol Version 6 (IEEE 1278.1-1995/1998)
        writer.Write((byte)exerciseId); // Exercise ID
        writer.Write((byte)1); // PDU Type 1 = Entity State PDU
        writer.Write((byte)1); // Protocol Family 1 = Entity Information/Interaction
        writer.Write(SwapBytes((uint)(DateTime.UtcNow.TimeOfDay.TotalMilliseconds * 3.6))); // Timestamp
        writer.Write(SwapBytes((ushort)EntityStatePduLength)); // PDU Length (144 bytes)
        writer.Write((ushort)0); // Padding

        // --- ENTITY IDENTIFIER (6 bytes) ---
        writer.Write(SwapBytes((ushort)siteId));
        writer.Write(SwapBytes((ushort)appId));
        writer.Write(SwapBytes((ushort)entity.EntityId));

        // --- FORCE ID (1 byte) ---
        byte forceId = entity.Affiliation switch
        {
            EntityAffiliation.Friendly => (byte)1, // Friendly (Blue)
            EntityAffiliation.Hostile => (byte)2,  // Opposing (Red)
            EntityAffiliation.Neutral => (byte)3,  // Neutral
            _ => (byte)0
        };
        writer.Write(forceId);

        writer.Write((byte)0); // Articulation Parameters Count

        // --- ENTITY TYPE RECORD (8 bytes) ---
        byte kind = entity.Domain switch
        {
            EntityDomain.Air => (byte)1,
            EntityDomain.Surface => (byte)1,
            EntityDomain.Land => (byte)1,
            _ => (byte)1
        };
        writer.Write(kind);
        writer.Write((byte)(entity.Domain == EntityDomain.Air ? 2 : 1)); // Domain
        writer.Write(SwapBytes((ushort)225)); // Country (225 = USA)
        writer.Write((byte)entity.Kind); // Category
        writer.Write((byte)0); // Subcategory
        writer.Write((byte)0); // Specific
        writer.Write((byte)0); // Extra

        // --- ALTERNATIVE ENTITY TYPE (8 bytes) ---
        writer.Write(new byte[8]);

        // --- LINEAR VELOCITY (12 bytes: float X, Y, Z in m/s) ---
        double radHeading = entity.HeadingDegrees * (Math.PI / 180.0);
        float velX = (float)(entity.SpeedMetersPerSecond * Math.Cos(radHeading));
        float velY = (float)(entity.SpeedMetersPerSecond * Math.Sin(radHeading));
        float velZ = (float)entity.ClimbRateMetersPerSecond;

        writer.Write(SwapBytes(velX));
        writer.Write(SwapBytes(velY));
        writer.Write(SwapBytes(velZ));

        // --- ENTITY LOCATION (24 bytes: double X, Y, Z in ECEF/Geo) ---
        // Simplified ECEF / Geo representation (Lat, Lon, Alt)
        writer.Write(SwapBytes(entity.Location.Latitude));
        writer.Write(SwapBytes(entity.Location.Longitude));
        writer.Write(SwapBytes(entity.Location.AltitudeMeters));

        // --- ORIENTATION (12 bytes: float Psi, Theta, Phi in radians) ---
        writer.Write(SwapBytes((float)radHeading));
        writer.Write(SwapBytes(0.0f));
        writer.Write(SwapBytes(0.0f));

        // --- ENTITY APPEARANCE (4 bytes) ---
        uint appearance = entity.IsDestroyed ? 0x00000004u : 0x00000000u;
        writer.Write(SwapBytes(appearance));

        // --- DEAD RECKONING PARAMETERS (40 bytes) ---
        writer.Write(new byte[40]);

        // --- MARKING (12 bytes: 1 byte charset + 11 ASCII chars) ---
        writer.Write((byte)1); // ASCII charset
        string marking = (entity.Name.Length > 11 ? entity.Name.Substring(0, 11) : entity.Name).PadRight(11, '\0');
        writer.Write(Encoding.ASCII.GetBytes(marking));

        // --- CAPABILITIES (4 bytes) ---
        writer.Write(new byte[4]);

        return buffer;
    }

    /// <summary>
    /// Deserializes DIS Entity State PDU and returns entity state telemetry tuple.
    /// </summary>
    public static (uint EntityId, byte ForceId, double Lat, double Lon, double Alt, float Speed, string Name) DeserializeEntityStatePdu(byte[] data)
    {
        if (data.Length < EntityStatePduLength)
        {
            throw new ArgumentException($"DIS PDU buffer too small ({data.Length} bytes, expected {EntityStatePduLength})");
        }

        using var stream = new MemoryStream(data);
        using var reader = new BinaryReader(stream);

        byte version = reader.ReadByte();
        byte exercise = reader.ReadByte();
        byte pduType = reader.ReadByte();
        reader.ReadByte(); // Protocol family
        reader.ReadUInt32(); // Timestamp
        reader.ReadUInt16(); // Length
        reader.ReadUInt16(); // Padding

        ushort site = SwapBytes(reader.ReadUInt16());
        ushort app = SwapBytes(reader.ReadUInt16());
        ushort entityId = SwapBytes(reader.ReadUInt16());

        byte forceId = reader.ReadByte();
        reader.ReadByte(); // Articulations

        stream.Seek(8 + 8, SeekOrigin.Current); // Skip Entity Type & Alt Entity Type

        float vx = SwapBytes(reader.ReadSingle());
        float vy = SwapBytes(reader.ReadSingle());
        float vz = SwapBytes(reader.ReadSingle());
        float speed = (float)Math.Sqrt(vx * vx + vy * vy + vz * vz);

        double lat = SwapBytes(reader.ReadDouble());
        double lon = SwapBytes(reader.ReadDouble());
        double alt = SwapBytes(reader.ReadDouble());

        stream.Seek(12 + 4 + 40, SeekOrigin.Current); // Skip Orientation, Appearance, Dead Reckoning

        byte charset = reader.ReadByte();
        byte[] markingBytes = reader.ReadBytes(11);
        string name = Encoding.ASCII.GetString(markingBytes).TrimEnd('\0');

        return (entityId, forceId, lat, lon, alt, speed, name);
    }

    // Helper functions for DIS network byte ordering (Big-Endian)
    private static ushort SwapBytes(ushort val) => (ushort)((val >> 8) | (val << 8));
    private static uint SwapBytes(uint val) => ((val & 0x000000FF) << 24) | ((val & 0x0000FF00) << 8) | ((val & 0x00FF0000) >> 8) | ((val & 0xFF000000) >> 24);
    private static float SwapBytes(float val)
    {
        byte[] bytes = BitConverter.GetBytes(val);
        Array.Reverse(bytes);
        return BitConverter.ToSingle(bytes, 0);
    }
    private static double SwapBytes(double val)
    {
        byte[] bytes = BitConverter.GetBytes(val);
        Array.Reverse(bytes);
        return BitConverter.ToDouble(bytes, 0);
    }
}
