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

## Level-matched edition

The owner reported uneven volume after listening to the initial audition.
A second mix addresses that feedback using the original PCM and the 20
recorded take boundaries. The raw voice synthesis and delivery directions
are reusable across mixes.

| Track | Original LUFS | Level-matched LUFS |
| --- | ---: | ---: |
| Narrator | -37.27 | -23.89 |
| Alice | -21.90 | -23.87 |
| March Hare | -36.77 | -23.72 |
| Hatter | -23.23 | -24.00 |
| Complete scene | -23.87 | -23.93 |

Each role was measured from its concatenated speech and each turn was also
measured individually. The processor applies role gain, then moves each
line 60% toward the role target with a 3 dB cap on that extra adjustment.
Per-line peak headroom and a final whole-scene gain keep the master below
-2 dBTP. The target was the original scene's integrated loudness to support
a same-level comparison. [FFmpeg loudnorm meter](https://ffmpeg.org/ffmpeg-filters.html#loudnorm)

The spread between roles fell from 15.37 to 0.28 LU. The spread between
lines fell from 20.05 to 2.52 LU. The verified export is 54.920354 seconds
with 2,636,177 mono PCM16 frames at 48 kHz and -2.05 dBTP. The master decoded
cleanly. Readback verified constant gain within each of the 20 takes, with
a maximum difference of 1.053 PCM16 least significant bits. The silent
gaps and original scene and Alice A/B hashes were preserved. A rerun produced
an identical WAV. Listening acceptance of the new balance remains open.

The normalizer is a standalone script in the same local pilot environment.
The WAV and its per-role and per-line JSON report are in the audition folder.
Run the mix in PowerShell.

    $runtime = Join-Path $env:LOCALAPPDATA 'VoxCPMAudiobookPilot'
    $audition = Join-Path $env:USERPROFILE 'Documents\Codex\2026-11-22\voxcpm-tea-party'
    $output = Join-Path $audition 'a-mad-tea-party-level-matched.wav'
    & "$runtime\venv\Scripts\python.exe" "$runtime\normalize_dialogue.py" $audition --output $output

## Casting review

The owner requested voice review before production and singled out the
original March Hare. The local casting WAV contains the existing narrator,
Alice and Hatter excerpts, then the original March Hare and candidates A,
B and C. Each Hare candidate uses a distinct synthetic reference with
the same two lines, directions, seeds, and synthesis parameters. The
listening decision remains open.

The review lasts 45.392 seconds and contains seven sections and 13 clips
at 48 kHz mono PCM16. The individual clips are level-matched to a -24 LUFS
target and span 0.51 LU. The final peak is -3.49 dBTP. FFmpeg decoded the
whole WAV. Offline Whisper matched all eight Hare lines to the source
words. The scene and Alice A/B files passed their original hash checks.

The local audition folder contains cast-voice-audition.wav, its cue and
reference report, and the transcription check. Run the audition in
PowerShell after the original scene has been rendered.

    $runtime = Join-Path $env:LOCALAPPDATA 'VoxCPMAudiobookPilot'
    $audition = Join-Path $env:USERPROFILE 'Documents\Codex\2026-11-22\voxcpm-tea-party'
    & "$runtime\venv\Scripts\python.exe" -X utf8 "$runtime\audition_cast.py" $audition
