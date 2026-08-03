import socket
import struct
import time
import sys

DEFAULT_PORTS = [3001, 3000]
ENTITY_STATE_PDU_SIZE = 144

def parse_dis_pdu(data):
    if len(data) < ENTITY_STATE_PDU_SIZE:
        return None

    # Unpack Header
    version, exercise_id, pdu_type, family, timestamp, length, padding = struct.unpack(">BBBB I HH", data[:12])
    if pdu_type != 1:  # Entity State PDU = 1
        return None

    # Unpack Entity ID & Force ID
    site, app, entity_id = struct.unpack(">HHH", data[12:18])
    force_id = data[18]

    # Unpack Velocity (float x, y, z)
    vx, vy, vz = struct.unpack(">fff", data[36:48])
    speed = (vx**2 + vy**2 + vz**2) ** 0.5

    # Unpack Geo Location (double lat, lon, alt)
    lat, lon, alt = struct.unpack(">ddd", data[48:72])

    # Unpack Marking string
    marking_bytes = data[117:128]
    marking = marking_bytes.decode('ascii', errors='ignore').rstrip('\x00').strip()

    force_label = {1: "BLUE (Friendly)", 2: "RED (Hostile)", 3: "NEUTRAL"}.get(force_id, f"UNKNOWN({force_id})")

    return {
        "entity_id": entity_id,
        "name": marking,
        "force": force_label,
        "lat": lat,
        "lon": lon,
        "alt_m": alt,
        "speed_m_s": speed
    }

def main():
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM, socket.IPPROTO_UDP)
    sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    if hasattr(socket, 'SO_REUSEPORT'):
        try:
            sock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEPORT, 1)
        except Exception:
            pass

    bound_port = None
    for port in DEFAULT_PORTS:
        try:
            sock.bind(('0.0.0.0', port))
            bound_port = port
            break
        except OSError:
            continue

    if bound_port is None:
        print(f"[DIS Listener Error] Could not bind to ports {DEFAULT_PORTS}.")
        sys.exit(1)

    print(f"=== SIMDEMO DIS Telemetry Listener (Python / uv) ===")
    print(f"Listening for DIS IEEE 1278.1 Entity State PDUs on UDP port {bound_port}...\n")

    pdu_count = 0
    start_time = time.time()

    try:
        while True:
            data, addr = sock.recvfrom(2048)
            parsed = parse_dis_pdu(data)
            if parsed:
                pdu_count += 1
                rate = pdu_count / (time.time() - start_time + 1e-5)
                print(f"[{time.strftime('%H:%M:%S')}] DIS PDU #{pdu_count} ({rate:.1f} PDU/s) | {parsed['force']} {parsed['name']} (ID: {parsed['entity_id']}) -> Lat: {parsed['lat']:.4f}, Lon: {parsed['lon']:.4f}, Alt: {parsed['alt_m']:.0f}m, Speed: {parsed['speed_m_s']:.1f} m/s")
    except KeyboardInterrupt:
        print("\nDIS Telemetry listener stopped.")

if __name__ == "__main__":
    main()
