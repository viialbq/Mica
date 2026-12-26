# Mica

**English** · [Русский](README.ru.md)

A compact Windows mini player for Spotify. Keep the current track in view, switch songs, or add music to a playlist without covering your workspace.

[**Download Mica.exe**](https://github.com/viialbq/Mica/releases/latest/download/Mica.exe) · [Release notes](https://github.com/viialbq/Mica/releases/latest)

![Mica playing a demo track](assets/Mica.png)

## Get started

1. Run **Mica.exe** on Windows 10 version 1809 or later, or Windows 11, with .NET Framework 4.8 on x64.
2. Play music in a browser or desktop app. Mica follows the active Windows media session, which can change when another tab starts playing.
3. Drag the title to move the widget. Scroll over it or drag the bottom-right corner to resize from 80% to 250%. Open **•••** to pick a theme or toggle **Always on top**.

Playback controls use Windows directly. Available controls, artwork and timing depend on the active player. Clicking the cover opens Spotify.

![Five themes and window settings](assets/themes.png)

## Likes and playlists

The optional extension connects Mica to a specific [Spotify Web Player](https://open.spotify.com/) tab. Click the heart or **+** in the standalone widget, select a browser and click **Set up and open**. Mica extracts the files, registers a native messaging host for your Windows account and copies the path to the clipboard.

If the browser does not open the settings page, enter its address manually.

| Browser | Address | How to load the extension |
| --- | --- | --- |
| Firefox 140+ | `about:debugging#/runtime/this-firefox` | Click **Load Temporary Add-on**, paste the path to manifest.json and press Enter. Repeat after restarting Firefox. |
| Chrome | `chrome://extensions` | Enable **Developer mode**, select **Load unpacked** and paste the folder path. |
| Edge | `edge://extensions` | Follow the Chrome steps. |
| Brave | `brave://extensions` | Follow the Chrome steps. |
| Chromium | `chrome://extensions` | Follow the Chrome steps. |

Open or refresh Spotify, sign in and allow access to open.spotify.com if prompted. Mica starts automatically when the page loads. Use the extension button to reopen the widget or select another Spotify tab.

Click a playlist row to add the current track. Search appears when there are more than five playlists. A music note stands in for missing artwork.

![Playlist picker with sample playlists](assets/playlist.png)

## Compatibility and troubleshooting

- Keep the Spotify tab open. Spotify handles playback and account restrictions, including skip limits.
- The extension uses Spotify’s website controls. The playlist picker shows entries available in the current menu. Website changes, language, ads or background tab throttling can affect it. English and Russian menus have the most coverage. Complete the action in Spotify if prompted.
- The heart uses the Liked Songs command or the available save control. Its color can also indicate a track saved to another playlist.
- This build is unsigned. Firefox requires [Mozilla signing](https://extensionworkshop.com/documentation/publish/signing-and-distribution-overview/) for regular persistent installation.
- If the toolbar shows **ERR** or you are updating Mica, close the widget, run the downloaded EXE and repeat setup. Reload the extension and refresh Spotify.

## Privacy and removal

Mica keeps preferences and optional browser integration files under `%LOCALAPPDATA%\MicaSpotify`. The extension runs on open.spotify.com and sends track details and playlist choices to the local widget via native messaging. The widget loads artwork from Spotify servers. It does not collect passwords, install a service or register itself to run at Windows startup.

To uninstall, close the widget and remove the extension from your browser. Run [uninstall.ps1](uninstall.ps1) to remove Mica’s known files and per-user native messaging registrations. Delete your downloaded EXE separately.

## Build and test

Use PowerShell on x64 Windows with .NET Framework 4.8 and system WinMetadata. The build uses the Windows C# compiler. No package installation is needed.

```powershell
.\build.ps1
.\dist\Mica.exe
```

The following checks require Node.js 22 or later and use simulated Spotify controls and local messaging pipes. They do not sign in or change a library.

```powershell
node tests/mock.js
node tests/bridge.js
node tests/test.js
node tests/test.js firefox
```

GitHub Actions builds the **Mica-Windows** artifact on Windows. To test with a real account, check track changes, progress and artwork, then confirm a like and a playlist addition in Spotify.

Mica is an independent project and is not affiliated with Spotify.
