import socket
import struct
import time

DEFAULT_PORTS = [3001, 3000]

def run_dashboard():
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
        print("[Telemetry Error] Could not bind to any telemetry ports.")
        return

    sock.settimeout(1.0)

    entities = {}
    total_pdus = 0
    start_time = time.time()

    print(f"Starting Python Telemetry Dashboard on UDP port {bound_port}...")

    while True:
        try:
            data, _ = sock.recvfrom(2048)
            if len(data) >= 144:
                total_pdus += 1
                _, _, pdu_type, _, _, _, _ = struct.unpack(">BBBB I HH", data[:12])
                if pdu_type == 1:
                    _, _, entity_id = struct.unpack(">HHH", data[12:18])
                    force_id = data[18]
                    vx, vy, vz = struct.unpack(">fff", data[36:48])
                    lat, lon, alt = struct.unpack(">ddd", data[48:72])
                    marking = data[117:128].decode('ascii', errors='ignore').rstrip('\x00').strip()

                    entities[entity_id] = {
                        "name": marking,
                        "force": "BLUE" if force_id == 1 else "RED" if force_id == 2 else "NEUTRAL",
                        "lat": lat,
                        "lon": lon,
                        "alt": alt,
                        "speed": (vx**2 + vy**2 + vz**2)**0.5,
                        "last_seen": time.time()
                    }
        except socket.timeout:
            pass
        except KeyboardInterrupt:
            break

        # Display dashboard refresh every second
        if total_pdus > 0 and total_pdus % 20 == 0:
            uptime = time.time() - start_time
            print(f"\n=======================================================")
            print(f"   SIMDEMO CONSTRUCTIVE TELEMETRY DASHBOARD (Python)   ")
            print(f"=======================================================")
            print(f"Uptime: {uptime:.1f}s | DIS PDUs Received: {total_pdus} ({total_pdus/uptime:.1f}/s)")
            print(f"Tracked Entities: {len(entities)}\n")
            print(f"{'FORCE':<8} {'ID':<6} {'NAME':<18} {'LAT/LON':<22} {'ALT(m)':<8} {'SPEED(m/s)':<10}")
            print("-" * 75)
            for eid, info in sorted(entities.items()):
                pos_str = f"{info['lat']:.3f}, {info['lon']:.3f}"
                print(f"{info['force']:<8} {eid:<6} {info['name']:<18} {pos_str:<22} {info['alt']:<8.0f} {info['speed']:<10.1f}")
            print("=======================================================")

if __name__ == "__main__":
    run_dashboard()
