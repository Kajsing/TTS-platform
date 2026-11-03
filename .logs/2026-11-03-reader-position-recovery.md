# Playback position commit acknowledged after cancellation

Starting main: `abf1d15`. Date: 2026-11-03.

## Report and live evidence

The user reported audio stopping before finishing its chunk with the bare footer
message `The Reader entity was changed by another operation.` They clarified it
happened after starting document playback. Read-only inspection mapped that exact
text to HTTP `reader_revision_conflict` / 409 and then identified `save_position`
in the live privacy-safe performance log.

Observed UTC sequence:

- 19:02:36.518046: first Play, `document_start` (initial saved position absent).
- 19:02:40.953853: service position row committed, row version 1, cursor 0:11.
- 19:02:40.968534: playback run cancelled during Pause.
- 19:02:41.020611: Pause position flush failed with 409.
- Later same-document Play attempts reused in-memory heard progress and stale
  cached position version, faulting at 19:04:36, 19:04:49 and 19:05:04 after about
  5–10 seconds. Fault handling stopped queued audio.

Read-only authenticated GETs confirmed source document row/content versions were
still 1, while its saved position was row version 1 from the first interrupted
save. No live article, position, config or credential was written by diagnostic
probes. No private article text or plaintext credentials are copied into this log.
Streaming itself does not save positions; the desktop HTTP writer does.

## Fix and safety boundary

`Playback.cs` now retains the exact position write when its HTTP outcome is
uncertain. Before the next flush or same-document replay it performs one fresh
readback. It acknowledges a hidden commit only when the complete submitted
payload matches and saved version is exactly expected+1. Unchanged version keeps
the original CAS. Different payload or a version jump remains a real conflict.
Fresh explicit positioning/detachment clears old pending intent.

No uncertain PUT is automatically resent. The usual terminal/periodic save
retains conditional row-version semantics. Readback never replaces the fully
heard cursor, nor advances into queued/unheard output. Genuine conflicting writes
are not silently adopted or overwritten. A known foreign conflict is rejected
before a new stream opens. Error wording now identifies saved listening position
and asks for reopen; error type/status/request ID remain.

An unchanged readback version is not proof a delayed request can never commit
later: the next CAS is the guard and can conservatively reject an intervening
commit. We preserve that uncertainty rather than forcing a retry.

Performance events add numeric expected/actual row versions and distinguish
position-read reconciliation from writes. No source/secret/request payload is
logged. No server contract, backend, dependency, schema or rate-budget change.

## Work split and changed files

- Root: `Playback.cs`, live diagnosis, docs, validation and desktop deployment.
- Regression agent: `PlaybackTests.cs`, dedicated strict-CAS fake + 15 cases.
- HTTP/WS acceptance agent: new `PositionRecoverySmoke.cs`, smoke dispatcher
  in `Program.cs` and required isolated helper in `check_desktop_reader.py`.
- Docs: `reader_position_recovery.md`, current status and this implementation log.

## Validation and failure history

- Deterministic pre-fix regression failed: first PUT committed heard cursor3,
  response waited until run cancellation, Pause used stale version0; expected
  position-read count2, actual1. The full new set initially had14 FAIL /1 PASS
  against old production code; the existing genuine-conflict case already passed.
- After implementation, nine negative tests initially expected foreign conflicts
  after new audio started. The new pre-Play reconciliation rejected them earlier.
  Assertions were strengthened to require typed409 before the second stream,
  no new PUT, unchanged foreign row and unchanged heard cursor.
- Final 15 new cases cover commit/cancel, lost/500 replies, uncommitted attempts,
  all semantic field mismatches, version jumps and authoritative409. Full
  Application tests: **277 PASS**. Independent implementation review found no
  concrete safety issue; conservative late-commit behavior is documented above.
- Full `py -3 -m pytest -q`: **1,062 PASS /3 optional skips**, 145.31s. Two existing
  websockets legacy deprecation warnings remain; no Python behavior changed.
- Full Release solution: **494 PASS** (277 Application,113 Client,104 Windows).
  Build: zero warnings/errors. Scoped .NET whitespace verification: PASS.
- Full Ruff: PASS. Shared payload checker: **21 PASS**. Security defaults: PASS.
- Compiled isolated real HTTP/WS regression: PASS. Python genuinely commits
  position200; handler withholds only its response until Pause cancels. Exactly
  one Pause readback; normal expected PUT versions `[0,1]`; subsequent stream
  consumes83,424 PCM bytes, completes and writes expected2, no409.
- Negative real HTTP case: independent writer advances to version2 at a different
  source block. Stale actual CAS gets409; recovery reads once, issues no new PUT
  (coordinator attempts remain `[0]`), and preserves foreign state. Readback
  counters describe Pause; normal disposal can do separate existing cleanup.
- First full desktop checker failed during publish because the live old Reader
  held its Application DLL open (`MSB3021`). All tests before packaging had
  completed. Failure evidence retained at
  `logs/position-recovery-20261103/check-desktop-reader-file-lock.stderr.log`.
  This was an environment file lock, not a failed behavioral assertion.

Windows uses `py -3` instead of the Store alias and the local .NET10 SDK at
`%LOCALAPPDATA%\TTSPlatform\dotnet\dotnet.exe` instead of PATH SDK8.

## Desktop deployment boundary

The user asked whether the machine was needed during ongoing work; told them
background tests can continue while they use it, and only Reader will reopen.
Computer-use skill inspected the exact running Reader: faulted with the reported
message. Service activity showed zero requests/streams/leases/jobs/exports.
Normal Alt+F4 closed Reader with no unsaved dialog. After observing no remaining
Reader windows, verified the original executable path/start time/PID11740 and
stopped only its idle tray host to release DLL locks. The Python service was
not stopped/restarted. No direct Windows UI automation helper was substituted.

Normal Reader close performs its existing position flush; the stale old binary
can reject that flush with409. The repair does not invent a successful old write
or manually overwrite live progress. Reopened Reader uses the durable saved
position and the corrected coordinator for future interrupted saves.

After releasing the old DLL lock, the full desktop checker passed. Its required
`position_recovery` summary confirms all six positive/negative flags, one Pause
readback per scenario, strict expected versions `[0,1]` versus `[0]`, and 83,424
resumed PCM bytes. Existing HTTP/WS budgets, paged search/chapters, schema-13
preview integrity, portable packaging and WPF folder/lifecycle also pass. Optional
production audible/global clipboard/hotkey tests remain skipped.

Published the exact root-shortcut self-contained win-x64 runtime. Published and
tested Application DLL hashes match:
`52E6AD2645EC13CEBE7BD52786E9641FA7912EA2A845FBCD3DAE548E240A31FB`.
No extra UI smoke was run against the shortcut after packaging because the user
was using the machine; the full packaged WPF test had already passed.

Attempted to reopen the existing Reader through computer-use after publication.
The tool reported a physical Escape interruption. Stopped all UI automation;
did not use a shell or another input mechanism to bypass that stop. Read-only
process inventory from the same call shows Reader absent and service processes
27164/22992 unchanged. The owner was told Reader is installed but must be opened
through the normal shortcut. This relaunch/live audible verification remains
unperformed, and no success is inferred from silent isolated PCM acceptance.

Preserve local `models/MANIFEST.json`, SHA256
`C0556F885B9AE3D881DDCB8A131B852263DCFC1045872F50F451CDAEC0C95DE8`.
No networking/PWA/U8/audiobook activation or new product direction.
