#!/usr/bin/env python3
"""Deterministic placeholder audio for Blind Delivery (GDD section 9).

Regenerates every cue named in AudioCueKeys as a short mono WAV under Assets/Audio.
These are deliberately simple synthesised stand-ins, not final sound design: they give
the blind mechanics an audible layer that can be playtested and later swapped for
authored clips without touching gameplay code (keys stay stable).

Usage: python Tools/generate_audio.py
"""

import math
import os
import random
import struct
import wave

SAMPLE_RATE = 22050
ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets", "Audio")
SURFACES = ("stone", "wood", "metal", "gravel")
SPEEDS = ("slow", "normal", "fast")
WEIGHTS = ("light", "loaded")
ITEM_TYPES = (
    "ramp", "jumppad", "bubblegum", "audiobeacon", "windbreak", "cardbox",
    "bridge", "crate", "oil", "spikes", "fallingobject",
)


def write_wav(folder, key, samples):
    path = os.path.join(ROOT, folder, key + ".wav")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    peak = max(0.0001, max(abs(s) for s in samples))
    gain = 0.72 / peak
    fade = min(int(SAMPLE_RATE * 0.005), len(samples) // 4)
    with wave.open(path, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(b"".join(
            struct.pack("<h", int(max(-1.0, min(1.0, s * gain * edge)) * 32767))
            for i, s in enumerate(samples)
            for edge in [min(1.0, i / max(1, fade), (len(samples) - 1 - i) / max(1, fade))]
        ))
    return path


def tone(freq, seconds, decay=1.0, phase=0.0, sweep=1.0):
    n = int(seconds * SAMPLE_RATE)
    out = []
    p = phase
    for i in range(n):
        progress = i / max(1, n - 1)
        f = freq * (1.0 + (sweep - 1.0) * progress)
        p += 2 * math.pi * f / SAMPLE_RATE
        out.append(math.sin(p) * math.exp(-decay * progress * 5.0))
    return out


def noise(seconds, seed, cutoff=0.25, resonance=None):
    rng = random.Random(seed)
    n = int(seconds * SAMPLE_RATE)
    out = []
    lp = 0.0
    for i in range(n):
        lp += cutoff * (rng.uniform(-1.0, 1.0) - lp)
        value = lp
        if resonance is not None:
            value += 0.5 * math.sin(2 * math.pi * resonance * i / SAMPLE_RATE) * math.exp(-8.0 * i / n)
        out.append(value)
    return out


def mix(*parts):
    n = max(len(p) for p in parts)
    return [(sum(p[i] for p in parts if i < len(p))) for i in range(n)]


def clicked(seconds, seed, resonance, cutoff):
    n = int(seconds * SAMPLE_RATE)
    nz = noise(seconds, seed, cutoff, resonance)
    return [nz[i] * math.exp(-9.0 * i / n) * 2.5 for i in range(n)]


def footsteps():
    resonance = {"stone": 180.0, "wood": 260.0, "metal": 760.0, "gravel": 120.0}
    cutoff = {"stone": 0.34, "wood": 0.20, "metal": 0.42, "gravel": 0.55}
    durations = {"slow": 0.17, "normal": 0.13, "fast": 0.10}
    seed = 1000
    for surface in SURFACES:
        for speed in SPEEDS:
            for weight in WEIGHTS:
                key = "footstep_{}_{}_{}".format(surface, speed, weight)
                dur = durations[speed]
                decay = 7.0 if speed == "fast" else (11.0 if surface == "metal" else 9.0)
                seed += 1
                body = clicked(dur, seed, resonance[surface], cutoff[surface])
                bump = tone(resonance[surface] * 0.5, dur, decay=decay)
                out = [body[i] * 0.8 + bump[i] * 0.45 for i in range(len(body))]
                if weight == "loaded":
                    thud = tone(62.0, dur, decay=8.0)
                    out = [out[i] + thud[i] * 0.5 for i in range(len(out))]
                write_wav("Footsteps", key, out)


def cues():
    ping = tone(880.0, 0.32, decay=6.0, sweep=0.94)
    harmonic = tone(1760.0, 0.20, decay=9.0)
    write_wav("Cues", "beacon_ping", mix(ping, [0.22 * s for s in harmonic]))

    # Shepard-like rising tone; four cycles of an octave across a 2s loop.
    n = int(2.0 * SAMPLE_RATE)
    shepard = []
    for i in range(n):
        phase = 4.0 * i / n
        value = 0.0
        for k in range(8):
            position = (k + phase) % 8
            distance = min(position, 8 - position)
            amplitude = math.exp(-0.5 * (distance / 1.7) ** 2)
            value += amplitude * math.sin(2 * math.pi * 220.0 * (2 ** ((k + phase) / 8.0)) * i / SAMPLE_RATE)
        shepard.append(value * 0.12)
    write_wav("Cues", "edge_warning", shepard)

    pickup = tone(440.0, 0.16, decay=5.0, sweep=1.5)
    write_wav("Cues", "crate_pickup", pickup)
    drop = mix(tone(95.0, 0.20, decay=9.0), clicked(0.20, 55, 95.0, 0.3)[:int(0.20 * SAMPLE_RATE)])
    write_wav("Cues", "crate_drop", drop)
    first = tone(110.0, 0.16, decay=9.0)
    second = tone(85.0, 0.20, decay=8.0)
    lost = first + [0.0] * int(0.10 * SAMPLE_RATE) + second
    write_wav("Cues", "crate_lost", lost)
    delivered = mix(tone(523.25, 0.55, decay=3.0), tone(659.25, 0.55, decay=3.0), tone(783.99, 0.55, decay=3.0))
    write_wav("Cues", "crate_delivered", delivered)

    for index, item_type in enumerate(ITEM_TYPES):
        pitch = 160.0 + 38.0 * ((index * 7) % 11)
        seconds = 0.14
        body = tone(pitch, seconds, decay=10.0)
        click = clicked(seconds, 700 + index, pitch * 3.0, 0.5)
        write_wav("Placement", "place_" + item_type, [body[i] * 0.8 + click[i] * 0.5 for i in range(len(body))])


def ambience():
    rng = random.Random(42)
    n = int(4.0 * SAMPLE_RATE)
    traffic_lp = 0.0
    traffic = []
    for i in range(n):
        traffic_lp += 0.012 * (rng.uniform(-1, 1) - traffic_lp)
        swell = 0.55 + 0.45 * math.sin(2 * math.pi * 0.22 * i / SAMPLE_RATE)
        whoosh = 0.35 * math.sin(2 * math.pi * 0.5 * i / SAMPLE_RATE)
        traffic.append(traffic_lp * (swell + whoosh) * 3.0)
    write_wav("Ambience", "ambient_downtown", traffic)

    wind_lp = 0.0
    wind = []
    for i in range(n):
        wind_lp += 0.05 * (rng.uniform(-1, 1) - wind_lp)
        gust = 0.4 + 0.6 * (0.5 + 0.5 * math.sin(2 * math.pi * 0.16 * i / SAMPLE_RATE))
        wind.append(wind_lp * gust * 2.2)
    write_wav("Ambience", "ambient_industrial", wind)

    hum = []
    for i in range(n):
        t = i / SAMPLE_RATE
        pulse = max(0.0, math.sin(2 * math.pi * 2.0 * t)) ** 8
        hum.append(0.30 * math.sin(2 * math.pi * 55.0 * t)
                   + 0.12 * math.sin(2 * math.pi * 110.0 * t)
                   + 0.25 * pulse * math.sin(2 * math.pi * 440.0 * t))
    write_wav("Ambience", "ambient_machinery", hum)


if __name__ == "__main__":
    footsteps()
    cues()
    ambience()
    count = sum(1 for _, _, files in os.walk(ROOT) for f in files if f.endswith(".wav"))
    print("Generated {} WAV cues under {}".format(count, ROOT))
