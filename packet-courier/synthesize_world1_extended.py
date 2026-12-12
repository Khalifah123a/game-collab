import os
import math
import wave
import numpy as np

SAMPLE_RATE = 44100
RES_DIR = r"d:\unity\game-collab\packet-courier\Assets\Resources\Audio"
PREF_DIR = r"d:\unity\game-collab\packet-courier\Assets\_Prefabs\_GeneratedAudio"
os.makedirs(RES_DIR, exist_ok=True)
os.makedirs(PREF_DIR, exist_ok=True)

def note_freq(name):
    if not name or name == '-':
        return 0.0
    notes = ['C', 'C#', 'D', 'D#', 'E', 'F', 'F#', 'G', 'G#', 'A', 'A#', 'B']
    if name.startswith('Eb'): name = 'D#' + name[2:]
    if name.startswith('Bb'): name = 'A#' + name[2:]
    if name.startswith('Ab'): name = 'G#' + name[2:]
    if name.startswith('Db'): name = 'C#' + name[2:]
    if name.startswith('Gb'): name = 'F#' + name[2:]
    pitch = name[:-1]
    octave = int(name[-1])
    semi = notes.index(pitch)
    midi = (octave + 1) * 12 + semi
    return 440.0 * (2.0 ** ((midi - 69) / 12.0))

def adsr(length, a_sec, d_sec, s_lvl, r_sec):
    env = np.full(length, s_lvl, dtype=np.float32)
    na = min(length, max(1, int(a_sec * SAMPLE_RATE)))
    nd = min(length - na, max(1, int(d_sec * SAMPLE_RATE)))
    nr = min(length - na - nd, max(1, int(r_sec * SAMPLE_RATE)))
    env[:na] = np.linspace(0.0, 1.0, na, dtype=np.float32)
    if nd > 0:
        env[na:na+nd] = np.linspace(1.0, s_lvl, nd, dtype=np.float32)
    if nr > 0:
        env[length-nr:] = np.linspace(s_lvl, 0.0, nr, dtype=np.float32)
    return env

def synth_juno_pad(freqs, length, attack_sec=0.06, release_sec=0.18):
    """Warm, lush, zero-buzz stereo analog pad + Rhodes tine warmth."""
    t = np.arange(length, dtype=np.float32) / SAMPLE_RATE
    sig_l = np.zeros(length, dtype=np.float32)
    sig_r = np.zeros(length, dtype=np.float32)
    chorus_l = 0.0025 * np.sin(2.0 * np.pi * 0.85 * t)
    chorus_r = 0.0025 * np.cos(2.0 * np.pi * 0.85 * t)
    for idx, f in enumerate(freqs):
        # Additive band-limited warm wave (fundamental + soft 2nd & 3rd harmonics)
        p0 = 2.0 * np.pi * f * t
        p_l = 2.0 * np.pi * (f * 1.0018) * (t + chorus_l) + idx * 0.7
        p_r = 2.0 * np.pi * (f * 0.9982) * (t + chorus_r) + idx * 1.3
        w_l = np.sin(p0) * 0.55 + np.sin(p_l) * 0.45 + np.sin(p_l * 2.0) * 0.18 + np.sin(p_l * 3.0) * 0.06
        w_r = np.sin(p0) * 0.55 + np.sin(p_r) * 0.45 + np.sin(p_r * 2.0) * 0.18 + np.sin(p_r * 3.0) * 0.06
        sig_l += w_l / len(freqs)
        sig_r += w_r / len(freqs)
    env = adsr(length, attack_sec, 0.25, 0.82, release_sec)
    return sig_l * env, sig_r * env

def synth_rhodes_keys(freqs, length):
    """Velvety FM electric piano chord with gentle bell attack."""
    t = np.arange(length, dtype=np.float32) / SAMPLE_RATE
    out = np.zeros(length, dtype=np.float32)
    env = (1.0 - np.exp(-t * 140.0)) * np.exp(-t * 1.65)
    rel = min(length // 5, int(0.12 * SAMPLE_RATE))
    if rel > 0:
        env[-rel:] *= np.linspace(1.0, 0.0, rel, dtype=np.float32)
    for f in freqs:
        mod = np.sin(2.0 * np.pi * (f * 2.0) * t) * (0.55 * np.exp(-t * 11.0))
        tine = np.sin(2.0 * np.pi * (f * 4.0) * t) * (0.10 * np.exp(-t * 24.0))
        out += (np.sin(2.0 * np.pi * f * t + mod) + tine) / len(freqs)
    return out * env

def synth_silky_lead(freq, length, warm_oct=True):
    """Expressive, non-harsh singing synth lead (additive analog saw/triangle hybrid with delayed vibrato)."""
    if freq <= 0.0:
        return np.zeros(length, dtype=np.float32)
    t = np.arange(length, dtype=np.float32) / SAMPLE_RATE
    vib_on = np.clip((t - 0.09) / 0.12, 0.0, 1.0)
    vib = np.sin(2.0 * np.pi * 5.4 * t) * (freq * 0.0085) * vib_on
    phase = 2.0 * np.pi * np.cumsum(freq + vib) / SAMPLE_RATE
    # Warm harmonic series with roll-off (zero aliasing, zero shrill buzz)
    tone = (
        np.sin(phase) * 0.68
        + np.sin(phase * 2.0) * 0.28 * np.exp(-t * 1.5)
        + np.sin(phase * 3.0) * 0.14 * np.exp(-t * 2.5)
        + np.sin(phase * 4.0) * 0.06 * np.exp(-t * 4.0)
    )
    if warm_oct:
        tone += np.sin(phase * 0.5) * 0.22
    env = adsr(length, 0.015, 0.12, 0.78, 0.07)
    return tone * env

def synth_pluck_arp(freq, length):
    """Crisp, warm harp/marimba-like cyber pluck (never piercing)."""
    if freq <= 0.0:
        return np.zeros(length, dtype=np.float32)
    t = np.arange(length, dtype=np.float32) / SAMPLE_RATE
    mod = np.sin(2.0 * np.pi * (freq * 2.0) * t) * (0.42 * np.exp(-t * 19.0))
    body = np.sin(2.0 * np.pi * freq * t + mod) + np.sin(2.0 * np.pi * (freq * 0.5) * t) * 0.25
    env = (1.0 - np.exp(-t * 180.0)) * np.exp(-t * 7.2)
    return body * env

def synth_deep_bass(freq, length):
    """Warm, punchy analog Moog-style sub + low-mid bass."""
    if freq <= 0.0:
        return np.zeros(length, dtype=np.float32)
    t = np.arange(length, dtype=np.float32) / SAMPLE_RATE
    p = 2.0 * np.pi * freq * t
    filt_env = np.exp(-t * 10.0)
    raw = (
        np.sin(p) * 0.75
        + np.sin(p * 2.0) * (0.28 + 0.25 * filt_env)
        + np.sin(p * 3.0) * (0.10 + 0.18 * filt_env)
    )
    env = adsr(length, 0.008, 0.08, 0.68, 0.04)
    return np.tanh(raw * 1.25) * env

def synth_kick(length):
    t = np.arange(length, dtype=np.float32) / SAMPLE_RATE
    freq = 46.0 + 105.0 * np.exp(-t * 36.0)
    phase = 2.0 * np.pi * np.cumsum(freq) / SAMPLE_RATE
    body = np.sin(phase) * np.exp(-t * 12.5)
    thump = np.sin(2.0 * np.pi * 160.0 * t) * np.exp(-t * 85.0) * 0.25
    return np.tanh((body + thump) * 1.35)

def synth_snare_clean(length):
    t = np.arange(length, dtype=np.float32) / SAMPLE_RATE
    rng = np.random.default_rng(404)
    body = np.sin(2.0 * np.pi * 185.0 * t) * np.exp(-t * 26.0) * 0.55
    # Filtered warm noise tail (smoothed so it's never harsh static)
    raw_n = rng.uniform(-1.0, 1.0, length).astype(np.float32)
    smooth_n = np.convolve(raw_n, np.ones(4, dtype=np.float32) / 4.0, mode='same')
    tail = smooth_n * np.exp(-t * 21.0) * 0.52
    return np.tanh((body + tail) * 1.2)

def synth_hat_soft(length, open_hat=False):
    t = np.arange(length, dtype=np.float32) / SAMPLE_RATE
    rng = np.random.default_rng(707)
    n = rng.uniform(-1.0, 1.0, length).astype(np.float32)
    hp = np.diff(n, prepend=0.0)
    # Tame ultra-high harshness with 2-point average
    hp = 0.65 * hp + 0.35 * np.roll(hp, 1)
    decay = 14.0 if open_hat else 65.0
    return hp * np.exp(-t * decay) * 0.24

def apply_stereo_echo(left, right, delay_sec=0.24, feedback=0.25, wet=0.18):
    d = int(delay_sec * SAMPLE_RATE)
    ol = np.copy(left)
    or_ = np.copy(right)
    if d < len(left):
        for i in range(d, len(left)):
            ol[i] += right[i - d] * feedback
            if i >= d * 2:
                or_[i] += left[i - d * 2] * (feedback * 0.7)
    return left * (1.0 - wet) + ol * wet, right * (1.0 - wet) + or_ * wet

def save_wav(path, left, right):
    peak = max(float(np.max(np.abs(left))), float(np.max(np.abs(right))), 1e-5)
    l_norm = np.tanh((left / peak) * 1.12) * 0.86
    r_norm = np.tanh((right / peak) * 1.12) * 0.86
    li = np.clip(l_norm * 32767.0, -32768, 32767).astype(np.int16)
    ri = np.clip(r_norm * 32767.0, -32768, 32767).astype(np.int16)
    inter = np.empty(len(li) * 2, dtype=np.int16)
    inter[0::2] = li
    inter[1::2] = ri
    with wave.open(path, 'wb') as wf:
        wf.setnchannels(2)
        wf.setsampwidth(2)
        wf.setframerate(SAMPLE_RATE)
        wf.writeframes(inter.tobytes())
    print(f"Saved: {path} ({len(li)/SAMPLE_RATE:.1f}s)")

# =========================================================================
# 1. COMPOSE MAIN MENU BGM ("NEON DISPATCH TERMINAL" - 108 BPM, 24 Bars ~53s)
#    Immediate lush opening right at 0.0s with Rhodes, Juno Pad, Sub-Bass & Melody!
# =========================================================================
def compose_bgm_menu():
    print("Composing New Main Menu BGM (24 Bars, 108 BPM)...")
    bpm = 108.0
    beat_sec = 60.0 / bpm
    step_sec = beat_sec / 4.0
    bar_sec = beat_sec * 4.0
    total_bars = 24
    total_samples = int(total_bars * bar_sec * SAMPLE_RATE)
    bar_s = int(bar_sec * SAMPLE_RATE)
    step_s = int(step_sec * SAMPLE_RATE)

    mix_l = np.zeros(total_samples, dtype=np.float32)
    mix_r = np.zeros(total_samples, dtype=np.float32)

    def mix(buf, pos, pan=0.0, gain=1.0):
        if pos >= total_samples or len(buf) == 0:
            return
        end = min(total_samples, pos + len(buf))
        seg = buf[:end - pos]
        gl = gain * math.cos((pan + 1.0) * math.pi * 0.25)
        gr = gain * math.sin((pan + 1.0) * math.pi * 0.25)
        mix_l[pos:end] += seg * gl
        mix_r[pos:end] += seg * gr

    # Nostalgic Cyberpunk Progression: Dmaj9 -> E6 -> F#m9 -> C#m7
    chords = [
        ['D3', 'F#3', 'A3', 'C#4', 'E4'],
        ['E3', 'G#3', 'B3', 'C#4', 'F#4'],
        ['F#3', 'A3', 'C#4', 'E4', 'G#4'],
        ['C#3', 'E3', 'G#3', 'B3', 'E4']
    ]
    bass_notes = ['D2', 'E2', 'F#1', 'C#2']
    arp_seq = [
        ['A4', 'C#5', 'E5', 'F#5', 'E5', 'C#5', 'A4', 'F#4'],
        ['G#4', 'B4', 'E5', 'G#5', 'E5', 'B4', 'G#4', 'E4'],
        ['A4', 'C#5', 'E5', 'A5', 'G#5', 'E5', 'C#5', 'A4'],
        ['G#4', 'B4', 'C#5', 'E5', 'C#5', 'B4', 'G#4', 'E4']
    ]

    kick = synth_kick(int(0.24 * SAMPLE_RATE))
    snare = synth_snare_clean(int(0.26 * SAMPLE_RATE))
    hat_c = synth_hat_soft(int(0.08 * SAMPLE_RATE), False)
    hat_o = synth_hat_soft(int(0.18 * SAMPLE_RATE), True)

    for b in range(total_bars):
        p = b % 4
        b_pos = b * bar_s
        c_freqs = [note_freq(n) for n in chords[p]]

        # Lush stereo Juno Pad + Rhodes right from Beat 1 (0.0s)!
        pl, pr = synth_juno_pad(c_freqs, bar_s, attack_sec=0.04 if b == 0 else 0.10)
        end = min(total_samples, b_pos + bar_s)
        mix_l[b_pos:end] += pl[:end - b_pos] * 0.26
        mix_r[b_pos:end] += pr[:end - b_pos] * 0.26

        rh = synth_rhodes_keys(c_freqs, bar_s)
        mix(rh, b_pos, pan=-0.10, gain=0.28)

        # Gentle stereo pluck arpeggio (8th notes) right from Bar 1
        notes8 = arp_seq[p]
        for i, an in enumerate(notes8):
            apos = b_pos + i * (step_s * 2)
            abuf = synth_pluck_arp(note_freq(an), int(step_s * 2.4))
            mix(abuf, apos, pan=(-0.38 if i % 2 == 0 else 0.38), gain=0.20)

        # Warm Sub-Bass right from Bar 1 (sustained in Bars 0..3, rhythmic groove in Bars 4..23)
        bf = note_freq(bass_notes[p])
        if b < 4 or b >= 20:
            for half in (0, 8):
                bbuf = synth_deep_bass(bf, step_s * 8)
                mix(bbuf, b_pos + half * step_s, pan=0.0, gain=0.32)
        else:
            pattern = [(0, 3), (3, 3), (6, 2), (8, 3), (11, 3), (14, 2)]
            for st, dur in pattern:
                f_use = bf * (2.0 if st in (6, 14) else 1.0)
                bbuf = synth_deep_bass(f_use, dur * step_s)
                mix(bbuf, b_pos + st * step_s, pan=0.0, gain=0.34)

        # Smooth Synthwave Drum Groove (light pulse in Bars 0..3, full groove in Bars 4..21)
        if b < 4:
            # Soft heartbeat kick on 1 & gentle rim on 3 right from the opening
            mix(kick, b_pos, pan=0.0, gain=0.26)
            mix(hat_c, b_pos + 4 * step_s, pan=-0.2, gain=0.14)
            mix(kick, b_pos + 8 * step_s, pan=0.0, gain=0.22)
            mix(hat_o, b_pos + 12 * step_s, pan=0.2, gain=0.14)
        else:
            for s in range(16):
                spos = b_pos + s * step_s
                if s in (0, 6, 8):
                    mix(kick, spos, pan=0.0, gain=0.36)
                if s in (4, 12):
                    mix(snare, spos, pan=0.05, gain=0.28)
                if s % 2 == 0:
                    mix(hat_o if s == 14 else hat_c, spos, pan=-0.18, gain=0.18)

    # Opening Hook & Main Melody (starts right in Bar 0 so the opening is immediately musical!)
    # Format: (bar, step_16th, note_name, duration_16ths)
    menu_melody = [
        # Bars 0-3: Immediate Iconic Opening Hook
        (0, 0, 'A4', 6), (0, 6, 'B4', 2), (0, 8, 'C#5', 6), (0, 14, 'E5', 2),
        (1, 0, 'B4', 10), (1, 10, 'G#4', 6),
        (2, 0, 'A4', 6), (2, 6, 'C#5', 2), (2, 8, 'F#5', 6), (2, 14, 'E5', 2),
        (3, 0, 'C#5', 8), (3, 8, 'B4', 8),

        # Bars 4-7: Full Groove Verse Theme
        (4, 0, 'F#5', 6), (4, 6, 'E5', 2), (4, 8, 'C#5', 6), (4, 14, 'A4', 2),
        (5, 0, 'B4', 6), (5, 6, 'C#5', 2), (5, 8, 'E5', 8),
        (6, 0, 'F#5', 6), (6, 6, 'G#5', 2), (6, 8, 'A5', 6), (6, 14, 'F#5', 2),
        (7, 0, 'E5', 10), (7, 10, 'C#5', 6),

        # Bars 8-11: Soaring Answer Phrase
        (8, 0, 'A5', 6), (8, 6, 'G#5', 2), (8, 8, 'F#5', 4), (8, 12, 'E5', 4),
        (9, 0, 'G#5', 6), (9, 6, 'F#5', 2), (9, 8, 'E5', 8),
        (10, 0, 'F#5', 4), (10, 4, 'E5', 4), (10, 8, 'C#5', 4), (10, 12, 'A4', 4),
        (11, 0, 'B4', 6), (11, 6, 'C#5', 2), (11, 8, 'E5', 8),

        # Bars 16-19: Reprise Hook
        (16, 0, 'F#5', 6), (16, 6, 'E5', 2), (16, 8, 'C#5', 6), (16, 14, 'A4', 2),
        (17, 0, 'B4', 6), (17, 6, 'C#5', 2), (17, 8, 'E5', 8),
        (18, 0, 'A5', 6), (18, 6, 'G#5', 2), (18, 8, 'F#5', 4), (18, 12, 'E5', 4),
        (19, 0, 'C#5', 12), (19, 12, 'B4', 4),
    ]

    for b, st, n_name, dur in menu_melody:
        mpos = b * bar_s + st * step_s
        mlen = int(dur * step_s * 0.96)
        lead = synth_silky_lead(note_freq(n_name), mlen, warm_oct=True)
        mix(lead, mpos, pan=0.10, gain=0.25)

    mix_l, mix_r = apply_stereo_echo(mix_l, mix_r, delay_sec=beat_sec * 0.75, feedback=0.26, wet=0.20)
    save_wav(os.path.join(RES_DIR, "bgm_menu.wav"), mix_l, mix_r)
    save_wav(os.path.join(PREF_DIR, "bgm_menu.wav"), mix_l, mix_r)


# =========================================================================
# 2. COMPOSE WORLD 1 BGM ("LOCALHOST VELOCITY" - 124 BPM, 48 Bars ~93s)
#    Immediate Hero Riff & Melody from Bar 1 (0.0s)! Zero harsh noise/sirens!
# =========================================================================
def compose_bgm_world1():
    print("Composing New Extended World 1 BGM (48 Bars, 124 BPM, ~93s)...")
    bpm = 124.0
    beat_sec = 60.0 / bpm
    step_sec = beat_sec / 4.0
    bar_sec = beat_sec * 4.0
    total_bars = 48
    total_samples = int(total_bars * bar_sec * SAMPLE_RATE)
    bar_s = int(bar_sec * SAMPLE_RATE)
    step_s = int(step_sec * SAMPLE_RATE)

    mix_l = np.zeros(total_samples, dtype=np.float32)
    mix_r = np.zeros(total_samples, dtype=np.float32)

    def mix(buf, pos, pan=0.0, gain=1.0):
        if pos >= total_samples or len(buf) == 0:
            return
        end = min(total_samples, pos + len(buf))
        seg = buf[:end - pos]
        gl = gain * math.cos((pan + 1.0) * math.pi * 0.25)
        gr = gain * math.sin((pan + 1.0) * math.pi * 0.25)
        mix_l[pos:end] += seg * gl
        mix_r[pos:end] += seg * gr

    chords_lib = {
        'Em9':   ['E3', 'G3', 'B3', 'D4', 'F#4'],
        'Cmaj7': ['C3', 'E3', 'G3', 'B3', 'D4'],
        'D6':    ['D3', 'F#3', 'A3', 'B3', 'D4'],
        'Bm7':   ['B2', 'D3', 'F#3', 'A3', 'D4'],
        'Gmaj7': ['G2', 'B2', 'D3', 'F#3', 'B3'],
        'Am7':   ['A2', 'C3', 'E3', 'G3', 'C4'],
        'B7':    ['B2', 'D#3', 'F#3', 'A3', 'B3'],
    }
    bass_lib = {
        'Em9': 'E1', 'Cmaj7': 'C2', 'D6': 'D2', 'Bm7': 'B1',
        'Gmaj7': 'G1', 'Am7': 'A1', 'B7': 'B1'
    }
    arp_lib = {
        'Em9':   ['E4', 'G4', 'B4', 'D5', 'F#5', 'D5', 'B4', 'G4'],
        'Cmaj7': ['C4', 'E4', 'G4', 'B4', 'E5', 'B4', 'G4', 'E4'],
        'D6':    ['D4', 'F#4', 'A4', 'D5', 'F#5', 'D5', 'A4', 'F#4'],
        'Bm7':   ['B3', 'D4', 'F#4', 'A4', 'D5', 'A4', 'F#4', 'D4'],
        'Gmaj7': ['G3', 'B3', 'D4', 'F#4', 'B4', 'F#4', 'D4', 'B3'],
        'Am7':   ['A3', 'C4', 'E4', 'G4', 'C5', 'G4', 'E4', 'C4'],
        'B7':    ['B3', 'D#4', 'F#4', 'A4', 'B4', 'A4', 'F#4', 'D#4']
    }

    # 48-bar structure:
    # Bars 0-7:   Immediate Melodic Opening Hook & Action Groove (Em9 -> Cmaj7 -> D6 -> Bm7) x2
    # Bars 8-15:  Verse Theme A - High-Velocity Courier Run
    # Bars 16-23: Chorus Theme B - Sky Parkour Soaring Lift (Cmaj7 -> D6 -> Gmaj7 -> Em9 / Cmaj7 -> D6 -> B7 -> Em9)
    # Bars 24-31: Theme A2 - Synth Counterpoint & Octave Harmony
    # Bars 32-39: Melodic Bridge - Lush Rhodes & Crystal Arp Interlude (Am7 -> Bm7 -> Cmaj7 -> D6)
    # Bars 40-47: Grand Climax Chorus & Seamless Loop Resolution
    prog_A = ['Em9', 'Cmaj7', 'D6', 'Bm7', 'Em9', 'Cmaj7', 'D6', 'Gmaj7']
    prog_B = ['Cmaj7', 'D6', 'Gmaj7', 'Em9', 'Cmaj7', 'D6', 'B7', 'Em9']
    prog_C = ['Am7', 'Bm7', 'Cmaj7', 'D6', 'Am7', 'Bm7', 'Cmaj7', 'B7']

    bar_chords = prog_A + prog_A + prog_B + prog_A + prog_C + prog_B

    kick = synth_kick(int(0.22 * SAMPLE_RATE))
    snare = synth_snare_clean(int(0.25 * SAMPLE_RATE))
    hat_c = synth_hat_soft(int(0.07 * SAMPLE_RATE), False)
    hat_o = synth_hat_soft(int(0.16 * SAMPLE_RATE), True)

    for b in range(total_bars):
        cname = bar_chords[b]
        b_pos = b * bar_s
        c_freqs = [note_freq(n) for n in chords_lib[cname]]
        is_bridge = (32 <= b < 40)

        # 1. Warm Stereo Pad + Rhodes (starts at full rich presence on Bar 0!)
        pl, pr = synth_juno_pad(c_freqs, bar_s, attack_sec=0.03 if b == 0 else 0.08)
        end = min(total_samples, b_pos + bar_s)
        mix_l[b_pos:end] += pl[:end - b_pos] * 0.24
        mix_r[b_pos:end] += pr[:end - b_pos] * 0.24

        rh = synth_rhodes_keys(c_freqs, bar_s)
        mix(rh, b_pos, pan=-0.12, gain=0.25 if not is_bridge else 0.30)

        # 2. Sparkling Stereo Pluck Arpeggio
        anotes = arp_lib[cname]
        for i, an in enumerate(anotes):
            apos = b_pos + i * (step_s * 2)
            abuf = synth_pluck_arp(note_freq(an), int(step_s * 2.2))
            mix(abuf, apos, pan=(-0.40 if i % 2 == 0 else 0.40), gain=0.18 if not is_bridge else 0.23)

        # 3. Driving Bassline (starts right from Bar 0 Beat 1!)
        bf = note_freq(bass_lib[cname])
        if is_bridge:
            for half in (0, 8):
                mix(synth_deep_bass(bf, step_s * 8), b_pos + half * step_s, pan=0.0, gain=0.32)
        else:
            bass_pat = [(0, 3), (3, 3), (6, 2), (8, 3), (11, 3), (14, 2)]
            for st, dur in bass_pat:
                f_use = bf * (2.0 if st in (6, 14) else 1.0)
                mix(synth_deep_bass(f_use, dur * step_s), b_pos + st * step_s, pan=0.0, gain=0.35)

        # 4. Crisp Drum Groove (tight groove right from Bar 0!)
        for s in range(16):
            spos = b_pos + s * step_s
            if is_bridge:
                if s in (0, 8):
                    mix(kick, spos, pan=0.0, gain=0.30)
                if s == 8:
                    mix(snare, spos, pan=0.04, gain=0.24)
                if s % 4 == 0:
                    mix(hat_c, spos, pan=-0.18, gain=0.15)
            else:
                if s in (0, 6, 8, 14 if b % 4 == 3 else 0):
                    mix(kick, spos, pan=0.0, gain=0.38)
                if s in (4, 12):
                    mix(snare, spos, pan=0.05, gain=0.30)
                if s % 2 == 0:
                    mix(hat_o if s in (6, 14) else hat_c, spos, pan=-0.18, gain=0.18)

    # 5. Continuous Melodic Sections (Bar 0 right through Bar 47!)
    # Opening Hook (8 bars: 0..7)
    hook_8bars = [
        (0, 0, 'B4', 4), (0, 4, 'E5', 4), (0, 8, 'F#5', 4), (0, 12, 'G5', 4),
        (1, 0, 'F#5', 6), (1, 6, 'E5', 2), (1, 8, 'D5', 8),
        (2, 0, 'A4', 4), (2, 4, 'D5', 4), (2, 8, 'E5', 4), (2, 12, 'F#5', 4),
        (3, 0, 'D5', 6), (3, 6, 'B4', 2), (3, 8, 'F#4', 8),

        (4, 0, 'B4', 4), (4, 4, 'E5', 4), (4, 8, 'F#5', 4), (4, 12, 'A5', 4),
        (5, 0, 'G5', 6), (5, 6, 'F#5', 2), (5, 8, 'E5', 8),
        (6, 0, 'F#5', 4), (6, 4, 'G5', 4), (6, 8, 'A5', 4), (6, 12, 'F#5', 4),
        (7, 0, 'G5', 6), (7, 6, 'F#5', 2), (7, 8, 'E5', 8),
    ]

    # Verse Theme A (8 bars)
    verse_8bars = [
        (0, 0, 'E5', 6), (0, 6, 'F#5', 2), (0, 8, 'G5', 4), (0, 12, 'B5', 4),
        (1, 0, 'A5', 6), (1, 6, 'G5', 2), (1, 8, 'E5', 8),
        (2, 0, 'F#5', 6), (2, 6, 'G5', 2), (2, 8, 'A5', 4), (2, 12, 'F#5', 4),
        (3, 0, 'D5', 6), (3, 6, 'E5', 2), (3, 8, 'B4', 8),

        (4, 0, 'E5', 4), (4, 4, 'G5', 4), (4, 8, 'B5', 6), (4, 14, 'A5', 2),
        (5, 0, 'G5', 6), (5, 6, 'E5', 2), (5, 8, 'C5', 8),
        (6, 0, 'D5', 4), (6, 4, 'F#5', 4), (6, 8, 'A5', 4), (6, 12, 'B5', 4),
        (7, 0, 'G5', 10), (7, 10, 'F#5', 6),
    ]

    # Chorus Theme B (8 bars)
    chorus_8bars = [
        (0, 0, 'G5', 6), (0, 6, 'A5', 2), (0, 8, 'B5', 8),
        (1, 0, 'A5', 6), (1, 6, 'G5', 2), (1, 8, 'F#5', 4), (1, 12, 'D5', 4),
        (2, 0, 'G5', 6), (2, 6, 'F#5', 2), (2, 8, 'E5', 4), (2, 12, 'D5', 4),
        (3, 0, 'E5', 10), (3, 10, 'B4', 6),

        (4, 0, 'G5', 4), (4, 4, 'A5', 4), (4, 8, 'B5', 4), (4, 12, 'D6', 4),
        (5, 0, 'C6', 6), (5, 6, 'B5', 2), (5, 8, 'A5', 8),
        (6, 0, 'B5', 6), (6, 6, 'A5', 2), (6, 8, 'G5', 4), (6, 12, 'F#5', 4),
        (7, 0, 'E5', 12), (7, 12, 'D5', 4),
    ]

    # Bridge Theme C (8 bars)
    bridge_8bars = [
        (0, 0, 'E5', 8), (0, 8, 'C5', 8),
        (1, 0, 'D5', 8), (1, 8, 'B4', 8),
        (2, 0, 'G5', 6), (2, 6, 'F#5', 2), (2, 8, 'E5', 8),
        (3, 0, 'F#5', 10), (3, 10, 'D5', 6),
        (4, 0, 'E5', 6), (4, 6, 'G5', 2), (4, 8, 'A5', 8),
        (5, 0, 'B5', 6), (5, 6, 'A5', 2), (5, 8, 'F#5', 8),
        (6, 0, 'G5', 6), (6, 6, 'A5', 2), (6, 8, 'B5', 8),
        (7, 0, 'B5', 8), (7, 8, 'A5', 4), (7, 12, 'F#5', 4),
    ]

    sections = [
        (0, hook_8bars, 0.25),
        (8, verse_8bars, 0.26),
        (16, chorus_8bars, 0.28),
        (24, verse_8bars, 0.26),
        (32, bridge_8bars, 0.23),
        (40, chorus_8bars, 0.29),
    ]

    for start_bar, phrase, gain in sections:
        for b_off, st, n_name, dur in phrase:
            mpos = (start_bar + b_off) * bar_s + st * step_s
            mlen = int(dur * step_s * 0.95)
            lead = synth_silky_lead(note_freq(n_name), mlen, warm_oct=True)
            mix(lead, mpos, pan=0.10, gain=gain)

    mix_l, mix_r = apply_stereo_echo(mix_l, mix_r, delay_sec=beat_sec * 0.75, feedback=0.25, wet=0.18)
    save_wav(os.path.join(RES_DIR, "bgm_world1.wav"), mix_l, mix_r)
    save_wav(os.path.join(PREF_DIR, "bgm_world1.wav"), mix_l, mix_r)

if __name__ == '__main__':
    compose_bgm_menu()
    compose_bgm_world1()
