using System.Net;
using System.Security.Authentication;
using Mtf.Exceptions;
using Mtf.Network;

namespace LiveView.Agent.Viewer;

/// <summary>Gets the pictures of one phone. A lost connection is made again.</summary>
public sealed class PhoneCamera : IDisposable
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    /// <summary>The connection is lost when no picture comes for so long.</summary>
    private static readonly TimeSpan PictureTimeout = TimeSpan.FromSeconds(5);

    private readonly CancellationTokenSource stopping = new();
    private readonly IPEndPoint endPoint;
    private readonly string password;
    private long lastPicture;

    public PhoneCamera(IPEndPoint endPoint, string password)
    {
        this.endPoint = endPoint;
        this.password = password;
    }

    /// <summary>Raised on a background thread. The receiver disposes the picture.</summary>
    public event Action<Image>? PictureArrived;

    /// <summary>Raised on a background thread with the reason when there is no picture.</summary>
    public event Action<string>? Failed;

    public void Start()
    {
        var token = stopping.Token;
        _ = Task.Run(() => RunAsync(token));
    }

    public void Dispose()
    {
        PictureArrived = null;
        Failed = null;
        stopping.Cancel();
    }

    private async Task RunAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            var error = await ReceiveAsync(token);
            if (error != null && !token.IsCancellationRequested)
            {
                Failed?.Invoke(error);
                await Task.Delay(RetryDelay, token).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            }
        }
    }

    /// <returns>Why there is no picture any more.</returns>
    private async Task<string?> ReceiveAsync(CancellationToken token)
    {
        using var client = new VideoCaptureClient(endPoint.Address.ToString(), endPoint.Port) { Password = password };
        client.FrameArrived += (sender, e) =>
        {
            Interlocked.Exchange(ref lastPicture, Environment.TickCount64);
            if (PictureArrived is { } handler)
            {
                handler(e.Frame);
            }
            else
            {
                e.Frame.Dispose();
            }
        };

        try
        {
            Interlocked.Exchange(ref lastPicture, Environment.TickCount64);
            client.Start();
            while (Environment.TickCount64 - Interlocked.Read(ref lastPicture) < PictureTimeout.TotalMilliseconds)
            {
                await Task.Delay(500, token);
            }

            return "the phone sends no picture";
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (AuthenticationException)
        {
            return "another password is set on the phone";
        }
        catch (ConnectionTimedOutException)
        {
            return "the phone cannot be reached";
        }
        catch (Exception ex)
        {
            return ex.Message.TrimEnd('.');
        }
        finally
        {
            client.Stop();
        }
    }
}
