# Plan

This file is the source of truth for execution order.

## Global Rules

- Follow milestones in order unless `Documentation.md` records a deliberate reason to reorder them.
- Keep each loop scoped to one milestone or one clearly bounded slice of a milestone.
- Run the listed validation after every milestone.
- Stop-and-fix rule: if validation fails, fix it before moving on.
- Do not treat partial progress inside a milestone as completion.

## Reader Agent M2: source and isolated acceptance complete (2026-11-01)

The owner selected the five MCP improvements reviewed in chat as today's goal.
All five stages are implemented and validated. The owner subsequently authorized
service restart/MCP reconnect; runtime activation passed on 2026-11-01 without
closing Reader or changing live article content. See the activation entry in
`Documentation.md`.
Completed [Reader Agent M2](../reader_agent_m2_plan.md): actionable busy
responses; retry-safe creation and whole-chapter part preview/delivery (900,000
characters by default); cross-part story status and duplicate protection;
revision-pinned chapter text/search; isolated integration acceptance and publish.
M1 and the implemented playback/background/agent budget isolation remain complete.
Existing library content, live service state and unrelated parked tracks are
outside this goal. The remaining large-document import-limit/metadata items below
are inputs to this MCP slice, not claims of completion or activation of a broad
desktop import redesign.

## Completed follow-up: append measurement and desktop import preview (2026-11-01)

The owner selected all three recommendations: measure append scaling with
synthetic isolated data, reconcile stale plan status, and add desktop single/batch
whole-chapter part preview. Reader downtime is allowed for validated deployment.
Implemented [desktop import parts](../reader_desktop_import_parts.md) with explicit
heading-level boundaries and the shared default 900,000-character policy. Preserve
exact source, per-file atomic commit, privacy and truthful cancellation outcomes.
Measurements and source-size/history controls are recorded in
[append benchmark](../reader_append_benchmark.md). Single/batch Windows preview,
atomic import and exact readback passed; the root-shortcut runtime and service
were updated and verified. No append optimization or broad redesign was selected.

## Architecture Notes That Prevent Oscillation

- Keep API schemas stable and backend-agnostic.
- Keep chunk planning in the domain layer, orchestration in the application layer, and backend/model/runtime work in infrastructure.
- Keep browser-specific behavior inside `apps/chrome_extension/` except for the existing localhost auth/origin accommodations already documented in the repo.
- Prefer truthful readiness, startup, and cancellation semantics over optimistic but misleading behavior.

## Milestone 1: Improve Chunk-Plan Heuristics

Acceptance criteria:

- `ChunkPlanner` improves beyond simple sentence grouping and simple pause hints.
- Heuristics stay deterministic and live in the domain layer.
- Sync, job, and streaming flows continue to share the same chunk-planning entry point.
- Tests cover the new chunk boundaries and expected metadata.

Validation commands:

```bash
python3 -m pytest -q packages/tts_core/tests/test_text.py apps/tts_service/tests/test_api.py apps/tts_service/tests/test_streaming.py
python3 -m pytest -q
python3 -m ruff check .
```

## Milestone 2: Tighten Streaming Toward Incremental Backend Generation

Acceptance criteria:

- Streaming no longer depends only on "synthesize an entire planned chunk, then slice PCM frames" unless that limitation is explicitly preserved and logged as unfinished work.
- The WebSocket event contract remains stable unless a contract bug requires a documented change.
- Streaming tests cover startup, chunk delivery, completion, and the real-backend path.
- Benchmarking and smoke testing still work on the public contract.

Validation commands:

```bash
python3 -m pytest -q packages/tts_core/tests/test_sherpa_onnx_backend.py apps/tts_service/tests/test_streaming.py apps/tts_service/tests/test_api.py
python3 -m pytest -q
python3 -m ruff check .
```

With the service running and a valid token available:

```bash
python3 scripts/benchmark.py --mode stream --token "$TTS_PLATFORM_TOKEN"
tts stream "Hello world" --out stream.wav --token "$TTS_PLATFORM_TOKEN"
```

## Milestone 3: Tighten Cancellation Semantics

Acceptance criteria:

- Queued-job, running-job, and active-stream cancellation behavior is explicit in code and docs.
- Terminal states stay consistent even when hard interruption is only best-effort.
- Tests cover the supported cancellation guarantees and limitations.
- Health, logging, or observability stay truthful about cancellation outcomes.

Validation commands:

```bash
python3 -m pytest -q apps/tts_service/tests/test_api.py apps/tts_service/tests/test_streaming.py apps/tts_service/tests/test_observability.py
python3 -m pytest -q
python3 -m ruff check .
```

With the service running and a valid token available:

```bash
python3 scripts/benchmark.py --mode job --token "$TTS_PLATFORM_TOKEN"
```

## Milestone 4: Document Backend Setup And Manifest Conventions

Acceptance criteria:

- Human-readable docs explain model asset layout, manifest conventions, backend modes, readiness behavior, and current limitations.
- Documentation matches actual repo behavior and config names.
- Public contracts and security assumptions remain explicit.
- Documentation changes do not silently redefine behavior that code and tests do not support.

Validation commands:

```bash
python3 -m pytest -q
python3 -m ruff check .
```

Optional smoke commands after starting the service:

```bash
python3 scripts/dev_run.py
tts health
tts list-voices
```

## Milestone 5: Phase 7 Closeout

Acceptance criteria:

- All remaining open Phase 7 items are complete or explicitly listed as unfinished in `Documentation.md`.
- `Prompt.md` done-when criteria are checked against the current repo state.
- `Documentation.md` is updated with final status, remaining follow-ups, and a clean resume point.
- Status and workflow docs no longer point Codex at stale execution-order information.

Validation commands:

```bash
python3 -m pytest -q
python3 -m ruff check .
python3 scripts/check_extension.py
```

With the service running and a valid token available:

```bash
tts health
tts list-voices
python3 scripts/benchmark.py --mode http --token "$TTS_PLATFORM_TOKEN"
python3 scripts/benchmark.py --mode stream --token "$TTS_PLATFORM_TOKEN"
python3 scripts/benchmark.py --mode job --token "$TTS_PLATFORM_TOKEN"
```

## Post-Phase 7: V1 Reader Track

After Phase 7 closeout, continue toward the active v1 product goal in this
order unless `Documentation.md` records a deliberate reorder:

1. Long-document reading orchestration for thousands-of-words inputs.
2. Model-management UX and hardening: catalog clarity, progress output,
   checksum defaults, install/activate/remove safety, and first-run guidance.
3. Service packaging/install and Windows-friendly first-run flow.
4. Chrome extension onboarding and installability.
5. Release hardening: docs, security defaults, smoke tests, and remaining test
   coverage gaps.

The project is now in v1 finish mode. Prefer closeout, release validation,
install polish, and blocker removal over new feature tracks. The remaining
implementation work should converge on a usable v1 rather than expanding the
product surface.

For Windows autostart, prefer a per-user Task Scheduler task as the v1 path.
Do not switch to a true Windows Service, NSSM, Startup folder, or another
service manager unless `Documentation.md` records a deliberate product
decision. The Task Scheduler slice should stay local-user scoped, removable,
status-checkable, and validated without requiring cloud services or paid
dependencies.

Before declaring v1 done, run one final security-focused pass. Use Codex
Security workflows and subagents when they improve repository-wide or
cross-cutting coverage, but keep any resulting fixes small, validated, and
reviewable.

Keep browser-specific behavior inside `apps/chrome_extension/`, and keep the
service contract stable while adding any long-document orchestration.

The first long-document slices are now:

- separate `tts.max_chars_per_stream` limit for WebSocket playback;
- stream progress metadata plus `start_text_chunk_index` as a resume anchor.
- popup-side `Resume Page` action that re-extracts active-tab text and resumes
  from the latest reader progress.
- extension-side page-capture metadata so long page reads report captured
  characters, extraction source, readable block count, and truncation at the
  configured page limit.
- extension-side page-structure metadata so captured long pages preserve short
  headings and report heading/body/list/quote counts without storing heading
  text.
- popup-side `Next Section` action that uses heading offsets and section
  indexes to re-extract active-tab text from a later captured section without
  storing heading text.
- popup-side `Previous Section` action that uses the same heading offsets and
  re-extracts active-tab text from an earlier captured section without storing
  heading text.
- truncated-page continuation metadata so `Next Section` can jump to the first
  known uncaptured section after the current capture limit without storing
  heading text or raw page text.

The first model-management UX slices now cover `model-install --activate`,
catalog-list summary/warning output, install progress metadata/status lines,
and checksum-required-by-default model installs with an explicit trusted-local
override.
The first Windows-friendly setup slice now adds `tts setup-local` for local
config/token bootstrap and manifest readiness reporting. The first service-run
slice now adds `tts serve` as the normal installed-CLI localhost run command.
The first packaging slice now adds PowerShell/CMD Windows launchers that run
setup fallback plus `tts serve` without choosing a permanent service manager.
The second packaging slice now adds `scripts/package_windows_bundle.py` for a
Windows-friendly local reader source bundle that includes launchers, docs,
config example, service/core source, extension source, and a validated extension
zip while excluding local token/model artifacts.
The first extension onboarding slice now adds a popup setup checklist and
validator coverage for its wiring. The first extension packaging slice now adds
`scripts/package_extension.py` for validated local zip builds. The first
release-hardening slice now rejects unsafe `security.allowed_origins` entries
at config load. The second release-hardening slice now adds
`scripts/release_check.py` as a repo-native local release gate. The third
release-hardening slice adds optional `--live-smoke` coverage for a running
local service. The fourth release-hardening slice redacts inline live-smoke
tokens in release-check summaries. The fifth release-hardening slice now keeps
HTTP request logs low-sensitivity by replacing unsafe client-provided request
ids and adding regression coverage for query string, token, and raw text
omission. The sixth release-hardening slice now adds
`scripts/check_security_defaults.py` and wires it into the release gate so the
example config and ignore policy keep localhost, auth, empty allow-list,
long-stream, local CPU backend, and local artifact defaults explicit. The
seventh release-hardening slice now lets live smoke checks use separate
page-scale WebSocket stream text, repeat it for long-reader coverage, assert a
minimum stream text-chunk count, and redact inline smoke text from release-check
summaries. The eighth release-hardening slice now removes `<all_urls>` from
extension `host_permissions` and expands `scripts/check_extension.py` with
manifest-policy and privacy/layering checks so service permissions stay
localhost-only while page access remains content-script based. The ninth
release-hardening slice now adds `docs/v1_readiness.md` and
`scripts/check_v1_readiness.py`, wiring readiness verification into the release
gate and Windows bundle so automated gates, manual gates, product choices, and
known not-yet-automated items stay explicit. The tenth release-hardening slice
now adds `scripts/check_windows_bundle_bootstrap.py`, wiring safe bundle
extraction and extracted-source `setup-local` into the release gate. The
eleventh release-hardening slice now adds
`scripts/check_local_service_bootstrap.py`, wiring isolated first-run service
startup plus public-contract smoke into the release gate. The twelfth
release-hardening slice now adds `scripts/check_model_management_flow.py`,
covering a generated local catalog/artifact install, activate, service smoke,
and remove flow. The thirteenth release-hardening slice now adds
`scripts/check_extension_onboarding.py`, covering popup setup controls,
extension-origin allow-list snippet compatibility, and service health/voice
discovery without requiring a full Chrome MV3 harness. The fourteenth
release-hardening slice now adds `scripts/check_windows_bundle_install.py`,
covering extracted-bundle temporary venv creation, package install, installed
`tts setup-local`, installed `tts serve`, and public-contract smoke. The
fifteenth release-hardening slice now adds
`scripts/check_extension_reader_flow.py`, covering long-page reader wiring plus
generated thousand-word WebSocket stream smoke. The sixteenth
release-hardening slice tightens extension stop/restart and popup reopen-state
recovery by persisting interrupted playback state when the offscreen document is
gone and extending the reader-flow gate to cover those signals. The seventeenth
release-hardening slice adds a setup-only Windows launcher path plus
`scripts/check_windows_launchers.py`, covering bundled PowerShell/CMD
first-run setup without choosing a permanent service manager. The eighteenth
model-management slice adds `tts model-check`, a read-only readiness diagnostic
for default or selected voices that reports manifest/backend asset readiness,
backend mode, `sherpa_onnx` availability, and concrete next steps before
operators expect real acoustic output. The nineteenth reader-flow slice adds
popup-side `Previous Section` navigation, reusing heading offsets and active-tab
re-extraction so long article navigation can move backward without storing raw
page text. The twentieth release-hardening slice extends
`scripts/check_windows_launchers.py` to start bundled PowerShell/CMD launchers
as foreground services on reserved loopback ports, run public-contract smoke,
and stop the process trees without choosing a permanent service manager.
The twenty-first packaging slice adds `scripts/windows/install_local.ps1` and
`.cmd` wrapper support for extracted bundles, bootstrapping `.venv`, local
package install, and `setup-local` without choosing a permanent service
manager or auto-start mechanism.
The twenty-second model-management hardening slice makes `artifact_sha256`
required by default for `model-install`, with `--allow-missing-checksum` as an
explicit trusted-local override.
The twenty-third reader-flow slice extends page-capture structure metadata with
a `nextSectionIndex` continuation marker for truncated captures, allowing
`Next Section` to re-extract from the first known uncaptured heading-backed
section without storing raw page text or heading text.
The twenty-fourth model-management slice resolves relative `artifact_url`
entries from remote HTTP catalogs against the catalog URL before download, so
the download/install path works consistently for local catalog files and remote
catalogs.
The twenty-fifth model-management slice stages downloaded or copied artifacts
in a temporary file and verifies/extracts from that file, avoiding a full
artifact-sized byte string in memory during install.
The twenty-sixth release-hardening slice extends
`scripts/check_model_management_flow.py` to serve the generated catalog and
relative artifact over loopback HTTP, proving the remote-catalog download path
inside the offline release gate.
The twenty-seventh reader-flow slice adds popup-side `Continue Page` for
truncated captures that do not expose a later heading-backed section. It uses a
non-textual `nextTextCharStart` offset and re-extracts active-tab text without
storing raw page text.
The twenty-eighth reader-flow slice adds automatic continuation after a
truncated page segment finishes normally, using the same `nextTextCharStart`
metadata and source tab without storing raw page text.
The twenty-ninth extension-installability slice adds a local `INSTALL.md`
handoff guide and manifest/action PNG icon assets to the Chrome extension
package, with validator, package, and Windows bundle bootstrap coverage.
The thirtieth release-hardening slice adds
`scripts/check_chrome_extension_smoke.py`, a skip-aware Chrome/Edge MV3 browser
smoke that loads the unpacked extension, starts an isolated local service,
opens a generated long article, verifies page capture, starts page playback,
observes playback state, and can be made strict with `--require-browser`.
The thirty-first extension-onboarding slice adds
`tts extension-allow-origin <chrome-extension-origin>`, making first-run
allow-list setup idempotent and config-validated instead of requiring manual
TOML edits.
The thirty-second extension-onboarding slice adds a popup-side copyable
allow-list command, so the extension can hand the operator the exact
`tts extension-allow-origin ...` command during first-run setup.
The thirty-third model-management UX slice makes `--catalog` optional for
`tts catalog-list` and `tts model-install`, defaulting both commands to
`models/catalog.json`, adds friendly missing-default-catalog guidance, and
extends the model-management smoke with default-catalog next-step evidence.
The thirty-fourth model-management UX slice makes `tts model-check`
default-catalog aware, reporting whether `models/catalog.json` exists and
omitting redundant `--catalog` guidance when the default catalog is available.
The thirty-fifth model-management slice adds a committed default English model
catalog entry for `vits-piper-en_US-lessac-medium`, supports official
sherpa-onnx tar archives in `model-install` with safe extraction checks, and
includes the default catalog in the Windows local reader bundle.
The thirty-sixth model-management UX slice makes `tts model-check` inspect the
default catalog contents and suggest a concrete installable catalog model when
the configured development stub is not real-backend ready, avoiding misleading
stub reinstall guidance.
The thirty-seventh first-run UX slice makes `tts setup-local` inspect the
default catalog too, returning catalog status in JSON and putting the concrete
default English `tts model-install vits-piper-en_US-lessac-medium --activate`
step first when the configured default voice is still a non-real development
stub.
The thirty-eighth release-hardening slice extends
`scripts/check_local_service_bootstrap.py` to seed the default catalog and fail
if first-run `setup-local` output does not put that concrete default model
install command first.
The thirty-ninth packaging UX slice updates the generated
`WINDOWS_BUNDLE_README.md` so the first-run model section installs
`vits-piper-en_US-lessac-medium` before re-checking readiness, matching the
catalog-aware `setup-local` next steps.
The fortieth release-hardening slice makes the Windows bundle bootstrap and
install checks fail if extracted/installed `setup-local` output does not expose
the default catalog and put the concrete default model install command first.
The forty-first release-hardening slice exposes the same
`catalog_single_installable_model` signal from Windows launcher setup-only
summaries, keeping all Windows first-run checks aligned.
The forty-second model-management UX slice adds `tts model-list`, a read-only
offline manifest/default-voice listing command, and wires it into the
model-management flow smoke.
The forty-third first-run UX slice exposes `sherpa_onnx` runtime status from
`tts setup-local` and `tts model-list`, adding `python -m pip install
sherpa-onnx` next-step guidance before real local playback.
The forty-fourth extension-onboarding slice surfaces backend readiness and
default-voice loading directly in the popup service snapshot and setup
checklist, with validator coverage for those first-run signals.
The forty-fifth release-hardening slice makes the extension onboarding smoke
explicitly assert and report `backend_ready` and `default_voice_loaded` from
the service snapshot.
The forty-sixth real-audio UX slice adds `scripts/demo_real_voice.py`, an
optional reproducible Lessac demo that seeds ignored `dist/real-demo`, installs
the default catalog model there, runs public-contract smoke, writes a WAV, and
stops its temporary service.
The forty-seventh runtime-readiness hardening slice makes `model-check`,
`model-list`, and `setup-local` report `numpy` availability too, because the
real async/stream callback path needs it even when short sync synthesis works.
The forty-eighth install-flow slice adds a `real` optional dependency extra for
`sherpa-onnx` and `numpy`, so real voice demos can use
`python -m pip install -e ".[real]"` instead of loose runtime package commands.
The forty-ninth reader-flow reliability slice makes page capture skip
`aria-hidden`, `hidden`, and `inert` DOM subtrees so long-page playback avoids
hidden UI noise without adding a full reader-mode extractor.
The fiftieth reader-flow reliability slice routes fallback plain-text capture
through the same skip/hidden subtree filters, so flat pages without enough
reader blocks still avoid hidden UI and chrome noise.
The fifty-first reader-flow reliability slice changes readable-root selection
from first matching candidate to best scored candidate, improving extraction on
pages with multiple article/main/content containers.
The fifty-second first-run UX slice makes runtime next-step guidance prefer the
committed `.[real]` optional dependency extra when both `sherpa-onnx` and
`numpy` are missing, while preserving targeted single-package guidance.
The fifty-third extension-flow hardening slice adds observed-browser-target
diagnostics when the optional Chrome/MV3 smoke cannot find the extension
service worker, making skipped browser evidence easier to triage.
The fifty-fourth release-hardening slice makes extension JavaScript syntax
validation configurable and strict-capable via `--node-executable`,
`TTS_PLATFORM_NODE`, and `--require-js-syntax`.
The fifty-fifth release-hardening slice propagates `--node-executable` and
`--require-js-syntax` through `scripts/release_check.py`, so full release gates
can require extension JavaScript syntax parsing without manual environment
setup.
The fifty-sixth extension-flow hardening slice makes the Chrome/MV3 smoke
discover the unpacked extension id from the temporary Chrome profile and execute
from the extension popup CDP context, avoiding a false dependency on eager MV3
service-worker startup before page playback is exercised.
The fifty-seventh Windows first-run UX slice adds
`scripts/windows/install_local.ps1 -InstallRealRuntime` plus
`scripts/check_windows_bundle_install.py --install-real-runtime`, keeping real
runtime dependency installation opt-in while making the extracted-bundle
bootstrap capable of installing `.[real]` in the same `.venv`.
The fifty-eighth Windows first-run hardening slice makes the extracted-bundle
installer install the package's base dependencies by default, adds
`-NoDependencies`/`--no-dependencies` only for already provisioned environments,
and reports `dependencies_installed` in the installer/check summaries.
The fifty-ninth model-management UX slice expands `tts catalog-list`
`model_summaries` with operator-facing install metadata: artifact URL and
download size, license/source/upstream links, tags, and capability flags, with
model-management smoke coverage proving those fields survive the catalog flow.
The sixtieth model-management hardening slice adds artifact metadata to
`tts model-install` JSON output, including actual loaded bytes, MiB size,
catalog-declared size, and a size-match signal, with model-management smoke
coverage proving those fields survive install.
The sixty-first model-management hardening slice moves existing model directory
refusal ahead of artifact load when `--overwrite` is not set, so rerunning
`tts model-install` does not download or copy a large artifact before failing.
The sixty-second extension-installability slice makes `TROUBLESHOOTING.md` an
explicit Chrome extension handoff asset: `check_extension.py` validates key
troubleshooting sections, `package_extension.py` reports it in the package
summary, and the Windows bundle propagates that metadata.
The sixty-third release-hardening slice propagates `--node-executable` and
`--require-js-syntax` into standalone extension and Windows bundle packaging,
so local package builds can require extension JavaScript syntax validation
without relying on a separate release-check invocation.
The sixty-fourth real-audio UX slice adds
`scripts/demo_real_voice.py --install-real-runtime`, an explicit opt-in path
that installs `.[real]` into the active Python environment before demo
setup/model checks, keeping the default offline gates download-free while
making real English voice reproduction closer to one command.
The sixty-fifth Windows first-run UX slice simplifies the generated Windows
bundle README's manual runtime setup by keeping
`python -m pip install -e ".[real]"` as the primary venv-local command and
moving targeted single-package installs back to CLI guidance for partial
runtime states.
The sixty-sixth real-audio release-hardening slice adds
`scripts/release_check.py --real-voice-demo`, an explicit opt-in gate that runs
`scripts/demo_real_voice.py` from the release-check flow and can pass through
`--install-real-runtime` without making the default offline release gate
download model/runtime artifacts.
The sixty-seventh extension-flow hardening slice adds release-check pass-through
flags for strict Chrome/MV3 browser smoke evidence: `--require-browser`,
`--browser-executable`, and `--headed`, while preserving skip-aware default
browser smoke behavior.
The sixty-eighth Windows bundle handoff slice adds
`scripts/check_local_reader_bundle.py`, a bundle-compatible local validation
orchestrator for service bootstrap, model management, extension onboarding,
reader flow, skip-aware Chrome/MV3 smoke, and optional real-voice evidence. The
generated `WINDOWS_BUNDLE_README.md` now points extracted-bundle operators at
that script and direct strict Chrome/MV3 smoke commands without implying the
repo-only release-check flow.
The sixty-ninth Windows bundle hardening slice adds
`scripts/check_windows_bundle_install.py --run-local-reader-check`, an opt-in
gate that runs the bundled local-reader validation with the installed `.venv`
Python after the extracted-bundle install path, installed `tts serve`, and
public-contract smoke have passed.
The seventieth Windows bundle hardening slice adds strict local-reader
pass-through flags to `scripts/check_windows_bundle_install.py`, so the nested
bundle-compatible check can require Node-backed extension JavaScript syntax
validation and strict Chrome/MV3 browser evidence when a compatible local
environment is available. The same slice also lets no-`--bundle` install checks
pass `--node-executable` and `--require-js-syntax` into the temporary bundle
package build and inherit those settings for the nested local-reader check.
The seventy-first release-hardening slice adds
`scripts/release_check.py --windows-bundle-local-reader-check`, an opt-in
top-level release gate that runs the extracted Windows bundle install smoke and
then the bundled local-reader validation with the installed `.venv` Python.
The release gate forwards its strict Node/Chrome smoke flags into that nested
bundle check only when the opt-in gate is enabled.
The seventy-second reader-flow reliability slice adds same-tab guards for
manual page resume, continue, previous-section, and next-section actions, so
stored reader progress cannot be accidentally applied to a different active
tab. The guard uses the existing non-textual source tab id in session playback
state and does not persist page URLs or raw page text.
The seventy-third reader-flow UX slice exposes that same source-tab status from
background `get-state` responses and uses it in the popup to disable manual
page resume/continue/section actions while another tab is active. The popup now
shows a `Source Tab` playback-state line without storing page URLs or raw page
text.
The seventy-fourth reader-flow UX slice adds popup `Focus Page`, a source-tab
helper that focuses the original page tab from the stored non-textual tab id
when manual page actions are disabled by the source-tab guard. It does not
persist page URLs or raw page text.
The seventy-fifth extension security-hardening slice validates the saved
extension service `Base URL` at runtime before background fetch/WebSocket use,
allowing only HTTP localhost origins on `127.0.0.1` or `localhost` and
rejecting credentials, paths, query strings, fragments, and external hosts.
The seventy-sixth long-reader alignment slice exposes the service TTS text
limits from `/v1/health` and makes the Chrome extension clamp page capture to
the service stream limit plus its local per-segment safety cap before starting
page playback.
The seventy-seventh release-hardening slice strengthens the optional
Chrome/MV3 smoke by lowering its temporary service stream text limit below the
extension's configured page limit and asserting that `Speak Page` stores
page-capture metadata capped at that service limit.
The seventy-eighth reader-flow reliability slice makes the offscreen audio
scheduler respect `highWatermarkMs`, bounding how far ahead browser audio is
scheduled and topping up queued PCM chunks as scheduled sources finish.
The seventy-ninth Windows finish-mode slice adds a per-user Windows Task
Scheduler service/autostart flow for `tts serve`, with
`service-install --user`, status/start/stop/remove commands, local logging,
tests, docs, and release/readiness wiring.
The eightieth release-hardening slice runs a pre-final v1 security hardening
pass and fixes accepted findings across protected HTTP pre-body access
enforcement, WebSocket initial-message timeout, sanitized validation errors,
model archive extraction quotas, remote artifact DNS/private-network
validation, and Chrome extension resource exposure. The generated Codex
Security report records zero open findings for the current working tree at this
point in the project.
The next planned pass is a v1 completion audit against `docs/codex/Prompt.md`
and `docs/v1_readiness.md`. After any remaining blockers are fixed, run the
real final security-focused pass before calling v1 done.
The eighty-first finish-mode slice adds `docs/v1_completion_audit.md` and
`scripts/check_v1_completion.py`, mapping every `docs/codex/Prompt.md`
`Done When` criterion to concrete repo evidence. The audit reports eight
criteria ready for final validation and one pending criterion: the real final
security-focused pass. The next planned pass is that final security-focused
review; after accepted findings are fixed or recorded, update the completion
audit and run `scripts/check_v1_completion.py --require-complete` before
calling v1 done.
The eighty-second finish-mode slice runs that final security-focused pass,
records `docs/v1_final_security.md`, and closes five accepted candidates:
WebSocket start-frame resource bounding, remote model artifact checksum/peer
validation, model archive quota ordering, offscreen audio queue caps, and
content-script DOM traversal budgets. The final completion audit now reports
nine ready criteria and `can_mark_v1_complete: true`.

## Post-v1: Windows SAPI Bridge / TextAloud Integration

V1 is complete at the repo/test-contract level. Do not reopen v1 scope for this
track unless a regression is discovered. Treat SAPI work as an optional Windows
client integration that calls the existing localhost service.

Durable plan: `docs/sapi_bridge.md`.

Execution order:

1. Feasibility spike: create an isolated `apps/sapi_bridge/` skeleton, register
   one dummy SAPI 5 voice, and prove TextAloud can enumerate it.
2. Resolve bitness and registration: determine whether TextAloud 3.x needs x86
   COM/SAPI registration, x64 registration, or both.
3. Localhost integration: bridge SAPI `Speak` calls to synchronous `/v1/tts`
   using the existing local token and default voice.
4. Long-text behavior: add chunking, stop/abort handling, timeouts, and
   rate-limit-aware request boundaries.
5. Hardening: install/remove/check scripts, service-unavailable and bad-token
   paths, uninstall cleanup, and docs.

Acceptance criteria for the first slice:

- `check_sapi_voice.ps1` or equivalent reports the registered voice token.
- TextAloud lists the dummy voice.
- TextAloud can trigger `Speak` without crashing.
- Install/remove scripts are reversible.
- Docs record whether the working build is x86, x64, or both.

Constraints:

- Keep the bridge under `apps/sapi_bridge/` and Windows scripts under
  `scripts/windows/`.
- Do not redesign the HTTP/WebSocket API for the first SAPI slice.
- Prefer synchronous `/v1/tts` for the MVP; revisit streaming only after basic
  SAPI visibility and audio output work.
- Preserve localhost security defaults and token auth.
- Do not commit downloaded model assets, installed voice directories, local
  token files, or machine registry exports.

## Post-v1: Reader Workstation Track

The Reader Workstation is the active post-v1 product track. Preserve the
completed v1 service, Chrome reader, model-management, Windows setup, security,
release gates, and optional SAPI compatibility bridge as protected baselines.

Normative design, architecture decisions, detailed work items, acceptance
criteria, validations, release boundaries, and the 1.0 end-to-end scenario:
`design_doc/reader_workstation_design_v1.md`.

Execute these milestones in order. The status markers here control the next
Codex resume point; the design document controls each milestone's detailed
scope.

- [x] Reader Milestone 0: Activate the Reader Workstation track.
- [x] Reader Milestone 1: Reader domain and SQLite library.
- [x] Reader Milestone 2: Protected Reader API and shared contracts.
- [x] Reader Milestone 3: WPF desktop shell and onboarding.
- [x] Reader Milestone 4: Reader stream, PCM playback, highlighting, and resume.
- [x] Reader Milestone 5: Clipboard capture, document append, tray, and compact controller.
- [x] Reader Milestone 6: Structured import and virtualized reading.
- [x] Reader Milestone 7: Speech-rule engine and open rule interchange.
- [x] Reader Milestone 8: Library workflow, search, playlists, and WAV export.
- [x] Reader Milestone 9: Browser-to-library integration and prototype consolidation.
- [ ] Reader Milestone 10: PDF text extraction.
- [ ] Reader Milestone 11: Backup, packaging, accessibility, security, and release candidate.

Release boundaries:

- Developer preview after Reader Milestone 4.
- Alpha after Reader Milestone 6.
- MVP after Reader Milestone 7.
- Beta after Reader Milestone 8.
- Release candidate after Reader Milestone 11.

Locked refinements from the 2026-07-27 product review:

- Editable plain-text documents use stable block IDs, content revisions,
  integer row versions, bounded edit operations, and persistent Undo/Redo.
- Active playback holds a content lease; content editing resumes only after the
  stream is cancelled.
- Installed Reader data defaults to `%LOCALAPPDATA%\TTSPlatform\Reader`.
  Future multi-computer sharing must use APIs and revisions, never live SQLite
  file synchronization.
- Repeated explicit `Ctrl+C` capture into one open document is a primary
  Milestone 5 workflow. One clipboard append equals one Undo operation.
- TextAloud dictionary migration is removed from MVP. Rule interchange is
  Reader-owned and engine-independent.
- Text-layer PDF remains planned for 1.0; OCR is post-1.0 and does not block the
  release candidate.
- Use xUnit for .NET tests, exercise portable publishing before the final
  installer milestone, and preserve a future public-distribution path through
  dependency-license checks.

Reader Milestone 10 remains the next incomplete milestone in the original
Reader sequence. The user-approved upgrade track below now takes priority, so
do not start Milestone 10 until that track is completed or deliberately paused.

## Post-v1: Reader Upgrade Track

The user approved a new Reader upgrade track on 2026-08-17 and explicitly made
U1 the active target. Its durable scope, security gates, acceptance criteria,
and validation are in `docs/reader_upgrade_plan.md`.

Execute these upgrades in order unless `Documentation.md` records a deliberate
user-approved reorder:

- [x] U1: Current-article Find panel.
- [x] U2: Clipboard prompt threshold and five-minute snooze.
- [x] U3: Persistent Word Highlighter.
- [x] U4: Folder-backed library organization.
- [x] U5: Batch import and text-only HTML workflow.
- [x] U6: Folder privacy lock, after its security decision gate.
- [x] U7: Remote Reader security and architecture decision; design/spike passed,
  and the optional WireGuard/private-network direction was approved on
  2026-08-19.
- [ ] U8: Secure private-network server beta. Implementation and isolated live
  gateway checks are complete; the user deliberately parked this milestone on
  2026-08-24. Final acceptance awaits a reversible elevated firewall
  create/status/remove pass on the intended WireGuard interface.

This track is prioritized ahead of Reader Milestones 10 and 11. Those original
milestones remain incomplete and are not removed from the 1.0 plan.

U1 through U7 are complete and U8 is parked. The implemented remote architecture
preserves the current localhost Reader as the default, adds remote workspaces
only as an explicit opt-in, and recommends owner-managed WireGuard without
coupling Reader to a VPN vendor. Remote access remains disabled on this machine
until the owner supplies the intended interface and approves its exact firewall
rule.

## Reader Agent Access M1 - complete

On 2026-09-05 the user explicitly parked U8 for later and chose the local MCP
article integration as the next target. This takes priority over U8 and Reader
Milestones 10 and 11. Scope, implementation order, security boundaries, and
acceptance criteria are in `docs/reader_agent_access_plan.md`.

- [x] M1: Local MCP article access limited to one owner-selected folder, with
  revocable service-enforced permissions and reliable chapter delivery.
  Implementation, tests, isolated Windows/MCP smoke and shortcut publication
  passed on 2026-09-05. After the user explicitly authorized restarting the
  service, live health/Kokoro/database and the protected grant route passed.
  No live article or grant was created. Completion audit is in Documentation.md.

Website monitoring, cloud-agent connectivity, and WireGuard/firewall setup are
later work. U8 remains incomplete; its final acceptance test is not waived.
The user manually stopped the U8 app goal on 2026-09-05 and M1 was then
successfully registered as active. M1 is now complete. The user subsequently
selected the Service Center track below; U8 remains parked. Confirm its intended
WireGuard environment before any future network configuration work.

## Reader Service Center - complete

On 2026-09-05 the user approved the persistent service tray/status panel and
compatible-voice library, added optional Windows autostart, and explicitly asked
to register this as the next goal. Scope and acceptance criteria are in
`docs/reader_service_center_plan.md`. Autostart is off by default.

- [x] T1: Persistent single tray owner, truthful local-service dashboard, safe
  lifecycle controls and reversible per-user Windows autostart.
- [x] T2: Compatible-voice library with metadata, checked installation/progress,
  preview and safe default-voice selection, reusing existing infrastructure.

T1/T2 completion is recorded in the Sep 6 Service Center plan and delivery log;
this corrects the stale T2 marker. Preserve the working local Reader and
service; no U8 networking, cloud dependency or unrelated model changes.

## Next version: large-document work and separate request budgets - partially complete

User request on 2026-10-19 recorded bounded work for large articles and separate
service request budgets. On 2026-10-30 the user activated the rate-limit slice
after stopping Reader/service. Independent enforced budgets and desktop request
queues/cooldowns are complete; see `docs/reader_request_budgets.md`.
Remaining unchecked work below is deferred. PWA, U8 and audiobook priorities
are not activated by this slice; no live article repartition is authorized.

**Priority: high for the next version.** The owner's follow-up on 2026-10-19
reports another visible playback rate-limit failure after bounded parts were
introduced. Prioritize playback/background budget isolation and recovery in this
track; smaller imported parts alone have not resolved the observed failure.
The completed budget slice is recorded below. The same follow-up selects a 900,000-character,
whole-chapter default for future agent imports, now maintained in
`docs/reader_agent_import_guide.md` and the local import skill.

- [x] Coordinate desktop document/status work (2026-10-30): cancel superseded
  loads, reuse supplied metadata with a fresh final revision fence, merge safe
  overlapping metadata reads and follow windows, skip unnecessary full-source
  highlighting and handoff polling, and honor exact status retry deadlines.
  Measured HTTP counts, retained source and fixture allocations are recorded in
  `docs/reader_document_calls.md`. Fresh maintenance checks and position-save
  semantics remain intact.
- [x] Bound public block responses and move paged Find/highlighting to the service
  (2026-10-30). Complete blocks fit an exact 2 MiB JSON budget and a 1,000,000-
  code-point per-block bound, with safe continuations or explicit 413. Revision/
  privacy/configuration-pinned search sessions return positions/counts only,
  bounded result pages/overlays and server-side next-term navigation. The service
  scans one bounded full snapshot (32 million UTF-16 units / 100,000 blocks),
  with one scan, deadlines/cancellation and bounded session indexes; this is not
  streaming regex or unbounded source support. Local editor drafts remain local.
  Oversized source/block failures preserve original text; displayable fragments
  of one oversized block are not implemented. Provider differences and measured
  HTTP/Windows/negative evidence: `docs/reader_source_search.md`. Existing
  position-save throttling/terminal flushes remain intact. This completes the
  user-selected response/search slice without claiming every large-document
  operation has been measured or changing import-part policy.
- [x] Give playback and background work separate, enforced service request
  budgets. Classify routes/operations explicitly, including playback admission,
  continuation and position persistence versus library/status polling, import
  and other maintenance. Background saturation must not consume playback's
  allowance or impose an unrelated global playback cooldown. Preserve the
  existing separate folder-scoped agent budget and define how it fits the
  classes; do not assume playback/background isolation already exists.
- [x] Add bounded queues and coordinated, budget-specific backoff that honors
  `Retry-After`; avoid retry storms and starvation. Keep every class rate-limited
  and retain authentication, origin checks, folder scope, leases, optimistic
  revisions, transactional receipts and source-cursor correctness. This is not
  permission to disable limits or merely raise a shared cap.
- [x] Add desktop product controls for configurable part limits and preview,
  using the approved 900,000-character, whole-chapter agent default as the
  starting policy. Count the final normalized text, including title,
  introduction and chapter headings; account for the desktop character/block
  limits with headroom. Prefer complete chapter boundaries, stable source IDs
  and explicit part/chapter ranges. A chapter exceeding a part bound needs an
  explicit policy; never truncate prose or silently repartition the live library.
  M2 enforces configurable preview/delivery bounds in the service/MCP
  (`docs/reader_agent_m2.md`). Desktop single-file and explicit two-stage batch
  controls completed 2026-11-01 (`docs/reader_desktop_import_parts.md`). Explicit
  heading-level chapter boundaries preserve unstructured text as one chapter;
  oversized whole chapters are rejected rather than silently divided.
- [x] Include chapter navigation in the bounded page-based reader (2026-10-30).
  A bounded scalar chapter index exposes the existing selector/Previous/Next;
  each jump stages one exact-anchor source page between fresh metadata fences.
  Code-point anchors resolve to UTF-16 from only the destination block. Preserve
  heard position, continuation, caret intent, source identity and local draft
  editing; stale, moved, oversized or superseded jumps keep the previous page.
  No full-source download or editor-cap increase. Continuous-only chapter editing,
  one-chapter view and chapter-scoped Find remain disabled in paged mode.
  Contract and compiled HTTP/WPF evidence: `docs/reader_paged_chapters.md`.
- [ ] Review the independent chapter/edit-metadata size constraint. Chapter
  marker snapshots and appended-block metadata share an existing 64 KiB JSON
  bound; a synthetic reconstruction of one failed delivery exceeded it despite
  a valid per-call text size and fewer than 1,024 chapters. A part character cap
  alone does not prove that a delivery fits. Design preflight/error reporting
  around all relevant bounds, with atomic failure and unchanged retry identities.
  M2 managed imports now have conservative metadata preflight and atomic actual
  checks; this does not lift the legacy 64 KiB bound or redesign ordinary edits.

Acceptance for a later implementation: use synthetic multi-million-character
chaptered articles in an isolated workspace; record request counts, latency and
bounded work/memory. Saturate background traffic and verify usable playback
admission/continuation, independent enforced budgets, correct backoff and no
starvation. Verify exact split/recombined source text, preserved chapter
navigation and position, and safe boundary/oversized-chapter/metadata-limit
failures. Reuse the deferred append-scaling measurement below; do not treat an
observed 429 or import slowdown as a proven single bottleneck. Tests and Windows
smoke must cover the relevant service/client contracts before release.

## Large-article append performance measurement - complete 2026-11-01

- [x] User-requested backlog item (2026-09-13): measure chapter append latency
  as an article grows. A large MCP import appeared to slow down on later
  appends; controlled measurements and limitations are now recorded in
  `docs/reader_append_benchmark.md`. Five measured samples plus one warmup across
  ten M1/M2 cases all passed exact readback and receipt checks. Block insertion
  is the clearest measured source-size-dependent component; its timer includes
  full-document FTS trigger work but does not isolate that causal cost.
- Use synthetic text and an isolated test workspace. Compare the same appended
  payload against small, medium and near-limit articles. Record per-call latency
  and privacy-safe service phase timings to distinguish transport, processing,
  history/chapter maintenance and persistence costs; check whether existing
  content is repeatedly processed. Do not log article text or credentials.
- Report measured scaling and the bottleneck before proposing an optimization.
  Preserve revision checks, leases, transactional receipts and retry safety.
  This is import/append performance, not evidence of a playback regression.
- Activated by the owner's 2026-11-01 follow-up, using isolated synthetic data.
  Reader downtime is allowed, but live library mutation is not part of measurement.
  Measurement is complete; search-index optimization remains a proposed separate
  follow-up, with no automatic activation or production change.

## Reader story collections - proposed 2026-12-06

The owner requested a plan for one library entry per story with transparent
storage parts. See [the story collection plan](../reader_story_collections_plan.md).
The implementation order is library and chapter navigation, then playback and
resume, continuation imports, and reversible grouping of existing entries.

- [ ] Implement and validate story navigation in an isolated workspace.
- [ ] Validate playback handoff and resume across internal parts.
- [ ] Route later chapter imports into the existing story.
- [ ] Rehearse grouping and ungrouping; review the Battlemage and Headquarters pilot.

## Audiobook production - parked epic

User request on 2026-09-13: retain a plan for finished, offline-produced audiobooks
with character voices and later optional sound design. The staged AB0-AB7 plan
and acceptance gates are in `docs/reader_audiobook_production_plan.md`.

- [ ] PARKED: source contract, manuscript format/validator/skill, voice audition,
  resumable production, finished pilot, then optional effects/music and book scale.
- Preserve normal Reader playback; live dramatization is not a requirement.
- Resume only after explicit user reactivation when current Reader work is
  satisfactory. Do not register a goal or automatically start this epic.

## Proposed PWA Reader and EU KVM hosting - not active

The owner requested a standalone, cross-device web Reader/PWA and reusable
EU-hosted KVM option on 2026-10-30. The proposed P0-P7 milestones, security
boundaries, CPU sizing benchmarks, validation gates and acceptance criteria are
in [the PWA cloud roadmap](../pwa_cloud_roadmap.md).

**Status: proposed only.** This does not alter the active execution order,
activate a Codex goal, approve public exposure or authorize purchase/deployment.
Current localhost/Windows U8 private-network security assumptions remain intact;
offline audiobook generation is still parked. On explicit activation, promote
only P0 into the active plan and preserve existing validation requirements.
