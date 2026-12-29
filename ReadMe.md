# LiveView Agent Viewer

A minimal Windows application that shows the camera of an Android phone running the **LiveView Agent** app, without [LiveView](https://github.com/Mortens4444/LiveView).

## Installation

Download `LiveViewAgentViewerSetup.msi` from the [latest release](https://github.com/Mortens4444/LiveView.Agent.Viewer/releases/latest), and run it (64-bit Windows 10 or 11). Nothing else has to be installed, the .NET runtime is in it. It puts the viewer into the Start menu, and lets the phone in through the Windows firewall on private networks. The viewer can be removed in the Settings of Windows, like any other application.

The installer is not signed, so Windows warns about an unknown publisher when it starts.

## Usage

1. Start the viewer on a computer that is on the same network as the phone.
2. In the app on the phone open **Settings**, and type in the address and the password that the viewer shows.
3. Tap **Start** on the phone. The picture appears in the viewer.

The viewer remembers the port and the password (encrypted for the Windows user). To change them, press **Stop**, and type the new ones on the phone too.

- When the phone cannot connect to a viewer that was started without the installer, let the port in once, in PowerShell as administrator: `New-NetFirewallRule -DisplayName 'LiveView Agent Viewer' -Direction Inbound -Protocol TCP -LocalPort 4444 -Profile Private -RemoteAddress LocalSubnet -Action Allow`
- Port 4444 is the one of LiveView: when LiveView runs on the same computer, choose another one, e.g. 4450.
- One phone is shown at a time: the one that connected last.
- The app has to stay in the foreground on the phone, Android takes the camera away from it otherwise.
- The picture is not encrypted on the network, but the phone sends it only to a program that knows the password. The password itself is not sent.
- Talking (the **Talk** button of the app) needs LiveView.

## How it works

The viewer does what LiveView does: it waits for the phone (`PhoneListener`), the phone tells the port of its camera, and the viewer gets the pictures from there (`PhoneCamera`). The network code is [Mtf.Network](https://github.com/Mortens4444/Mtf.Network).

## Building

```
dotnet run --project LiveView.Agent.Viewer
```

It needs the .NET 10 SDK or a newer one, on 64-bit Windows. The packages that are not on nuget.org are in the `packages` folder.

The installer (it needs nothing more, the WiX Toolset comes from nuget.org):

```
dotnet build LiveView.Agent.Viewer.Installer -c Release
```

The result is `LiveView.Agent.Viewer.Installer\bin\x64\Release\LiveViewAgentViewerSetup.msi`.

## License

[MIT](LICENSE.txt)
