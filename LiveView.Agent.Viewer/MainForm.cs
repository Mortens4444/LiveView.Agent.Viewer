using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace LiveView.Agent.Viewer;

public sealed class MainForm : Form
{
    private readonly TextBox address = new() { ReadOnly = true, TabStop = false, Dock = DockStyle.Fill };
    private readonly TextBox password = new() { Dock = DockStyle.Fill };
    private readonly NumericUpDown port = new() { Minimum = 1, Maximum = 65535, Dock = DockStyle.Fill };
    private readonly Button startStop = new() { AutoSize = true, Dock = DockStyle.Fill };
    private readonly Label status = new() { AutoSize = true, Dock = DockStyle.Bottom, Padding = new Padding(6) };
    private readonly PictureBox picture = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };
    private readonly ViewerSettings settings;

    private PhoneListener? listener;
    private PhoneCamera? camera;

    /// <summary>The newest picture that is not shown yet: when they come faster than they can be shown, the older ones are dropped.</summary>
    private Image? nextPicture;

    public MainForm()
    {
        Text = "LiveView Agent Viewer";
        Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        ClientSize = new Size(480, 720);
        MinimumSize = new Size(360, 400);

        settings = ViewerSettings.Load(out var storedPassword);
        password.Text = storedPassword;
        port.Value = Math.Clamp(settings.Port, 1, 65535);

        var top = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 3, Padding = new Padding(6) };
        top.ColumnStyles.Add(new ColumnStyle());
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle());
        AddRow(top, 0, "Address for the phone:", address);
        AddRow(top, 1, "Password for the phone:", password);
        AddRow(top, 2, "Port:", port);
        top.Controls.Add(startStop, 2, 0);
        top.SetRowSpan(startStop, 3);

        Controls.Add(picture);
        Controls.Add(top);
        Controls.Add(status);
        startStop.Click += (sender, e) => StartOrStop();
        port.ValueChanged += (sender, e) => ShowAddress();
        ShowAddress();
        Shown += (sender, e) => StartOrStop();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        StopListening();
        base.OnFormClosed(e);
    }

    private static void AddRow(TableLayoutPanel panel, int row, string name, Control control)
    {
        panel.Controls.Add(new Label { Text = name, AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        panel.Controls.Add(control, 1, row);
    }

    private void StartOrStop()
    {
        if (listener != null)
        {
            StopListening();
            status.Text = "Stopped.";
        }
        else
        {
            StartListening();
        }

        startStop.Text = listener == null ? "Start" : "Stop";
        password.ReadOnly = listener != null;
        port.Enabled = listener == null;
    }

    private void StartListening()
    {
        password.Text = password.Text.Trim();
        if (password.Text.Length < ViewerSettings.MinPasswordLength)
        {
            status.Text = $"The password must have at least {ViewerSettings.MinPasswordLength} characters.";
            return;
        }

        var newListener = new PhoneListener((int)port.Value);
        newListener.CameraFound += (name, endPoint) => RunOnForm(() => ShowCamera(name, endPoint));
        try
        {
            newListener.Start();
            listener = newListener;
            settings.Port = (int)port.Value;
            settings.Save(password.Text);
            status.Text = "Waiting for the phone: type in the address and the password in the LiveView Agent app, and tap Start.";
        }
        catch (SocketException ex)
        {
            newListener.Dispose();
            status.Text = $"Port {port.Value} cannot be used, choose another one. {ex.Message}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            status.Text = $"It works, but the settings cannot be saved. {ex.Message}";
        }
    }

    private void StopListening()
    {
        listener?.Dispose();
        listener = null;
        camera?.Dispose();
        camera = null;
        Interlocked.Exchange(ref nextPicture, null)?.Dispose();
        ShowPicture(null);
    }

    private void ShowCamera(string name, IPEndPoint endPoint)
    {
        if (listener == null)
        {
            return;
        }

        camera?.Dispose();
        var newCamera = new PhoneCamera(endPoint, password.Text);
        camera = newCamera;
        status.Text = $"{name} ({endPoint}): connecting...";
        var isShown = false;
        newCamera.PictureArrived += image =>
        {
            // The form is asked to show it only when it has already taken the previous one.
            var previous = Interlocked.Exchange(ref nextPicture, image);
            previous?.Dispose();
            if (previous == null)
            {
                RunOnForm(() =>
                {
                    var newest = Interlocked.Exchange(ref nextPicture, null);
                    if (!ReferenceEquals(camera, newCamera))
                    {
                        newest?.Dispose();
                        return;
                    }

                    ShowPicture(newest);
                    if (!isShown)
                    {
                        isShown = true;
                        status.Text = $"{name} ({endPoint})";
                    }
                });
            }
        };
        newCamera.Failed += reason => RunOnForm(() =>
        {
            if (ReferenceEquals(camera, newCamera))
            {
                isShown = false;
                ShowPicture(null);
                status.Text = $"{name} ({endPoint}): {reason}. Trying again...";
            }
        });
        newCamera.Start();
    }

    private void ShowPicture(Image? image)
    {
        var previous = picture.Image;
        picture.Image = image;
        previous?.Dispose();
    }

    private void RunOnForm(Action action)
    {
        try
        {
            BeginInvoke(action);
        }
        catch (InvalidOperationException)
        {
            // The window is closed.
        }
    }

    /// <summary>The addresses of the computer in the networks that have a gateway: the phone is in one of them.</summary>
    private void ShowAddress()
    {
        var addresses = NetworkInterface.GetAllNetworkInterfaces()
            .Where(network => network.OperationalStatus == OperationalStatus.Up)
            .Select(network => network.GetIPProperties())
            .Where(properties => properties.GatewayAddresses.Any(gateway => !gateway.Address.Equals(IPAddress.Any) && !gateway.Address.Equals(IPAddress.IPv6Any)))
            .SelectMany(properties => properties.UnicastAddresses)
            .Where(item => item.Address.AddressFamily == AddressFamily.InterNetwork)
            .Select(item => $"{item.Address}:{port.Value}");
        address.Text = String.Join(" or ", addresses);
    }
}
