# Recovering an unacknowledged playback-position write

Implemented 2026-11-03 after a live report that reading stopped mid-chunk with
`The Reader entity was changed by another operation.`

## Confirmed failure

Live performance diagnostics identify HTTP `save_position` failures with
`reader_revision_conflict` / 409. The source document still had content revision
and row version 1. Its position row had advanced from 0 to 1: the server committed
at 19:02:40.953853 UTC, just before the playback run acknowledged cancellation at
19:02:40.968534 UTC. The final Pause flush then conflicted at 19:02:41.020611 UTC.
Later same-document Play attempts retained the old position version and faulted
again after 5–10 seconds, stopping audio while buffered speech remained.

The important distinction is between committed state and an acknowledged HTTP
response. Cancelling a request does not roll back a write already committed by
the service. The old desktop assumed its cached position version was still valid
after cancellation. Repeating Play reused that cache. Streaming itself does not
write the saved position; the fault came from position persistence.

## Recovery rule

The playback coordinator retains the exact pending `SavePositionRequest` while
its outcome is uncertain: cancellation, unavailable transport, timeout or a 5xx
response. Successful replies clear it. Authoritative 4xx rejections do not create
an uncertain write. Normal successful playback gains no extra requests.

Before a later position flush or same-document Play, one fresh authorized GET
checks that pending outcome:

- If the saved row version is exactly `expected + 1` and every semantic field
  matches the submitted write, acknowledge that commit and adopt its row version.
  Matching includes the complete canonical cursor (document/block/ordinal/UTF-16
  offset/content revision/segment), voice profile, pipeline/rules versions and
  completion flag.
- If the version has not advanced (including absent position at expected 0), keep
  the original conditional-write version. A later ordinary save still uses CAS.
- A different payload or a version jump remains a conflict. Do not adopt foreign
  progress or overwrite it. A known uncertain conflict is rejected before new
  audio starts; the UI asks the user to reopen the article. Other authoritative
  position conflicts retain their type/status/request ID with clearer wording.

Readback never replaces the in-memory fully heard cursor and never advances into
queued/unheard audio. There is no automatic resend of the uncertain PUT and no
arbitrary 409 retry. A requested Pause/Stop flush remains its existing ordinary
write, now using an acknowledged version when that exact earlier commit was
found. Every new PUT retains `expected_row_version` and service-side source
revision/privacy checks. Explicit fresh positioning or detaching the document
clears the old uncertain intent.

An unchanged readback version cannot prove an older request will never commit
later. The next normal CAS is still the guard; an intervening change can produce
a conservative conflict. Recovery never bypasses that guard to force progress.

## Diagnostics and verification

Privacy-safe performance events add `position_write_confirmed`,
`position_write_not_committed` and `position_write_conflict`, with numeric
`expected_row_version` / `actual_row_version`. Operation failures distinguish
`read_position` from `save_position`. No source text, credentials or raw request
payload is logged; JSONL schema 2 remains additive/compatible.

The deterministic unit regression first failed on the old implementation: the
service fake committed a heard cursor, withheld its response until Pause
cancelled it, and the next flush reused version 0 instead of confirming version
1. Fifteen added cases cover that race, lost/500 responses, writes that did not
commit, all semantic field mismatches, version jumps, genuine 409 responses and
preservation of heard progress. Foreign writes are never retried or overwritten.

The compiled real HTTP/WebSocket smoke runs only against an isolated synthetic
Reader workspace. A handler lets Python genuinely commit the first PUT, then
holds its acknowledgement until cancellation. Pause performs one reconciliation
GET; ordinary PUT expectations are `[0, 1]`. Subsequent WebSocket playback
consumes 83,424 PCM bytes and completes with expected version 2, without 409.
A separate authenticated writer advances a different position to version 2;
real stale CAS returns 409, recovery reads once, sends no new PUT and preserves
the foreign position. Readback counters describe the Pause phase; normal disposal
can perform its separate existing interruption cleanup.

`scripts/check_desktop_reader.py --require-dotnet --skip-build` requires this
`position_recovery` evidence alongside existing HTTP/WS, independent request
budgets, source search, chapter navigation, preview-integrity, packaging and WPF
lifecycle probes. Full validation and deployment results are recorded in
`docs/codex/Documentation.md` and the dated implementation log.

This fix changes the desktop coordinator only. It adds no dependency, backend
change, schema migration, blind retry, rate-limit adjustment or live source
rewrite. PWA, U8 and audiobook tracks remain parked.
