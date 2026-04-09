# Focusmute

Automatically mutes other apps when your game gets focus. Unmutes when you switch away.

## How it works

1. Select your game from the dropdown (lists all apps currently producing audio)
2. Arrange which apps should be muted or left alone using the two lists
3. Hit **Start**
4. Alt-tab to your game — everything in the mute list gets silenced instantly
5. Alt-tab away — everything unmutes

Uses Windows `SetWinEventHook` for instant, event-driven focus detection (no polling). Audio control via Windows Audio Session API (WASAPI).

## Features

- **Event-driven** — reacts instantly to focus changes, no polling
- **Selective muting** — choose exactly which apps to mute or leave alone
- **Remembers your settings** — persists across restarts
- **System tray** — closing the window minimizes to tray, right-click to show or quit
- **Portable** — single .exe (~42 KB), no installer needed
- **No runtime install required** — runs on any Windows 10/11 (.NET Framework 4.8 is pre-installed)

## Download

Grab `Focusmute.exe` from the [Releases](../../releases) page.

## Build from source

Requires [.NET SDK](https://dotnet.microsoft.com/download).

```
dotnet build Focusmute.csproj -c Release
```

Output: `bin\Release\net48\Focusmute.exe`

## License

[PolyForm Noncommercial 1.0.0](LICENSE.md) — free for personal use. For commercial licensing, contact the author.
