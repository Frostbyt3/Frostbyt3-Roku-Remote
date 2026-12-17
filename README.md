# Frostbyt3 Roku Remote

A lightweight, native Windows desktop application for discovering and controlling Roku devices on your local network. Built by Frostbyt3 Gaming using C#, WPF, and .NET 10 LTS.

The interface is inspired by the physical Roku remote, with a custom charcoal and Frostbyt3 blue theme. No third-party runtime libraries are currently required.

## Features

- Automatic Roku discovery using SSDP across eligible IPv4 network interfaces, with multiple discovery attempts.
- Device selection and manual IP connection.
- Device identity verification and last-device persistence.
- Optional automatic reconnection to the last device.
- Physical-style directional pad, OK, Home, Back, Instant Replay, Options, and playback controls.
- Collapsible text input for typing or pasting into Roku search fields, with Enter-to-send and remote Backspace.
- Conditional power, sleep, and volume controls based on device capabilities.
- Local settings stored as JSON.

Press-and-hold controls, keyboard navigation shortcuts, application shortcuts, and a dedicated settings interface are planned. See [TODO.md](TODO.md).

## Requirements

- Windows with the .NET 10 Desktop Runtime (for framework-dependent builds).
- A compatible Roku device reachable over the local network.
- Roku External Control Protocol (ECP) access enabled.
- For development: Visual Studio with the .NET desktop development workload and .NET 10 SDK.

## Roku setup

On the Roku, navigate to **Settings > System > Advanced system settings > Control by mobile apps**. Ensure network access permits external control from your PC. Depending on the Roku model and software version, enabling the permissive network access option may be necessary.

Keep ECP access restricted to a trusted local network. Do not expose TCP port 8060 to the internet.

## Building and running

Open the solution in Visual Studio, build it, and press **F5** to launch with debugging or **Ctrl+F5** to launch without debugging.

Alternatively, from the directory containing the project file:

```powershell
dotnet build
dotnet run
```

Select a discovered Roku and click **Connect to device**. If discovery fails, refresh the list or enter the device's local IP address manually.

## Project structure

```text
Frostbyt3.RokuRemote/
├── Resources/
│   ├── Icons/
│   ├── Styles/
│   │   ├── Controls.xaml
│   │   └── RemoteControls.xaml
│   └── Themes/
│       └── DarkTheme.xaml
├── Source/
│   ├── Models/
│   ├── Services/
│   ├── ViewModels/
│   └── Views/
├── App.xaml
├── App.xaml.cs
├── MainWindow.xaml
└── MainWindow.xaml.cs
```

The application uses MVVM with lightweight, custom command and property-notification infrastructure. Services handle network discovery, remote commands, and settings persistence; XAML resource dictionaries define the theme and reusable control templates.

## Network communication

Discovery uses SSDP multicast at `239.255.255.250:1900`. Device information and remote commands use Roku ECP over HTTP, normally on TCP port `8060`.

Example endpoints:

```text
GET  /query/device-info
POST /keypress/Home
POST /keypress/Select
POST /keydown/Fwd
POST /keyup/Fwd
```

The service exposes key-down and key-up methods, but the current interface uses single keypress commands.

## Settings

Settings are stored at:

```text
%LOCALAPPDATA%\Frostbyt3\RokuRemote\settings.json
```

The file stores the automatic reconnection preference and last connected device. Automatic reconnection is disabled by default.

## Development status

The core remote interface has been tested against a Roku Premiere running Roku OS 16.0.4. Discovery, connection, settings loading and saving, navigation, and standard remote buttons have been exercised successfully.

Discovery can occasionally miss a device; multiple SSDP attempts improve resilience. Press-and-hold behavior is not yet wired into the UI. TV-specific controls, automatic reconnection edge cases, and compatibility with other Roku models require further testing.

## License

Frostbyt3 Roku Remote is licensed under the FBL License.
See [LICENSE](https://github.com/Frostbyt3/Frostbyt3-Roku-Remote/blob/main/LICENSE) for details.

Developed by **Frostbyt3 Gaming LLC**. This is an independent application and is not affiliated with or endorsed by Roku.
