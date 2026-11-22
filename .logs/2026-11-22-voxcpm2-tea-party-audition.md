# VoxCPM2 tea-party audition

The owner requested a local VoxCPM2 trial for the audiobook voice-feasibility
work and supplied a Chapter VII passage from Alice's Adventures in Wonderland.
After the owner confirmed that an excerpt was sufficient, the audition used
the 149-word stretch from “Have some wine” through the raven riddle. Twenty
ordered narrator and dialogue turns reproduce the source word sequence.

## Setup and casting

- Native Windows Python 3.12.10 environment in
  %LOCALAPPDATA%\VoxCPMAudiobookPilot. Installed voxcpm 2.0.3, torch and
  torchaudio 2.10.0+cu128, Transformers 4.57.3, and TorchCodec 0.10.0.
- Used ~4.96 GB of checkpoint and AudioVAE weights from the Apache-2.0
  openbmb/VoxCPM2 release at 7936080b41163874f38610f46f438e2c0757f9fd.
  Verified both weight files against their published SHA-256 digests.
- The RTX 5070 Ti ran BF16 with eager PyTorch, the denoiser disabled, and
  Hugging Face Hub and Transformers in offline mode. The package emitted a
  tokenizer-class notice and a weight-norm deprecation warning at load.
- Designed local synthetic English references separately for the narrator,
  Alice, March Hare and Hatter. Each role reuses its reference WAV with a
  natural-language direction for each line.
  [OpenBMB reference and delivery controls](https://github.com/OpenBMB/VoxCPM#-controllable-voice-cloning)

## Delivery and validation

- The final WAV is 54.920 seconds of 48 kHz mono PCM16. The selected 20
  takes used 72.005 seconds of synthesis, excluding model loading, voice
  reference generation and the A/B clip. The original run reserved up to
  6,268 MiB in the PyTorch allocator, with 5,779.1 MiB peak allocated.
- A directed retake of the Hatter corrected the observed “wants” versus
  “once” transcription discrepancy. Offline Whisper still wrote “much
  hair” for one isolated occurrence of March Hare, then recognized the
  name in context in the assembled scene. It can confuse pronunciation
  differences with recognition errors.
- The 6.586-second Alice A/B WAV plays the neutral take first, then the
  indignant take. Both use the same text, seed 8016 and reference SHA-256
  with identical sampling settings. Only the direction changes. The
  trimmed takes measure 2.926 and 2.560 seconds, respectively. Whisper
  produced the same intended words for both. Accent, emotional delivery
  and character consistency remain subject to listening acceptance.
- pip check passed. A source-word readback and all cast, order, duration,
  sample-rate and A/B invariants passed. FFmpeg fully decoded both WAVs
  without errors. The A/B file remained byte-identical after the Hatter
  retake. This experiment runs separately from Reader and the Qwen pilot.

## Local replay

The media and evidence live under
%USERPROFILE%\Documents\Codex\2026-11-22\voxcpm-tea-party.
The folder contains a-mad-tea-party.wav, alice-style-ab.wav, the script,
synthetic references, takes, and the render and transcription reports.

Run the renderer in PowerShell.

    $runtime = Join-Path $env:LOCALAPPDATA 'VoxCPMAudiobookPilot'
    $audition = Join-Path $env:USERPROFILE 'Documents\Codex\2026-11-22\voxcpm-tea-party'
    & "$runtime\venv\Scripts\python.exe" -X utf8 "$runtime\render_tea_party.py" $audition

An unchanged rerun reuses the validated reference and take files.
