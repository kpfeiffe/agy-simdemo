using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using SimDemo.Domain;

namespace SimDemo.Networking;

public class DisService : IDisposable
{
    private readonly UdpClient _udpSender;
    private UdpClient? _udpReceiver;
    private readonly IPEndPoint _broadcastEndPoint;
    private readonly IPEndPoint _telemetryEndPoint;
    private readonly CancellationTokenSource _cts = new();
    
    public event Action<(uint EntityId, byte ForceId, double Lat, double Lon, double Alt, float Speed, string Name)>? OnDisEntityStateReceived;

    public DisService(int port = 3000, int telemetryPort = 3001)
    {
        _broadcastEndPoint = new IPEndPoint(IPAddress.Loopback, port);
        _telemetryEndPoint = new IPEndPoint(IPAddress.Loopback, telemetryPort);
        
        _udpSender = new UdpClient();
        _udpSender.EnableBroadcast = true;

        try
        {
            _udpReceiver = new UdpClient();
            _udpReceiver.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            
            #if !NETFRAMEWORK
            if (OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
            {
                _udpReceiver.Client.SetSocketOption(SocketOptionLevel.Socket, (SocketOptionName)0x0200 /* SO_REUSEPORT */, true);
            }
            #endif

            _udpReceiver.Client.Bind(new IPEndPoint(IPAddress.Any, port));

            // Start listening task
            Task.Run(ReceiveLoopAsync, _cts.Token);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DIS Service] Receiver socket bind bypassed ({ex.Message}). Sender mode active.");
            _udpReceiver?.Dispose();
            _udpReceiver = null;
        }
    }

    public void BroadcastEntityState(SimEntity entity)
    {
        try
        {
            byte[] pduBytes = DisPduSerializer.SerializeEntityStatePdu(entity);
            
            // 1. Broadcast DIS PDU for Godot Tactical Viewport (Port 3000)
            _udpSender.Send(pduBytes, pduBytes.Length, _broadcastEndPoint);
            
            // 2. Send DIS PDU to Python Telemetry Listener (Port 3001)
            _udpSender.Send(pduBytes, pduBytes.Length, _telemetryEndPoint);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DIS Error] Failed to broadcast Entity {entity.EntityId}: {ex.Message}");
        }
    }

    private async Task ReceiveLoopAsync()
    {
        if (_udpReceiver == null) return;

        while (!_cts.Token.IsCancellationRequested)
        {
            try
            {
                var result = await _udpReceiver.ReceiveAsync(_cts.Token);
                if (result.Buffer.Length >= DisPduSerializer.EntityStatePduLength)
                {
                    var parsed = DisPduSerializer.DeserializeEntityStatePdu(result.Buffer);
                    OnDisEntityStateReceived?.Invoke(parsed);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception)
            {
                break;
            }
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _udpSender.Dispose();
        _udpReceiver?.Dispose();
        _cts.Dispose();
    }
}
