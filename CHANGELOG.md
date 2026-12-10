# Changelog

## [1.2.1] - 2026-12-10

### Fixed
- No rich presence in builds with managed code stripping (seen with Unity 6.7, stripping level
  High): the linker removed the DiscordRPC members that Newtonsoft.Json only reaches through
  reflection, so the handshake was sent as `{}` and Discord's replies could not be read.
  `Runtime/Link.xml` could not prevent it, because Unity ignores the link.xml files of packages.
  The new `DiscordRpcLinkerProcessor` (`IUnityLinkerProcessor`, Unity 2019.3+) hands the linker
  a link.xml that keeps the whole DiscordRPC assembly.

## [1.2.0] - 2026-12-10 - Garden's Lies fork

Same public API as 1.1.1: existing scenes, prefabs and scripts keep working.

### Fixed
- Endless reconnection loop and log spam while Discord is closed (Lachee/discord-rpc-unity#17).
  - The native `isConnected` returns a C++ `bool` (1 byte) but was marshalled as a 4-byte `BOOL`.
    On Windows, MSVC clears only `AL` to return `false` while `EAX` still holds
    `INVALID_HANDLE_VALUE`: a closed pipe looked connected. It is now marshalled as `I1`.
  - Pipe exceptions no longer escape `UnityNamedPipe`: they skipped the reconnection delay of the
    IPC thread. A broken pipe is closed and reported as a failed read or write.
  - Consecutive identical IPC messages are collapsed (`RepeatFilterLogger`), and the `[DRP]`
    messages of `DiscordManager` follow `logLevel`.
  - `NamedPipeClientStream` no longer writes to the console on each connection attempt.
  - Events are pumped in `Update` instead of `FixedUpdate`: they keep flowing while
    `Time.timeScale` is 0, instead of piling up until the client drops some.
- Build error "An asset is marked with HideFlags.DontSave but is included in the build"
  (Lachee/discord-rpc-unity#13): the icons moved from `Resources` to `Editor/Icons`, GUIDs kept.
- Frames received in the same read, or split across two reads, are no longer lost.
- The presence is sent again when Discord restarts while the game runs.
- `NamedPipeWriteException` described a read error.
- `SetPresence(null)`, and presences created in code with null buttons, assets, party or
  timestamps, threw a `NullReferenceException`.
- A duplicate `DiscordManager` no longer creates a second client before being destroyed.
- The finalizer of `NamedPipeClientStream` no longer calls the native library after a failed
  construction (missing library).
- `UnityWebRequest.result` is used from Unity 2020.2, where it appeared (was 2020.1).
- Obsolete API warnings on Unity 2023.1+ (`FindObjectOfType`) and from the legacy
  .NET 2.0 Subset check.

### Changed
- DiscordRPC 1.2.1 → 1.6.2 (official netstandard2.0 build). 1.6.2 rather than 1.6.1: 1.6.1
  throws a `NullReferenceException` in `Assets.Merge` on presence updates with a single image.
  DiscordRPC changes visible through `DiscordManager.client`:
  - `Assets.SmallImageID` and `LargeImageID` are strings (snowflake or `mp:external/...`);
  - `ErrorCode.UnkownError` is renamed `UnknownError`; `ConnectedPipe` is obsolete;
  - new: `ActivityType`, `StatusDisplayType`, state and details URLs, avatar decorations.
- Pipes are looked up like DiscordRPC's `PipeLocation` (upstream v2.0.0): every temporary
  directory, and the Flatpak and Snap installs on Linux.
- Without `logFile`, builds log to the Unity log (Player.log), as the tooltip said.
- A missing or incompatible native library is reported once, then the connection attempts stop.

### Added
- EditMode tests (`com.lachee.discordrpc.tests`): list the package in `testables` to run them.
