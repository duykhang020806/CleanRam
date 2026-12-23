# CleanRAM

[![Release](https://img.shields.io/github/v/release/duykhang020806/CleanRam?style=flat-square)](https://github.com/duykhang020806/CleanRam/releases/latest)
[![Platform](https://img.shields.io/badge/platform-Windows%20x64-0078D4?style=flat-square)](https://github.com/duykhang020806/CleanRam/releases/latest)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?style=flat-square)](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

Lightweight Windows utility that trims system-wide working sets on a configurable countdown schedule, powered by direct Windows Native API calls.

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
| `CleanRAM-2.0.2-win-x64.exe` | ~116 MB | Standalone executable with bundled .NET runtime. |
| `CleanRAM-2.0.2-win-x64-compressed.exe` | ~52 MB | Standalone executable with official .NET single-file compression. May increase startup extraction overhead. |

Both builds contain the exact same `CleanRAM.exe` application and cleanup behavior. Verify downloads using `SHA256SUMS.txt` attached to the release.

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

# Build standalone package and run automated tests
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-modern.ps1 -Test

# Build compressed single-file package
powershell -NoProfile -ExecutionPolicy Bypass -File .\build-modern.ps1 -Package Compressed
```

Build outputs are placed in `artifacts/CleanRAM-2.0.2-win-x64/` and `artifacts/CleanRAM-2.0.2-win-x64-compressed/`.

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
