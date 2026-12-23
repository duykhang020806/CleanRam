# Legacy Analysis Notes

This document summarizes the technical differences between the legacy utility and the current `CleanRAM` C# implementation.

## Legacy Behavior

- Wrapped an embedded x86 native executable (`EmptyStandbyList`-style) stored as Base64 and written to disk at runtime.
- Invoked `CMD.exe /c` to run `workingsets` on a timer.
- Re-launched itself with `runas` to request Administrator elevation.
- Did not validate exit codes, handle errors, or report memory changes.
- Blocked the UI thread with `WaitForExit()`.

## Current CleanRAM Design

- Replaces Base64 dropping and `CMD.exe` invocation with direct in-process P/Invoke calls.
- Calls `NtSetSystemInformation(SystemMemoryListInformation = 80, MemoryEmptyWorkingSets = 2)` directly.
- Manages `SeProfileSingleProcessPrivilege` explicitly and restores the previous token state after each call.
- Runs asynchronously on a worker thread with cancellation support before the native call begins.
- Uses a monotonic stopwatch scheduler immune to system clock changes.
- Logs results and before/after available RAM locally to `%LOCALAPPDATA%\CleanRam2026\activity.jsonl`.

## References

- [Microsoft: Working Set](https://learn.microsoft.com/en-us/windows/win32/memory/working-set)
- [Microsoft: Reference Sets](https://learn.microsoft.com/en-us/windows-hardware/test/wpt/wpa-reference-set)
- [phnt: ntexapi.h](https://github.com/winsiderss/systeminformer/blob/master/phnt/include/ntexapi.h)
- [Microsoft: .NET Support Policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
