# Scout for WinGet

**WinGet Scout** brings Windows package management into your terminal. Search for software, inspect package details, install and upgrade packages, manage pins, and review what happened after each run. It uses the WinGet COM API when available and falls back to the `winget` command-line tool.

[![CI](https://github.com/harder/wingetscout/actions/workflows/ci.yml/badge.svg)](https://github.com/harder/wingetscout/actions/workflows/ci.yml)
[![Windows](https://img.shields.io/badge/Windows-x64%20%7C%20arm64-65546A?style=flat)](https://www.microsoft.com/windows)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow?style=flat)](LICENSE)

[Website](https://wingetscout.com/) · [Documentation](https://wingetscout.com/docs.html) · [Releases](https://github.com/harder/wingetscout/releases) · [Privacy](PRIVACY.md)

[Guides](https://github.com/harder/wingetscout/blob/main/docs/index.md) · [Usage](https://github.com/harder/wingetscout/blob/main/docs/usage.md) · [Architecture](https://github.com/harder/wingetscout/blob/main/docs/architecture.md)

## Install

**Install Scout for WinGet** from the [WinGet community repository](https://github.com/microsoft/winget-pkgs/pull/451328). Run this in PowerShell or Windows Terminal:

```powershell
winget install Harder.WinGetScout
```

Open a **new terminal** and run `wingetscout`. WinGet selects the x64 or ARM64 build, keeps the COM companion files together, and adds the command to your user `PATH`. No separate .NET runtime is required.

To update Scout, run `winget upgrade Harder.WinGetScout`. If WinGet cannot find the package, run `winget source update --name winget` and retry. New versions appear on [GitHub Releases](https://github.com/harder/wingetscout/releases/latest) as soon as they ship and in WinGet after the catalog update is accepted.

Scout requires a [Windows 10 or 11 version supported by .NET 11](https://learn.microsoft.com/dotnet/core/install/windows#supported-versions) and [WinGet](https://learn.microsoft.com/windows/package-manager/winget/), included with current App Installer. Run `winget --version` to check your setup. If the command is missing, install or update App Installer. The native x64 builds require an x86-64-v2 CPU (.NET 11 raises the x64 baseline); the ARM64 minimum is unchanged ([hardware requirements](https://learn.microsoft.com/dotnet/core/compatibility/jit/11/minimum-hardware-requirements)). Windows Terminal is recommended for the best display.

### Manual downloads

The [portable ZIP](https://github.com/harder/wingetscout/releases/latest) includes the WinGet COM companion files.

1. Choose the ZIP for your Windows PC:

   | PC | Download |
   | --- | --- |
   | Intel or AMD (x64) | `wingetscout-<version>-win-x64.zip` |
   | ARM (arm64) | `wingetscout-<version>-win-arm64.zip` |

2. Extract the ZIP to a folder you can keep, such as `%LOCALAPPDATA%\Programs\WinGetScout`. Keep **all** extracted files together; the COM backend needs the DLLs beside `wingetscout.exe`.
3. Open that folder in Windows Terminal or PowerShell and run:

   ```powershell
   .\wingetscout.exe
   ```

If you enable scheduled update checks with a manually extracted copy, keep the folder at the same path so the task can find Scout.

- **Single executable:** `wingetscout-x64.exe` or `wingetscout-arm64.exe` is the smallest portable option. It runs through the `winget` CLI because the COM companion files are not included. Run the downloaded filename directly, for example `.\wingetscout-x64.exe`.
- **MSIX:** This is not a release download yet. See the [signing plan](https://github.com/harder/wingetscout/blob/main/docs/signing-and-distribution.md) for the work needed before a signed package can be offered.

Portable downloads are currently unsigned. If Windows shows a SmartScreen warning, verify that the file came from this repository's release page and compare its SHA-256 hash with the release's `SHA256SUMS` file before choosing **More info → Run anyway**. You can also right-click the downloaded file, open **Properties**, and select **Unblock** when Windows offers it. See [code signing](https://github.com/harder/wingetscout/blob/main/docs/signing-and-distribution.md) for the current signing status.

## What you can do

**New in 1.2.0.** Press `F2` to select and copy visible text in your terminal. Scout also improves WinGet CLI compatibility on localized systems, validates COM package lookups, and ships on .NET 11 Native AOT. See the [1.2.0 release notes](https://github.com/harder/wingetscout/blob/main/docs/releases/1.2.0.md).

![Scout search results and package details in the Sage theme, using sample data](site/media/scout-sage-search.png)

[Watch search in action](site/media/scout-search-demo.gif) · [Watch the upgrades view](site/media/scout-upgrades-demo.gif) · [See all four themes](https://wingetscout.com/#themes).
These captures use Scout's safe `--mock` mode and show sample packages.

- **Search:** Find packages across available WinGet sources, inspect publisher, version, description, links, and other details, then install a package or choose a specific version.
- **Review an install plan:** Mark search results with `Space`, then press `i` or `B` to preview the whole selection, including hidden packages. Scout checks the installed inventory and marks entries it cannot resolve or install.
- **Manage installed packages:** Browse and filter your installed software, upgrade or uninstall it, and manage pins. With the COM backend, you can also verify or repair supported installs.
- **Handle upgrades together:** Mark upgrades with `Space`, press `u` or `U`, then approve **Upgrade (N)** in the review. A dedicated status row shows package position and backend progress. The list refreshes when the batch finishes; successful packages are deselected and unfinished ones stay marked.
- **Understand each run:** Open `L` for package timing, source, versions, options, exit codes, and diagnostic output. **Retry package** or **Retry unfinished (N)** rechecks the original requests and opens a fresh review before doing anything.
- **Find the right action:** Press `m` or `Shift+F10`, or right-click a row, for actions that match the tab, backend, and selection. Counts distinguish visible results, selected packages, and hidden selections.
- **Diagnose problems:** Press `D` for backend/version, COM fallback, and read-only source checks. Copy or save backend and per-package reports as text or JSON.
- **Keep useful context:** Save package sets for later and export visible lists to CSV.
- **Check for updates on a schedule:** Set a daily check and optionally receive a Windows notification when an unpinned upgrade changes or a check fails. Checks never install updates automatically.

The **Search**, **Installed**, and **Upgrades** tabs share a package list and detail panel. Use the arrow keys or `j`/`k` to move, `←`/`→` to switch tabs, and `?` for the complete in-app help.

| Key | Action |
| --- | --- |
| `/` | Search or filter the current list |
| `i` / `I` | Install highlighted or review marked packages in Search / choose a version |
| `u` / `x` | Upgrade highlighted or review marked packages in Upgrades / uninstall highlighted |
| `Space` / `a` | Select one / all visible packages |
| `B` | Review selected search results before installing |
| `U` | Review and upgrade selected packages |
| `g` | Save, load, or delete package sets in Search |
| `C` | Open update-check settings in Upgrades |
| `L` | View recent runs, package diagnostics, and retry options |
| `D` | Inspect backend/version, COM fallback, and read-only source checks |
| `m` / `Shift+F10` | Open actions for the highlighted package and current selection |
| `A` / `d` | Review advanced install options / download an installer only |
| `S` / `f` / `r` | Cycle sort order / cycle source / refresh |
| `e` | Export the visible list to CSV |
| `p` / `P` | Pin or unpin a package / cycle the pin filter |
| `Esc` | Cancel input or pending work; otherwise clear all marks, including hidden ones |
| `F2` | Toggle terminal text selection and Scout mouse controls |
| `t` / `?` / `q` | Choose a theme / open help / quit |
| `Ctrl+Q` | Quit from any field or dialog, including nested reviews |

The footer keeps status/progress on its own row above shortcuts. List headings show visible and total results in the current source/search, plus selections hidden by filtering or earlier searches. In compact windows, secondary columns give way to names and versions; the title keeps the active sort field and arrow visible. Selected plans include hidden selections and always open for review before execution. Enter or double-click on a plan row opens Details; use the explicit **Install (N)** or **Upgrade (N)** button to approve it. The action menu also offers a highlighted-package action when you want to act on just one row.

See the [usage guide](https://github.com/harder/wingetscout/blob/main/docs/usage.md) for the full workflow and shortcut reference.

Diagnostic views can copy their text or save a text/JSON report to a chosen file.
Advanced install options explain defaults and overrides, then show requested
settings and the selected installer before the final confirmation.

## Scheduled update checks and local data

In **Upgrades**, press `C` to run a check now or schedule one at a daily local time. A schedule creates a current-user Windows Task Scheduler task. The first successful check establishes a baseline; later checks can notify you about new or changed unpinned upgrades, or a failed check. Disable the schedule from the same dialog to remove the task. Windows notification settings still control whether toasts appear.

Scout stores package sets, recent run results, check results, and schedule settings under `%LOCALAPPDATA%\WinGetScout`. These are local files. The `L` view shows the 20 most recent operation runs, with per-package timing, source, versions, install options, and bounded diagnostic output. Failed or cancelled installs, upgrades, downloads, uninstalls, and repairs can be retried after fresh checks and an explicit review. Older history remains readable; entries without a recorded request cannot be retried. Mock sessions keep their data in the `Mock` subfolder and support manual checks only; daily scheduling is disabled. A scheduled check reads package state; it does not install or upgrade anything.

## Backends and capabilities

The WinGet package and the complete portable ZIP use the structured **WinGet COM API** by default. If COM cannot activate, Scout falls back to the `winget` CLI and reports the active backend in its header. The standalone `.exe` download uses the CLI backend because it does not include the COM files. Pin operations use the CLI in either case.

COM enables richer package details, installer previews and version lists, live progress, and supported verify or repair operations. Search, install, upgrade, uninstall, pinning, saved sets, run history, and scheduled checks remain available through the CLI backend; some detail fields and actions depend on what that backend exposes.

Native ARM64 COM installs have an unresolved limitation. Explicit architecture overrides are checked against read-only installer previews, but a preview does not validate an actual install. See [known COM limitations](https://github.com/harder/wingetscout/blob/main/docs/architecture.md#known-com-limitations) before relying on those paths.

The portable Native AOT build activates WinGet COM through a registration-free manifest and the in-process engine DLLs shipped in the ZIP. An unpackaged AOT executable cannot activate the in-box out-of-process server on its own. The optional `WingetComMode=Identity` build instead uses MSIX package identity and ships `Microsoft.Management.Deployment.winmd` to reach that server. The standalone EXE has neither set of COM prerequisites and uses the CLI backend.

## Inspiration and credits

[Scott Hanselman's **WinGet-TUI**](https://github.com/shanselman/winget-tui), built with Rust and Ratatui, inspired this project and served as an awesome example of how to design a Terminal UI for WinGet. WinGet Scout began as an exploration of implementing the same experience using C# Native AOT and [Terminal.Gui](https://github.com/tui-cs/Terminal.Gui) to research the capabilities of those technologies. It resulted in multiple improvements to the Terminal.Gui library based on testing and benchmarks, and proved that Terminal.Gui was as capable as Ratui in building robust Terminal UI's. 

I then realized that being .NET-based, this app could leverage the WinGet COM interface to make a WinGet-based TUI even smoother than just relying on wrapping the winget CLI alone. WinGet Scout transitioned from a proof-of-concept into an independent package manager tool with its own workflows, design, and release builds. No source code was copied from the inspiration project.

Scout for WinGet is [MIT licensed](LICENSE). WinGet is maintained by [Microsoft](https://github.com/microsoft/winget-cli); Terminal.Gui is maintained by its [contributors](https://github.com/tui-cs/Terminal.Gui).

## Development

Development requires the .NET 11 SDK version pinned in [`global.json`](https://github.com/harder/wingetscout/blob/main/global.json). The application targets both `net11.0` (cross-platform UI and CLI/mock backends) and `net11.0-windows10.0.26100.0` (Windows COM backend). A Windows Native AOT publish requires Windows and Visual Studio C++ build tools.

### Build from source

Clone the repository, then publish for your Windows architecture:

```powershell
git clone https://github.com/harder/wingetscout.git
cd wingetscout

# Intel or AMD
dotnet publish WinGetScout.csproj -c Release -f net11.0-windows10.0.26100.0 -r win-x64
.\bin\Release\net11.0-windows10.0.26100.0\win-x64\publish\wingetscout.exe

# Or, on Windows ARM
dotnet publish WinGetScout.csproj -c Release -f net11.0-windows10.0.26100.0 -r win-arm64
.\bin\Release\net11.0-windows10.0.26100.0\win-arm64\publish\wingetscout.exe
```

Keep the complete `publish` folder for COM support. For UI work on Windows, Linux, or macOS, run `dotnet run -f net11.0 -- --mock` to use sample packages without changing the machine's package state. On Windows, `dotnet run -f net11.0-windows10.0.26100.0 -r win-x64` (or `win-arm64`) exercises the COM-capable build.

To check COM activation on Windows, run `wingetscout.exe --comdiag` from the complete published folder. Use that diagnostic before relying on an interactive run; the app's header shows whether it activated COM or fell back to CLI. The identity build for local MSIX testing uses `dotnet publish WinGetScout.csproj -c Release -f net11.0-windows10.0.26100.0 -r win-x64 -p:WingetComMode=Identity` and requires package registration before COM activation.

Run the tests with:

```powershell
dotnet test --project tests/WinGetScout.Tests.csproj
```

The test project uses Microsoft.Testing.Platform, so pass it with `--project`. For contributor setup and code style, see [CONTRIBUTING.md](https://github.com/harder/wingetscout/blob/main/CONTRIBUTING.md). For the code paths and release build, see [architecture](https://github.com/harder/wingetscout/blob/main/docs/architecture.md) and [signing and distribution](https://github.com/harder/wingetscout/blob/main/docs/signing-and-distribution.md).
