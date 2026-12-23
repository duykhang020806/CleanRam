# CleanRAM — Technical Notes

Version `2.0.2` provides a clean, direct C# implementation of system-wide working set cleanup with a compact countdown UI (`CleanRAM.exe`).

## Architecture

- **`MainForm.cs`** — WinForms UI with Hours / Min / Sec controls, **Start / Stop** toggle, monotonic countdown display, and result tooltips.
- **`ScheduledCleaner.cs`** — `Countdown` scheduler and asynchronous `ScheduledCleaner` worker preventing overlapping runs and honoring cancellation before the native call.
- **`SystemMemory.cs`** — `ISystemMemory` abstraction, `WindowsSystemMemory` backend, and `ProfilePrivilege` RAII wrapper for acquiring/restoring `SeProfileSingleProcessPrivilege`.
- **`Native.cs`** — P/Invoke declarations for `ntdll.dll`, `advapi32.dll`, `kernel32.dll`, and `psapi.dll`.
- **`Models.cs`** — Memory snapshots, formatting helpers, and rotating JSONL activity logger.

## Cleanup Mechanism

On each cycle, CleanRAM calls:

```text
NtSetSystemInformation(SystemMemoryListInformation = 80, MemoryEmptyWorkingSets = 2, 4 bytes)
```

- Direct in-process API call; no embedded executables and no CMD invocation.
- No hidden process filters, CPU/RAM thresholds, or per-process cooldowns.
- Validates both `AdjustTokenPrivileges` error state (including `ERROR_NOT_ALL_ASSIGNED`) and the returned `NTSTATUS`.
- Restores the previous privilege state immediately after the call completes or throws.

## Packaging

Two standalone self-contained single-file packages are built with `build-modern.ps1`:

| Package | File | Size |
|---|---|---:|
| Standalone | `CleanRAM-2.0.2-win-x64.exe` | ~116 MB |
| Compressed | `CleanRAM-2.0.2-win-x64-compressed.exe` | ~52 MB |

The compressed package uses .NET's official `EnableCompressionInSingleFile` and `IncludeNativeLibrariesForSelfExtract` MSBuild properties.

## References

- [Microsoft: Single-file deployment](https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview)
- [Microsoft: AdjustTokenPrivileges](https://learn.microsoft.com/en-us/windows/win32/api/securitybaseapi/nf-securitybaseapi-adjusttokenprivileges)
- [phnt: ntexapi.h](https://github.com/winsiderss/systeminformer/blob/master/phnt/include/ntexapi.h)
