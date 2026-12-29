using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using Mtf.Network;
using Mtf.Network.EventArg;

namespace LiveView.Agent.Viewer;

/// <summary>Waits for the phones as LiveView does. A phone connects, and tells the name and the port of its camera.</summary>
public sealed class PhoneListener : IDisposable
{
    private const string CameraMessage = "VideoCaptureSourcesResponse";
    private const int MaxLineLength = 4096;

    private readonly Server server;
    private readonly ConditionalWeakTable<Socket, StringBuilder> unfinishedLines = new();

    public PhoneListener(int port)
    {
        server = new Server(listenerPort: (ushort)port);
        server.DataArrived += Server_DataArrived;
    }

    /// <summary>Raised on a background thread.</summary>
    public event Action<string, IPEndPoint>? CameraFound;

    /// <exception cref="SocketException">The port is in use.</exception>
    public void Start()
    {
        server.Start();
    }

    public void Dispose()
    {
        server.DataArrived -= Server_DataArrived;
        server.Dispose();
    }

    private void Server_DataArrived(object? sender, DataArrivedEventArgs e)
    {
        if (e.Socket.RemoteEndPoint is not IPEndPoint phone)
        {
            return;
        }

        // A message is a line, but it may arrive in pieces.
        var text = unfinishedLines.GetOrCreateValue(e.Socket);
        lock (text)
        {
            text.Append(Encoding.UTF8.GetString(e.Data));
            var lines = text.ToString().Split('\n');
            text.Clear();
            if (lines[^1].Length <= MaxLineLength)
            {
                text.Append(lines[^1]);
            }

            foreach (var line in lines[..^1])
            {
                if (ParseCamera(line.Trim()) is var (name, port))
                {
                    // Only the port comes from the message: the picture is asked from the phone that sent it, and from nobody else.
                    CameraFound?.Invoke(name, new IPEndPoint(phone.Address, port));
                }
            }
        }
    }

    /// <summary>E.g. "VideoCaptureSourcesResponse|Camera=192.168.0.20:35623".</summary>
    /// <returns>Null when it is another message.</returns>
    internal static (string Name, int Port)? ParseCamera(string line)
    {
        var parts = line.Split('|');
        if (parts.Length != 2 || parts[0] != CameraMessage)
        {
            return null;
        }

        var camera = parts[1].Split(';')[0];
        var nameEnd = camera.LastIndexOf('=');
        return nameEnd > 0 && IPEndPoint.TryParse(camera[(nameEnd + 1)..], out var endPoint) && endPoint.Port > 0 ? (camera[..nameEnd], endPoint.Port) : null;
    }
}
