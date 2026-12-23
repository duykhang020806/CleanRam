<p align="center">
  <img src="docs/banner.png" alt="CleanRAM Before and After" width="100%">
</p>

<h1 align="center">CleanRAM</h1>

<p align="center">
  <a href="https://github.com/duykhang020806/CleanRam/releases/latest"><img src="https://img.shields.io/github/v/release/duykhang020806/CleanRam?style=flat-square" alt="Release"></a>
  <a href="https://github.com/duykhang020806/CleanRam/releases/latest"><img src="https://img.shields.io/badge/platform-Windows%20x64-0078D4?style=flat-square" alt="Platform"></a>
  <a href="https://dotnet.microsoft.com/en-us/download/dotnet/10.0"><img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square" alt=".NET 10"></a>
</p>

<p align="center">
  Lightweight Windows utility that trims system-wide working sets on a configurable countdown schedule, powered by direct Windows Native API calls.
</p>

## Features

- **System-wide working set cleanup** — calls `NtSetSystemInformation` directly with `SystemMemoryListInformation (80)` and `MemoryEmptyWorkingSets (2)`.
- **Minimalist interface** — compact Hours / Min / Sec controls, **Start / Stop** button, and live countdown timer.
- **No external dependencies or child processes** — no CMD wrappers, no embedded executables, and no background services.
- **Privilege safe** — enables `SeProfileSingleProcessPrivilege` only for the API call and restores the previous token state immediately afterward.
- **Responsive worker execution** — cleanup runs asynchronously without freezing the UI or overlapping cycles; supports cancellation before the native call begins.
- **Accurate scheduling** — monotonic timer immune to system clock changes, supporting intervals from 5 seconds up to 100 hours.
- **Local activity log** — records API status and available memory before/after each run in `%LOCALAPPDATA%\CleanRam2026\activity.jsonl` (auto-rotates at 1 MB).
- **100% offline** — no telemetry, no network calls, and no startup persistence.

## Download

Download the latest release from [GitHub Releases](https://github.com/duykhang020806/CleanRam/releases/latest).

| File | Size | Description |
|---|---:|---|
| `CleanRam-win-x64.exe` | ~52 MB | Standalone Windows x64 executable with bundled .NET runtime (official single-file compression). |

## Usage

1. Launch `CleanRAM.exe` and accept the Windows **Administrator** (UAC) prompt.
2. Set the desired **Hours**, **Min**, and **Sec** (minimum interval: 5 seconds).
3. Click **Start**. At the end of each countdown, CleanRAM trims system-wide working sets and begins the next cycle automatically.
4. Hover over the status label to view the last cleanup result and memory delta.
5. Click **Stop** to halt the schedule.

Your chosen interval is automatically saved between sessions.

## How It Works

CleanRAM acquires `SeProfileSingleProcessPrivilege` on the current process token, invokes:

```text
NtSetSystemInformation(SystemMemoryListInformation = 80, MemoryEmptyWorkingSets = 2)
```

and then restores the original token privilege state. Errors and `NTSTATUS` return codes are validated directly so failed runs are always reported accurately.

## Build from Source

### Prerequisites

- Windows x64
- Git & PowerShell
- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

### Build Commands

```powershell
git clone https://github.com/duykhang020806/CleanRam.git
cd CleanRam

# Run automated tests and build CleanRam-win-x64.exe
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-modern.ps1 -Test
```

The built executable is placed in `artifacts/CleanRam-win-x64/CleanRam-win-x64.exe`.

## Tests

```powershell
dotnet run --project tests/CleanRam2026.Tests -c Release
```

Automated tests cover countdown timing, scheduling cycles, privilege restoration, `NTSTATUS` error handling, cancellation prior to native calls, and memory counter reporting.

To run the optional elevated integration test against a live workload process:

```powershell
dotnet run --project tests/CleanRam2026.Tests -c Release -- --system-integration
```

## Local Data

Stored under `%LOCALAPPDATA%\CleanRam2026\`:

- `Time.txt` — saved countdown interval (`hours-minutes-seconds`).
- `activity.jsonl` — cleanup history with timestamps, status codes, and before/after available memory (rotated at 1 MB).

## Documentation

- [Technical Notes](src/CleanRam2026/README.md)
- [Asset Notice](NOTICE.md)
