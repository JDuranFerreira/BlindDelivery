#!/usr/bin/env python3
"""Final procedural sound design for Blind Delivery (GDD section 9).

Regenerates every cue named in AudioCueKeys as a short mono WAV under Assets/Audio.
Clips are deterministic, layered and mastered for headroom (shaped attacks/decays,
multi-partial bodies, filtered transients, seamless loops for ambience and the rising
edge tone). Keys stay stable: gameplay addresses cues by key, never by clip.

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

TWO_PI = 2.0 * math.pi


# ---------------------------------------------------------------------------
# Core DSP building blocks
# ---------------------------------------------------------------------------

def n_samples(seconds):
    return max(1, int(seconds * SAMPLE_RATE))


def silence(seconds):
    return [0.0] * n_samples(seconds)


def noise(seconds, seed, lo=-1.0, hi=1.0):
    rng = random.Random(seed)
    return [rng.uniform(lo, hi) for _ in range(n_samples(seconds))]


def percussive(seconds, attack=0.002, curve=4.5):
    """Attack + polynomial decay envelope, ends at zero."""
    n = n_samples(seconds)
    a = max(1, int(SAMPLE_RATE * attack))
    a = min(a, n // 4)
    out = []
    for i in range(n):
        if i < a:
            e = i / a
        else:
            p = (i - a) / max(1, n - a - 1)
            e = (1.0 - p) ** curve
        out.append(e)
    return out


def adsr(seconds, attack=0.003, decay=0.08, sustain_level=0.35, release=0.08, sustain=0.0):
    """Classic ADSR envelope; `sustain` seconds held before release. Length is `seconds`."""
    n = n_samples(seconds)
    a = max(1, int(SAMPLE_RATE * attack))
    d = max(1, int(SAMPLE_RATE * decay))
    r = max(1, int(SAMPLE_RATE * release))
    s = max(0, int(SAMPLE_RATE * sustain))
    a = min(a, n // 3)
    d = min(d, max(1, n - a - r - s))
    r = min(r, max(1, n - a - d - s))
    out = []
    for i in range(n):
        if i < a:
            e = i / a
        elif i < a + d:
            p = (i - a) / d
            e = 1.0 + (sustain_level - 1.0) * p
        elif i < n - r:
            e = sustain_level
        else:
            p = (i - (n - r)) / r
            e = sustain_level * (1.0 - p)
        out.append(max(0.0, e))
    return out


def apply_env(samples, env):
    n = min(len(samples), len(env))
    return [samples[i] * env[i] for i in range(n)] + [0.0] * (len(samples) - n)


def sine(freq, seconds, phase=0.0):
    n = n_samples(seconds)
    return [math.sin(TWO_PI * freq * i / SAMPLE_RATE + phase) for i in range(n)]


def sweep_tone(f_start, f_end, seconds, curve=1.0, vibrato=0.0, vibrato_rate=0.0, phase=0.0):
    """Phase-continuous swept sine; exponential frequency glide unless f_start/f_end <= 0."""
    n = n_samples(seconds)
    out = []
    p = phase
    f_start = max(1e-4, f_start)
    f_end = max(1e-4, f_end)
    ratio = f_end / f_start
    for i in range(n):
        t = i / max(1, n - 1)
        glide = t ** curve if curve != 1.0 else t
        freq = f_start * ratio ** glide
        if vibrato:
            t_sec = i / SAMPLE_RATE
            freq *= 1.0 + vibrato * math.sin(TWO_PI * vibrato_rate * t_sec)
        p += TWO_PI * freq / SAMPLE_RATE
        out.append(math.sin(p))
    return out


def additive_tone(freq, seconds, partials=((1.0, 1.0),), phase=0.0, slight_detune=0.0):
    """Sum harmonic partials; `partials` is ((multiple, gain), ...)."""
    total = silence(seconds)
    for multiple, gain in partials:
        p = phase + 0.37 * (multiple - 1.0)
        part = sweep_tone(freq * multiple, freq * multiple * (1.0 + slight_detune * multiple * 0.02), seconds, phase=p)
        for i, v in enumerate(part):
            total[i] += v * gain
    return total


def one_pole_lp(samples, cutoff_hz, initial=0.0):
    a = 1.0 - math.exp(-TWO_PI * cutoff_hz / SAMPLE_RATE)
    a = min(1.0, max(1e-5, a))
    out = []
    lp = initial
    for v in samples:
        lp += a * (v - lp)
        out.append(lp)
    return out


def one_pole_hp(samples, cutoff_hz, initial=0.0):
    lp = one_pole_lp(samples, cutoff_hz, initial)
    return [samples[i] - lp[i] for i in range(len(samples))]


def biquad(samples, b0, b1, b2, a1, a2):
    x1 = x2 = y1 = y2 = 0.0
    out = []
    for x in samples:
        y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1 = x1, x
        y2, y1 = y1, y
        out.append(y)
    return out


def bandpass(samples, center_hz, q=1.0):
    """RBJ bandpass with constant peak gain; `q` is quality factor."""
    w0 = TWO_PI * center_hz / SAMPLE_RATE
    alpha = math.sin(w0) / (2.0 * max(0.05, q))
    cosw0 = math.cos(w0)
    a0 = 1.0 + alpha
    b0 = alpha / a0
    b1 = 0.0
    b2 = -alpha / a0
    a1 = (-2.0 * cosw0) / a0
    a2 = (1.0 - alpha) / a0
    return biquad(samples, b0, b1, b2, a1, a2)


def mix(*parts):
    n = max((len(p) for p in parts), default=0)
    out = [0.0] * n
    for p in parts:
        for i, v in enumerate(p):
            out[i] += v
    return out


def scale(samples, gain):
    return [v * gain for v in samples]


def insert_at(target, snippet, offset_seconds, gain=1.0):
    """Adds `snippet` into `target` at `offset_seconds`, in place."""
    start = int(offset_seconds * SAMPLE_RATE)
    for i, v in enumerate(snippet):
        j = start + i
        if 0 <= j < len(target):
            target[j] += v * gain
    return target


def pad_to(samples, seconds):
    n = n_samples(seconds)
    if len(samples) >= n:
        return samples[:n]
    return samples + [0.0] * (n - len(samples))


def thud(freq, seconds, curve=4.0, sweep=0.45, body_gain=1.0, click_seed=None):
    """Low impact: downward pitch-bent body plus a tiny transient."""
    body = sweep_tone(freq * 1.45, freq * (1.0 - sweep * 0.6), seconds, curve=0.8)
    body = apply_env(body, percussive(seconds, attack=0.001, curve=curve))
    parts = [scale(body, body_gain)]
    if click_seed is not None:
        transient = noise(min(0.015, seconds * 0.25), click_seed)
        transient = one_pole_hp(transient, 900.0)
        transient = apply_env(transient, percussive(len(transient) / SAMPLE_RATE, attack=0.0005, curve=8.0))
        parts.append(pad_to(scale(transient, 0.25), seconds))
    return mix(*parts)


def make_loop(samples, fade_seconds=0.4):
    """Crossfade the tail of a longer render into its head for a seamless loop."""
    fade = int(fade_seconds * SAMPLE_RATE)
    if len(samples) <= fade * 2:
        return samples
    n = len(samples) - fade
    out = list(samples[:n])
    for i in range(fade):
        t = i / max(1, fade - 1)
        out[i] = samples[i] * t + samples[n + i] * (1.0 - t)
    return out


# ---------------------------------------------------------------------------
# Output
# ---------------------------------------------------------------------------

def normalize(samples, peak=0.72):
    actual = max((abs(s) for s in samples), default=0.0)
    actual = max(actual, 1e-4)
    gain = peak / actual
    out = []
    for s in samples:
        v = s * gain
        if not math.isfinite(v):
            v = 0.0
        out.append(max(-1.0, min(1.0, v)))
    return out


def write_wav(folder, key, samples, peak=0.72, loop=False):
    """Writes 16-bit mono WAV; short edge fades protect one-shots, loops skip them."""
    path = os.path.join(ROOT, folder, key + ".wav")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out = normalize(samples, peak)
    if not loop:
        fade = min(int(SAMPLE_RATE * 0.004), len(out) // 4)
        for i in range(fade):
            edge = i / max(1, fade)
            out[i] *= edge
            out[len(out) - 1 - i] *= edge
    frames = b"".join(
        struct.pack("<h", int(max(-1.0, min(1.0, s)) * 32767)) for s in out
    )
    with wave.open(path, "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(SAMPLE_RATE)
        wav.writeframes(frames)
    return path


# ---------------------------------------------------------------------------
# Footsteps: per surface, per speed, per weight
# ---------------------------------------------------------------------------

SURFACE_PROFILES = {
    "stone": {
        "noise_cutoff": 2300.0, "noise_gain": 0.52, "noise_curve": 7.0,
        "body": 175.0, "body_gain": 0.42, "body_curve": 5.0,
        "loaded_thud": 0.34, "pitch": 1.0, "ring": 0.0,
    },
    "wood": {
        "noise_cutoff": 1000.0, "noise_gain": 0.36, "noise_curve": 6.0,
        "body": 245.0, "body_gain": 0.55, "body_curve": 5.0,
        "loaded_thud": 0.32, "pitch": 1.05, "ring": 0.18,
    },
    "metal": {
        "noise_cutoff": 3800.0, "noise_gain": 0.30, "noise_curve": 6.0,
        "body": 540.0, "body_gain": 0.34, "body_curve": 3.2,
        "loaded_thud": 0.24, "pitch": 1.0, "ring": 0.34,
    },
    "gravel": {
        "noise_cutoff": 3200.0, "noise_gain": 0.62, "noise_curve": 4.0,
        "body": 120.0, "body_gain": 0.20, "body_curve": 5.5,
        "loaded_thud": 0.38, "pitch": 0.95, "ring": 0.0,
    },
}

SPEED_PROFILES = {
    "slow": {"seconds": 0.17, "pitch": 0.96, "noise": 1.0, "sharp": 0.0},
    "normal": {"seconds": 0.13, "pitch": 1.0, "noise": 1.08, "sharp": 0.4},
    "fast": {"seconds": 0.10, "pitch": 1.06, "noise": 1.18, "sharp": 0.8},
}


def footstep(surface, speed, weight, seed):
    profile = SURFACE_PROFILES[surface]
    speed_profile = SPEED_PROFILES[speed]
    loaded = weight == "loaded"
    seconds = speed_profile["seconds"]
    pitch = profile["pitch"] * speed_profile["pitch"] * (0.93 if loaded else 1.0)

    n = n_samples(seconds)
    raw_noise = noise(seconds, seed)
    if surface == "gravel":
        filtered = one_pole_hp(raw_noise, 900.0)
        filtered = one_pole_lp(filtered, profile["noise_cutoff"])
    elif surface == "wood":
        filtered = one_pole_lp(raw_noise, profile["noise_cutoff"])
        filtered = one_pole_hp(filtered, 220.0)
    elif surface == "metal":
        filtered = one_pole_hp(raw_noise, 1100.0)
        filtered = one_pole_lp(filtered, profile["noise_cutoff"])
    else:
        filtered = one_pole_hp(raw_noise, 350.0)
        filtered = one_pole_lp(filtered, profile["noise_cutoff"])

    noise_curve = profile["noise_curve"] * (1.0 - 0.25 * speed_profile["sharp"])
    transient = apply_env(
        filtered,
        percussive(seconds, attack=0.001, curve=noise_curve),
    )
    noise_gain = profile["noise_gain"] * speed_profile["noise"] * (1.05 if loaded else 1.0)

    body_freq = profile["body"] * pitch
    body_len = seconds * 0.92
    body = sweep_tone(body_freq * 1.12, body_freq * 0.97, body_len, curve=0.9)
    body = apply_env(body, percussive(body_len, attack=0.0015, curve=profile["body_curve"]))
    body = pad_to(body, seconds)
    body_gain = profile["body_gain"] * (1.12 if loaded else 1.0)

    parts = [scale(transient, noise_gain * 0.8), scale(body, body_gain * 0.45)]

    ring_gain = profile["ring"]
    if ring_gain:
        ring_len = min(seconds, 0.18 if surface == "metal" else 0.14)
        ring = sweep_tone(body_freq * 1.51, body_freq * 1.50, ring_len)
        ring = apply_env(ring, percussive(ring_len, attack=0.001, curve=2.4 if surface == "metal" else 4.0))
        ring = pad_to(ring, seconds)
        parts.append(scale(ring, ring_gain * (0.7 if speed == "fast" else 1.0)))

    if profile["ring"] * 0.5 and surface == "wood":
        hollow_len = min(seconds, 0.12)
        hollow = sweep_tone(body_freq * 0.55, body_freq * 0.53, hollow_len)
        hollow = apply_env(hollow, percussive(hollow_len, attack=0.001, curve=4.5))
        parts.append(scale(pad_to(hollow, seconds), profile["ring"] * 0.4))

    if loaded:
        thud_len = seconds * 0.85
        low = thud(72.0, thud_len, curve=4.0, click_seed=None)
        low = pad_to(low, seconds)
        parts.append(scale(low, profile["loaded_thud"]))

    out = mix(*parts)
    # Guarantee full output length n (mix already pads to longest; trim/pad to n).
    return pad_to(out, seconds)


def footsteps():
    seed = 1000
    for surface in SURFACES:
        for speed in SPEEDS:
            for weight in WEIGHTS:
                key = "footstep_{}_{}_{}".format(surface, speed, weight)
                seed += 1
                write_wav("Footsteps", key, footstep(surface, speed, weight, seed), peak=0.62)


# ---------------------------------------------------------------------------
# Interaction, run-flow and result cues
# ---------------------------------------------------------------------------

def bell(freq, seconds=0.22, shimmer=0.25):
    body = additive_tone(freq, seconds, ((1.0, 1.0), (2.0, 0.32), (3.0, 0.12), (4.0, 0.05)))
    body = apply_env(body, percussive(seconds, attack=0.0015, curve=3.4))
    out = body
    if shimmer:
        air = additive_tone(freq * 4.0, seconds * 0.5, ((1.0, 1.0), (1.5, 0.3)))
        air = apply_env(air, percussive(seconds * 0.5, attack=0.001, curve=4.5))
        out = mix(body, scale(pad_to(air, seconds), shimmer * 0.3))
    return pad_to(out, seconds)


def shifted(samples, offset_seconds, total_seconds=None):
    total = total_seconds if total_seconds is not None else len(samples) / SAMPLE_RATE + offset_seconds
    out = silence(total)
    insert_at(out, samples, offset_seconds)
    return out


def click_burst(seconds=0.03, seed=55, cutoff=2600.0, curve=7.0):
    burst = noise(seconds, seed)
    burst = one_pole_hp(burst, max(200.0, cutoff * 0.45))
    burst = one_pole_lp(burst, cutoff)
    return apply_env(burst, percussive(seconds, attack=0.0005, curve=curve))


def cues():
    # ---- Level-authored beacon -------------------------------------------------
    ping_len = 0.32
    ping = apply_env(
        sweep_tone(880.0, 862.0, ping_len, curve=0.6, vibrato=0.004, vibrato_rate=6.0),
        percussive(ping_len, attack=0.001, curve=4.8),
    )
    ping = mix(
        ping,
        scale(apply_env(sweep_tone(1760.0, 1740.0, ping_len * 0.75), percussive(ping_len * 0.75, attack=0.001, curve=5.5)), 0.22),
        scale(apply_env(sweep_tone(2640.0, 2610.0, ping_len * 0.5), percussive(ping_len * 0.5, attack=0.001, curve=6.0)), 0.08),
    )
    ping = mix(ping, scale(shifted(scale(ping[: int(ping_len * SAMPLE_RATE * 0.45)], 1.0), 0.045, ping_len), 0.16))
    write_wav("Cues", "beacon_ping", ping[:n_samples(ping_len)], peak=0.75)

    # ---- Rising Shepard edge warning (seamless loop, sharper as proximity rises)
    seconds = 2.0
    fade = 0.25
    n = n_samples(seconds + fade)
    shepard = []
    for i in range(n):
        phase = 4.0 * i / n
        value = 0.0
        for k in range(8):
            position = (k + phase) % 8
            distance = min(position, 8 - position)
            amplitude = math.exp(-0.5 * (distance / 1.55) ** 2)
            value += amplitude * math.sin(TWO_PI * 220.0 * (2 ** ((k + phase) / 8.0)) * i / SAMPLE_RATE)
        shepard.append(value * 0.11)
    shepard = one_pole_lp(shepard, 5200.0)
    write_wav("Cues", "edge_warning", make_loop(shepard, fade), peak=0.72, loop=True)

    # ---- Crates -----------------------------------------------------------------
    pickup_len = 0.18
    pickup = apply_env(sweep_tone(330.0, 720.0, pickup_len, curve=0.7), percussive(pickup_len, attack=0.001, curve=4.2))
    pickup = mix(scale(pickup, 0.9), pad_to(scale(click_burst(0.02, 56, 3000.0, 8.0), 0.35), pickup_len))
    write_wav("Cues", "crate_pickup", pad_to(pickup, pickup_len), peak=0.72)

    drop_len = 0.24
    drop = thud(95.0, drop_len, curve=5.0, click_seed=55)
    drop = mix(drop, scale(pad_to(click_burst(0.04, 57, 1300.0, 6.0), drop_len), 0.32))
    drop = mix(drop, scale(apply_env(one_pole_lp(noise(drop_len, 58, -0.6, 0.6), 700.0), percussive(drop_len, attack=0.001, curve=5.0)), 0.18))
    write_wav("Cues", "crate_drop", pad_to(drop, drop_len), peak=0.75)

    lost_len = 0.52
    lost = pad_to(thud(110.0, 0.20, curve=6.0, click_seed=61), lost_len)
    insert_at(lost, scale(thud(82.0, 0.22, curve=5.0, click_seed=62), 0.95), 0.16)
    insert_at(lost, scale(apply_env(sweep_tone(140.0, 70.0, 0.3), percussive(0.3, attack=0.001, curve=4.0)), 0.35), 0.22)
    write_wav("Cues", "crate_lost", pad_to(lost, lost_len), peak=0.78)

    delivered_len = 0.66
    delivered = silence(delivered_len)
    for idx, freq in enumerate((523.25, 659.25, 783.99, 1046.50)):
        insert_at(delivered, scale(bell(freq, 0.3, shimmer=0.3), 0.55 if idx < 3 else 0.4), idx * 0.11)
    insert_at(delivered, scale(apply_env(additive_tone(1760.0, 0.24, ((1.0, 1.0), (1.5, 0.25))), percussive(0.24, attack=0.001, curve=4.5)), 0.18), 0.36)
    write_wav("Cues", "crate_delivered", delivered, peak=0.78)

    # ---- Launches ---------------------------------------------------------------
    launch_len = 0.36
    launch = apply_env(
        sweep_tone(175.0, 540.0, launch_len, curve=0.8, vibrato=0.03, vibrato_rate=17.0),
        percussive(launch_len, attack=0.002, curve=3.8),
    )
    launch = mix(
        scale(launch, 0.9),
        scale(apply_env(one_pole_hp(noise(launch_len, 71, -0.5, 0.5), 800.0), percussive(launch_len, attack=0.002, curve=4.5)), 0.25),
        scale(apply_env(sweep_tone(880.0, 440.0, launch_len * 0.5), percussive(launch_len * 0.5, attack=0.001, curve=5.0)), 0.15),
    )
    write_wav("Cues", "launch_jumppad", pad_to(launch, launch_len), peak=0.75)

    wind_len = 0.48
    wind = apply_env(one_pole_hp(noise(wind_len, 72), 250.0), percussive(wind_len, attack=0.01, curve=3.4))
    wind = one_pole_lp(wind, 2400.0)
    wind = mix(
        scale(wind, 0.55),
        scale(apply_env(sweep_tone(95.0, 210.0, wind_len, curve=0.9), percussive(wind_len, attack=0.005, curve=3.6)), 0.45),
        scale(apply_env(one_pole_lp(noise(wind_len, 73, -0.4, 0.4), 800.0), percussive(wind_len, attack=0.01, curve=3.0)), 0.3),
    )
    write_wav("Cues", "launch_wind", pad_to(wind, wind_len), peak=0.75)

    # ---- Landings and hazards -----------------------------------------------------
    cushion_len = 0.30
    cushion = thud(74.0, cushion_len * 0.85, curve=4.2, click_seed=None)
    cushion = pad_to(cushion, cushion_len)
    insert_at(cushion, scale(apply_env(one_pole_lp(noise(0.18, 81, -0.5, 0.5), 1400.0), percussive(0.18, attack=0.002, curve=4.5)), 0.32), 0.02)
    insert_at(cushion, scale(click_burst(0.03, 82, 1800.0, 8.0), 0.12), 0.0)
    write_wav("Cues", "cushion_land", pad_to(cushion, cushion_len), peak=0.7)

    break_len = 0.24
    cardbox = mix(
        scale(apply_env(one_pole_hp(noise(break_len, 83), 1600.0), percussive(break_len, attack=0.001, curve=5.0)), 0.42),
        scale(apply_env(bandpass(noise(break_len, 84), 1200.0, 0.8), percussive(break_len, attack=0.001, curve=3.2)), 0.30),
        scale(thud(85.0, break_len * 0.7, curve=4.5), 0.30),
    )
    insert_at(cardbox, scale(click_burst(0.02, 85, 3200.0, 9.0), 0.45), 0.03)
    insert_at(cardbox, scale(click_burst(0.015, 86, 2400.0, 8.0), 0.25), 0.11)
    write_wav("Cues", "cardbox_break", pad_to(cardbox, break_len), peak=0.72)

    hazard_len = 0.30
    hazard = apply_env(sweep_tone(760.0, 260.0, hazard_len, curve=0.9), percussive(hazard_len, attack=0.001, curve=4.0))
    hazard = mix(
        scale(hazard, 0.8),
        scale(apply_env(sweep_tone(793.0, 275.0, hazard_len * 0.9), percussive(hazard_len * 0.9, attack=0.001, curve=4.0)), 0.35),
        scale(pad_to(click_burst(0.04, 87, 3500.0, 7.0), hazard_len), 0.3),
        scale(thud(110.0, hazard_len * 0.6, curve=5.0), 0.25),
    )
    write_wav("Cues", "hazard_hit", pad_to(hazard, hazard_len), peak=0.8)

    hazard_crate_len = 0.24
    hazard_crate = mix(
        scale(thud(120.0, hazard_crate_len, curve=4.5, click_seed=88), 0.75),
        scale(apply_env(one_pole_hp(noise(hazard_crate_len, 89, -0.5, 0.5), 1300.0), percussive(hazard_crate_len, attack=0.001, curve=5.0)), 0.3),
        scale(apply_env(sweep_tone(300.0, 160.0, hazard_crate_len * 0.7), percussive(hazard_crate_len * 0.7, attack=0.001, curve=4.0)), 0.3),
    )
    write_wav("Cues", "hazard_crate", pad_to(hazard_crate, hazard_crate_len), peak=0.78)

    # ---- Speed changes ------------------------------------------------------------
    slow_len = 0.32
    slow = apply_env(sweep_tone(430.0, 240.0, slow_len, curve=1.1, vibrato=0.02, vibrato_rate=8.0), percussive(slow_len, attack=0.004, curve=3.2))
    slow = mix(scale(slow, 0.9), scale(apply_env(sweep_tone(215.0, 120.0, slow_len), percussive(slow_len, attack=0.004, curve=3.5)), 0.25))
    write_wav("Cues", "speed_slow", pad_to(slow, slow_len), peak=0.7)

    fast_len = 0.32
    fast = apply_env(sweep_tone(240.0, 920.0, fast_len, curve=0.85), percussive(fast_len, attack=0.003, curve=3.4))
    fast = mix(
        scale(fast, 0.8),
        scale(apply_env(one_pole_hp(noise(fast_len, 91, -0.5, 0.5), 1200.0), percussive(fast_len, attack=0.003, curve=3.4)), 0.28),
        scale(apply_env(sweep_tone(480.0, 1200.0, fast_len * 0.6), percussive(fast_len * 0.6, attack=0.002, curve=4.0)), 0.2),
    )
    write_wav("Cues", "speed_fast", pad_to(fast, fast_len), peak=0.72)

    # ---- Prep countdown and failure -------------------------------------------------
    tick_len = 0.07
    tick = apply_env(sweep_tone(880.0, 760.0, tick_len, curve=0.5), percussive(tick_len, attack=0.001, curve=5.5))
    tick = mix(scale(tick, 0.85), scale(pad_to(click_burst(0.012, 95, 2600.0, 9.0), tick_len), 0.3))
    write_wav("Cues", "prep_tick", pad_to(tick, tick_len), peak=0.6)

    go_len = 0.28
    go = silence(go_len)
    insert_at(go, scale(apply_env(additive_tone(783.99, 0.2, ((1.0, 1.0), (2.0, 0.25))), percussive(0.2, attack=0.001, curve=4.5)), 0.9), 0.0)
    insert_at(go, scale(apply_env(additive_tone(1046.50, 0.2, ((1.0, 1.0), (2.0, 0.3))), percussive(0.2, attack=0.001, curve=4.5)), 0.85), 0.09)
    write_wav("Cues", "prep_go", pad_to(go, go_len), peak=0.72)

    fail_len = 0.50
    fail = apply_env(sweep_tone(240.0, 150.0, fail_len, curve=1.1, vibrato=0.01, vibrato_rate=6.0), percussive(fail_len, attack=0.003, curve=3.0))
    fail = mix(
        scale(fail, 0.75),
        scale(thud(110.0, fail_len * 0.7, curve=4.0, click_seed=96), 0.4),
        scale(apply_env(sweep_tone(233.0, 145.0, fail_len * 0.8), percussive(fail_len * 0.8, attack=0.003, curve=3.2)), 0.3),
    )
    write_wav("Cues", "result_fail", pad_to(fail, fail_len), peak=0.78)


# ---------------------------------------------------------------------------
# Item placement thocks — per type pitch and material
# ---------------------------------------------------------------------------

ITEM_SOUND = {
    "ramp": (250.0, 1000.0, 0.16, 4.5, "wood"),
    "jumppad": (470.0, 3200.0, 0.16, 5.0, "metal"),
    "bubblegum": (320.0, 700.0, 0.18, 4.0, "rubber"),
    "audiobeacon": (880.0, 4200.0, 0.18, 5.5, "glass"),
    "windbreak": (380.0, 2400.0, 0.18, 4.5, "air"),
    "cardbox": (205.0, 1200.0, 0.17, 4.5, "paper"),
    "bridge": (230.0, 1050.0, 0.17, 4.5, "wood"),
    "crate": (180.0, 950.0, 0.18, 4.5, "wood"),
    "oil": (150.0, 600.0, 0.18, 3.6, "liquid"),
    "spikes": (680.0, 3600.0, 0.16, 5.5, "metal"),
    "fallingobject": (115.0, 800.0, 0.18, 4.5, "stone"),
}


def placement():
    for index, item_type in enumerate(ITEM_TYPES):
        freq, click_cutoff, seconds, curve, material = ITEM_SOUND[item_type]
        key = "place_" + item_type

        body = apply_env(
            sweep_tone(freq * 1.14, freq * 0.95, seconds, curve=0.9),
            percussive(seconds, attack=0.0015, curve=curve),
        )
        # Material flavour on the transient.
        burst_seconds = min(0.035, seconds * 0.25)
        if material == "metal":
            transient = bandpass(click_burst(burst_seconds, 700 + index, click_cutoff, 6.0), click_cutoff * 0.4, 1.2)
        elif material == "paper":
            transient = one_pole_lp(click_burst(burst_seconds, 700 + index, click_cutoff, 5.0), click_cutoff)
        elif material == "liquid":
            transient = one_pole_lp(click_burst(burst_seconds, 700 + index, click_cutoff, 4.0), click_cutoff)
        elif material == "glass":
            transient = one_pole_hp(click_burst(burst_seconds, 700 + index, click_cutoff, 7.0), 2000.0)
        elif material == "air":
            transient = one_pole_lp(noise(burst_seconds, 700 + index, -0.6, 0.6), click_cutoff)
            transient = apply_env(transient, percussive(burst_seconds, attack=0.001, curve=4.0))
        else:
            transient = click_burst(burst_seconds, 700 + index, click_cutoff, 6.0)

        hollow_len = min(0.12, seconds * 0.7)
        hollow = apply_env(sweep_tone(freq * 0.5, freq * 0.48, hollow_len), percussive(hollow_len, attack=0.001, curve=4.5))
        hollow = pad_to(scale(hollow, 0.18), seconds)

        body_full = pad_to(body, seconds)
        transient_full = pad_to(scale(transient, 0.45), seconds)
        out = mix(scale(body_full, 0.85), transient_full, hollow)
        write_wav("Placement", key, pad_to(out, seconds), peak=0.58)


# ---------------------------------------------------------------------------
# Ambience: district-specific seamless loops
# ---------------------------------------------------------------------------

def ambience():
    seconds = 6.0
    fade = 0.4
    total = seconds + fade
    n = n_samples(total)

    # --- Downtown: filtered traffic rumble, slow swells, distant honks ------------
    rng = random.Random(42)
    traffic_noise = [rng.uniform(-1, 1) for _ in range(n)]
    traffic_lp = one_pole_lp(traffic_noise, 48.0)
    traffic = []
    for i in range(n):
        t = i / SAMPLE_RATE
        swell = 0.55 + 0.45 * math.sin(TWO_PI * 0.22 * t)
        whoosh = 0.30 * math.sin(TWO_PI * 0.5 * t + 0.4)
        shimmer = 0.12 * math.sin(TWO_PI * 1.7 * t + 1.1)
        traffic.append(traffic_lp[i] * (swell + whoosh + shimmer) * 3.4)
    for offset in (0.9, 2.3, 3.4, 4.8):
        honk = apply_env(sweep_tone(205.0, 190.0, 0.35, curve=0.5, vibrato=0.01, vibrato_rate=9.0), percussive(0.35, attack=0.01, curve=3.0))
        honk = one_pole_lp(honk, 1600.0)
        insert_at(traffic, honk, offset, 0.05)
    write_wav("Ambience", "ambient_downtown", make_loop(traffic, fade), peak=0.42, loop=True)

    # --- Industrial: wind gusts through steel, periodic clanks --------------------
    rng = random.Random(43)
    wind_noise = [rng.uniform(-1, 1) for _ in range(n)]
    wind_lp = one_pole_lp(wind_noise, 110.0)
    wind = []
    for i in range(n):
        t = i / SAMPLE_RATE
        gust = 0.4 + 0.6 * (0.5 + 0.5 * math.sin(TWO_PI * 0.16 * t))
        slow = 0.3 + 0.7 * (0.5 + 0.5 * math.sin(TWO_PI * 0.05 * t + 1.3))
        wind.append(wind_lp[i] * gust * slow * 2.4)
    for offset in (1.4, 3.1, 4.6):
        clank_len = 0.3
        clank = apply_env(sweep_tone(520.0, 500.0, clank_len), percussive(clank_len, attack=0.001, curve=4.0))
        clank = mix(clank, scale(apply_env(sweep_tone(781.0, 760.0, clank_len * 0.8), percussive(clank_len * 0.8, attack=0.001, curve=4.2)), 0.35))
        insert_at(wind, clank, offset, 0.10)
    write_wav("Ambience", "ambient_industrial", make_loop(wind, fade), peak=0.42, loop=True)

    # --- Machinery: 55Hz hum with harmonics, pulse, relay clicks ------------------
    hum = []
    for i in range(n):
        t = i / SAMPLE_RATE
        pulse = max(0.0, math.sin(TWO_PI * 2.0 * t)) ** 8
        value = (
            0.32 * math.sin(TWO_PI * 55.0 * t)
            + 0.14 * math.sin(TWO_PI * 110.0 * t + 0.2)
            + 0.07 * math.sin(TWO_PI * 165.0 * t + 0.5)
            + 0.05 * math.sin(TWO_PI * 220.0 * t + 0.9)
            + 0.22 * pulse * math.sin(TWO_PI * 440.0 * t)
            + 0.08 * pulse * math.sin(TWO_PI * 880.0 * t + 0.3)
        )
        hum.append(value)
    for offset in (1.0, 1.5, 3.0, 3.5, 5.0, 5.5):
        insert_at(hum, scale(click_burst(0.02, 500 + int(offset * 10), 2400.0, 8.0), 1.0), offset, 0.06)
    write_wav("Ambience", "ambient_machinery", make_loop(hum, fade), peak=0.42, loop=True)


if __name__ == "__main__":
    footsteps()
    cues()
    placement()
    ambience()
    count = sum(1 for _, _, files in os.walk(ROOT) for f in files if f.endswith(".wav"))
    print("Generated {} WAV cues under {}".format(count, ROOT))
