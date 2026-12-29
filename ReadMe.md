# LiveView Agent Viewer

A minimal Windows application that shows the camera of an Android phone running the **LiveView Agent** app, without [LiveView](https://github.com/Mortens4444/LiveView).

## Usage

1. Start the viewer on a computer that is on the same network as the phone.
2. In the app on the phone open **Settings**, and type in the address and the password that the viewer shows.
3. Tap **Start** on the phone. The picture appears in the viewer.

The viewer remembers the port and the password (encrypted for the Windows user). To change them, press **Stop**, and type the new ones on the phone too.

- When the phone cannot connect, let the port in once, in PowerShell as administrator: `New-NetFirewallRule -DisplayName 'LiveView Agent Viewer' -Direction Inbound -Protocol TCP -LocalPort 4444 -Profile Private -RemoteAddress LocalSubnet -Action Allow`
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

## License

[MIT](LICENSE.txt)
