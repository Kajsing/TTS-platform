# Qwen3-TTS CustomVoice audition

On 2026-11-22 the owner selected a standalone English audition with one
narrator and two character voices. The source is an original synthetic scene
outside the Reader library. This records a bounded voice-feasibility
experiment. The full AB3 listening acceptance gate and audiobook production
plan remain open.

## Environment

- Windows, RTX 5070 Ti with 16 GB VRAM and NVIDIA driver 610.88.
- Native Python 3.12.10 virtual environment under
  %LOCALAPPDATA%\QwenAudiobookPilot. Used qwen-tts 0.1.1, torch and torchaudio
  2.10.0+cu128, Transformers 4.57.3, BF16 and SDPA.
- Downloaded about 4.52 GB of official CustomVoice weights, including the
  speech tokenizer, at revision 0c0e3051f131929182e2c023b9537f8b1c68adfe.
  Verified both Safetensors files against the published SHA-256 digests.
- Loaded local files with Hugging Face Hub and Transformers offline. The
  stock package emitted optional FlashAttention and SoX warnings, then
  completed 12 Hz synthesis successfully.

## Results

- The Light at Low Water contains 547 words across 20 ordered speech turns.
  Cast mapping is Ryan for the narrator, Serena for Mara, and Aiden for Elias.
  Serena is a Mandarin-native preset used here with English text.
- The first synthesis took 460.5 seconds across the 20 turns and used up to
  4,396.9 MiB allocated and 4,670 MiB reserved in the PyTorch allocator.
  These are worker measurements. Initial model loading took 2.79 seconds.
- Three alternate takes were generated. The narrator's seventh turn and
  Mara's eighth turn were replaced after checking the new takes against the
  same source text. The selected takes represent 463.25 seconds of synthesis,
  excluding model load and discarded takes. The final WAV lasts 204.481 seconds.
- CUDA BF16 matrix multiplication and pip check passed. FFprobe verified
  24 kHz mono PCM16 and FFmpeg decoded the entire final WAV with no errors.
  Integrated loudness was -22.2 LUFS and true peak was -2.0 dBFS.
- Offline Whisper base.en checked each take. The first cut had 15 word
  differences. The selected cut had 11 of 547, including several homophones
  and one digit formatting difference. The check cannot distinguish every
  pronunciation issue from a recognition issue. Naturalness, casting and
  delivery remain subject to listening acceptance.

## Local replay

The audition filename is The Light at Low Water.wav under
%USERPROFILE%\Documents\Codex\2026-11-22\qwen-audiobook-pilot. The folder
also contains pilot.json, render-report.json, offline-transcript-check.json
and the cached takes. The installed-versions.txt in the runtime folder records
the resolved Python packages.

Run the renderer in PowerShell.

    $runtime = Join-Path $env:LOCALAPPDATA 'QwenAudiobookPilot'
    $audition = Join-Path $env:USERPROFILE 'Documents\Codex\2026-11-22\qwen-audiobook-pilot'
    & "$runtime\venv\Scripts\python.exe" "$runtime\render_pilot.py" "$audition\pilot.json" --output "$audition\The Light at Low Water.wav"

The command can reassemble the audition from cached takes. The initial GPU
measurement is recorded above because reassembly reuses the generated audio.
