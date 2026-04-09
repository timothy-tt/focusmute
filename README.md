# Focusmute

A small tool (42KB) that automatically mutes other apps when your game, presentation, or any app gets focus. Unmutes when you switch away.

![Focusmute](screenshot.png)

## How to run

1. Download `Focusmute.exe` from the [latest release](../../releases/latest)
2. Run it — no install needed (works on any Windows 10/11)
3. Select your app from the dropdown
4. Move any apps you **don't** want muted to the bottom list using the arrow buttons
5. Hit **Start**
6. Alt-tab to your app — everything in the mute list gets silenced instantly
7. Alt-tab away — everything unmutes
8. Closing the window minimizes to the system tray — right-click the tray icon to show or quit

## Build from source

Requires [.NET SDK](https://dotnet.microsoft.com/download).

```
dotnet build Focusmute.csproj -c Release
```

Output: `bin\Release\net48\Focusmute.exe`

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md) — free for personal use. For commercial licensing, contact tim@zegoe.com.
