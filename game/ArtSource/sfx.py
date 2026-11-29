"""Placeholder chiptune SFX + music loop generator (stdlib only: wave, math, random).

Each sound is a short recipe of oscillator sweeps and noise; the music is a 16-step-per-bar
sequencer over Am - F - C - G. Mono, 16-bit, 22.05 kHz.

    python game/ArtSource/sfx.py   ->  game/Assets/Audio/*.wav

Swap any file for a real recording with the same name and Unity keeps the references.
"""
import math
import random
import struct
import wave
from pathlib import Path

RATE = 22050
random.seed(7)  # same noise every run, so regenerating doesn't churn the WAVs in git


def osc(kind, phase):
    """One sample of a waveform at phase (in cycles)."""
    p = phase % 1.0
    if kind == "square":
        return 1.0 if p < 0.5 else -1.0
    if kind == "pulse":  # 25% duty, thinner than square
        return 1.0 if p < 0.25 else -1.0
    if kind == "triangle":
        return 4.0 * abs(p - 0.5) - 1.0
    return random.uniform(-1.0, 1.0)  # "noise"


def sweep(kind, f0, f1, dur, vol=0.5, attack=0.003):
    """A note gliding from f0 to f1 Hz with a fast attack and linear decay to silence."""
    n = int(dur * RATE)
    out, phase = [], 0.0
    for i in range(n):
        t = i / n
        phase += (f0 + (f1 - f0) * t) / RATE
        env = min(1.0, i / (attack * RATE + 1)) * (1.0 - t)
        out.append(osc(kind, phase) * env * vol)
    return out


def mix(*tracks, offsets=None):
    """Sums tracks; offsets (seconds) delay each one."""
    offsets = offsets or [0.0] * len(tracks)
    length = max(int(o * RATE) + len(t) for t, o in zip(tracks, offsets))
    out = [0.0] * length
    for track, offset in zip(tracks, offsets):
        start = int(offset * RATE)
        for i, s in enumerate(track):
            out[start + i] += s
    return out


def arpeggio(kind, freqs, step, vol=0.4):
    return mix(*[sweep(kind, f, f, step * 1.5, vol) for f in freqs], offsets=[i * step for i in range(len(freqs))])


def note(midi):
    return 440.0 * 2 ** ((midi - 69) / 12)


SFX = {
    "shoot": lambda: sweep("pulse", 900, 500, 0.06, 0.25),
    "enemy_hit": lambda: mix(sweep("noise", 0, 0, 0.05, 0.35), sweep("square", 220, 140, 0.05, 0.2)),
    "enemy_die": lambda: mix(sweep("noise", 0, 0, 0.18, 0.4), sweep("square", 420, 60, 0.25, 0.3)),
    "player_hurt": lambda: mix(sweep("square", 320, 90, 0.3, 0.45), sweep("noise", 0, 0, 0.12, 0.3)),
    "player_die": lambda: mix(sweep("square", 400, 40, 0.9, 0.45), sweep("noise", 0, 0, 0.5, 0.35)),
    "room_clear": lambda: arpeggio("square", [note(m) for m in (69, 72, 76, 81)], 0.08),
    "item_pick": lambda: arpeggio("triangle", [note(m) for m in (76, 83)], 0.07, 0.6),
    "descend": lambda: sweep("triangle", 700, 90, 0.5, 0.6),
}


def music():
    """8 bars at 120 bpm (16 s): triangle bass, pulse arpeggio, noise hats. Loops seamlessly."""
    step = 60 / 120 / 4                       # sixteenth note
    chords = [(57, 60, 64), (53, 57, 60), (48, 52, 55), (55, 59, 62)]  # Am F C G, 2 bars each
    tracks, offsets = [], []
    for bar in range(8):
        chord = chords[bar // 2]
        for s in range(16):
            t = (bar * 16 + s) * step
            if s % 2 == 0:                    # eighth-note bass, octave jump on the off-beats
                f = note(chord[0] - 12 + (12 if s % 4 == 2 else 0))
                tracks.append(sweep("triangle", f, f, step * 1.8, 0.35))
                offsets.append(t)
            if s % 4 == 2:                    # hats between the beats
                tracks.append(sweep("noise", 0, 0, 0.03, 0.08))
                offsets.append(t)
            if bar % 2 == 1 or s < 12:        # arpeggio, resting at the end of every other bar
                f = note(chord[s % 3] + 12)
                tracks.append(sweep("pulse", f, f, step * 0.9, 0.09))
                offsets.append(t)
    loop = mix(*tracks, offsets=offsets)
    return loop[: int(128 * step * RATE)]      # cut tails past the loop point so it repeats on the beat


def write(path, samples):
    peak = max(1.0, max(abs(s) for s in samples))  # only scales down, never boosts quiet sounds
    with wave.open(str(path), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(b"".join(struct.pack("<h", int(s / peak * 32000)) for s in samples))


if __name__ == "__main__":
    out = Path(__file__).resolve().parents[1] / "Assets" / "Audio"
    out.mkdir(parents=True, exist_ok=True)
    for name, make in SFX.items():
        write(out / f"{name}.wav", make())
    write(out / "music.wav", music())
    print(f"wrote {len(SFX) + 1} files to {out}")
