"""Original score and sound design for Shadow Dungeon. Requires Python + numpy.
No recordings, samples or compositions from third parties are used.
Run from any directory. WAV masters are imported by CampaignBuilder in Unity.
"""
from pathlib import Path
import json
import wave
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets" / "SprintDaniel" / "Audio"
SR = 44100
CATALOG = []


def hz(note):
    return 440.0 * 2 ** ((note - 69) / 12)


def envelope(t, duration, attack=.008, release=.08):
    return np.minimum(t / max(attack, .001), 1) * np.minimum(
        np.maximum(duration - t, 0) / max(release, .001), 1)


def instrument(note, duration, kind, rng):
    t = np.arange(round(duration * SR)) / SR
    f = hz(note)
    phase = 2 * np.pi * f * t
    if kind == "pluck":
        signal = (np.sin(phase) + .32 * np.sin(phase * 2) + .12 * np.sin(phase * 3))
        signal *= np.exp(-t * 4.5) * envelope(t, duration, .003, .1)
    elif kind == "bell":
        signal = np.sin(phase + 2.4 * np.exp(-t * 4) * np.sin(phase * 2.01))
        signal *= np.exp(-t * 2.2) * envelope(t, duration, .003, .15)
    elif kind == "pad":
        signal = (np.sin(phase + .012 * np.sin(2*np.pi*4*t)) +
                  .22 * np.sin(phase * 2.002) + .10 * np.sin(phase * 3.001))
        signal *= envelope(t, duration, .35, .65)
    elif kind == "strings":
        signal = sum(np.sin(phase * h + .025 * h * np.sin(2*np.pi*5*t)) / h**1.7
                     for h in range(1, 7))
        signal *= envelope(t, duration, .035, .18)
    else:
        signal = np.sin(phase) + .18 * np.sin(phase * 2)
        signal *= envelope(t, duration, .015, .1)
    return signal.astype(np.float32)


def put(track, start, sample, gain=1, pan=0):
    index = (np.arange(len(sample)) + round(start * SR)) % len(track)
    if track.ndim == 1:
        np.add.at(track, index, sample * gain)
    else:
        angle = (pan + 1) * np.pi / 4
        np.add.at(track[:, 0], index, sample * gain * np.cos(angle))
        np.add.at(track[:, 1], index, sample * gain * np.sin(angle))


def drum(kind, rng):
    duration = .38 if kind == "kick" else .19
    t = np.arange(round(SR * duration)) / SR
    noise = rng.normal(0, 1, len(t))
    if kind == "kick":
        phase = 2*np.pi*(44*t + 60*.035*(1-np.exp(-t/.035)))
        return (np.sin(phase)*np.exp(-t*14) + noise*.04*np.exp(-t*90)).astype(np.float32)
    if kind == "hat":
        return (np.diff(noise, prepend=0)*.2*np.exp(-t*50)).astype(np.float32)
    return ((np.sin(2*np.pi*125*t)*.35+noise*.16)*np.exp(-t*22)).astype(np.float32)


def save(name, signal, group):
    signal = np.asarray(signal, dtype=np.float32)
    signal = np.tanh(signal * 1.15)
    peak = float(np.max(np.abs(signal)))
    if peak > 0:
        signal *= (.82 if group == "Music" else .78) / peak
    pcm = np.round(signal * 32767).astype("<i2")
    folder = OUT / group
    folder.mkdir(parents=True, exist_ok=True)
    path = folder / (name + ".wav")
    with wave.open(str(path), "wb") as stream:
        stream.setnchannels(2 if signal.ndim == 2 else 1)
        stream.setsampwidth(2)
        stream.setframerate(SR)
        stream.writeframes(pcm.tobytes())
    CATALOG.append(dict(name=name, group=group, seconds=round(len(signal)/SR, 3),
                        peak=round(float(np.max(np.abs(signal))), 4),
                        rms=round(float(np.sqrt(np.mean(signal**2))), 4),
                        clipped=int(np.sum(np.abs(signal) >= 1)), bytes=path.stat().st_size))


# Original eight-note phrases, arranged over sixteen bars with a second ending.
PHRASES = [
    [12, -1, 15, 14, 12, 7, 10, -1],
    [7, 10, 12, -1, 15, 12, 10, 7],
    [8, -1, 12, 15, 17, 15, 12, -1],
    [10, 14, 12, 10, 7, -1, 5, 7],
    [12, 15, 19, -1, 17, 15, 14, 12],
    [10, -1, 7, 10, 12, 14, 10, -1],
    [8, 12, 15, 17, 15, 12, 10, 8],
    [7, 10, 14, 12, 10, 7, 12, -1],
]


def score(name, root, bpm, style, seed):
    rng = np.random.default_rng(seed)
    beat = 60 / bpm
    duration = 16 * 4 * beat
    track = np.zeros((round(duration * SR), 2), dtype=np.float32)
    # Minor tonic, VI, III and VII; different inversions keep the pad restrained.
    chords = [(0, 3, 7), (-4, 0, 3), (-9, -5, -2), (-2, 2, 5)]
    progression = [0, 0, 1, 1, 2, 2, 3, 3, 0, 1, 2, 3, 1, 3, 0, 0]
    intense = style in ("boss", "enraged")
    for bar in range(16):
        start = bar * 4 * beat
        chord = chords[progression[bar]]
        for j, interval in enumerate(chord):
            put(track, start, instrument(root+interval, 4*beat+.6, "pad", rng), .12, (j-1)*.55)
        for step in (range(8) if intense else (0, 2, 4, 6)):
            note = root - 12 + chord[(step//2) % 3]
            put(track, start+step*.5*beat, instrument(note, .45*beat, "bass", rng), .22 if intense else .13)
        phrase = PHRASES[(bar + (2 if style == "crypt" else 0)) % len(PHRASES)]
        for step, interval in enumerate(phrase):
            if interval < 0 or (style == "crypt" and step % 2 == 1):
                continue
            note = root + interval + (12 if style == "sanctuary" else 0)
            if bar >= 8 and step == 6:
                note += 3 if style != "crypt" else -2
            sound = "bell" if style in ("crypt", "sanctuary") else "strings" if intense else "pluck"
            put(track, start+step*.5*beat, instrument(note, beat*1.3, sound, rng),
                .13 if intense else .12, .25*np.sin(step+bar))
        for step in range(8):
            note = root + chord[step % 3] + 12
            if style == "crypt" and step % 2:
                continue
            put(track, start+step*.5*beat, instrument(note, .65*beat, "pluck", rng), .055, -.35)
        if style not in ("crypt", "sanctuary", "menu"):
            for step in (0, 2):
                put(track, start+step*beat, drum("kick", rng), .21 if intense else .12)
            for step in (1, 3):
                put(track, start+step*beat, drum("tom", rng), .15 if intense else .065, .15)
            for step in range(16 if style == "enraged" else 8):
                put(track, start+step*(.25 if style == "enraged" else .5)*beat,
                    drum("hat", rng), .065 if intense else .025, (-1 if step%2 else 1)*.4)
        elif bar % 2 == 0:
            put(track, start, drum("tom", rng), .04, -.25)
    # Circular stereo reflections preserve the musical tail across the loop seam.
    dry = track.copy()
    track[:, 0] += np.roll(dry[:, 1], round(beat*.75*SR))*.16
    track[:, 1] += np.roll(dry[:, 0], round(beat*1.5*SR))*.12
    save(name, track, "Music")


def effect(name, kind, seed):
    rng = np.random.default_rng(seed)
    duration = {"sword": .19, "hit": .16, "metal": .25, "death": .9, "unlock": 1.1,
                "potion": 1.0, "gem": 1.25, "chest": .75, "stone": .3,
                "rune": .65, "error": .35, "portal": 1.4, "dodge": .2,
                "warning": .6, "slam": .65, "wave": .8, "bossdeath": 2.8,
                "victory": 2.8, "defeat": 1.9, "ui": .1, "hurt": .3,
                "page": .25, "rest": 1.8}[kind]
    t = np.arange(round(duration*SR))/SR
    noise = rng.normal(0, 1, len(t))
    signal = np.zeros(len(t), dtype=np.float32)
    def tone(start, note, length, gain=.3, voice="bell"):
        put(signal, start, instrument(note, length, voice, rng), gain)
    if kind in ("sword", "dodge", "page"):
        # Band-limited air with a fast attack, then a light metallic overtone.
        f = np.fft.rfftfreq(len(noise), 1/SR)
        filt = np.exp(-((f-(1900 if kind=="sword" else 900))/1300)**2)
        air = np.fft.irfft(np.fft.rfft(noise)*filt, n=len(noise))
        signal += air*np.sin(np.pi*t/duration)**1.3*np.exp(-t*8)
        if kind=="sword":
            tone(.025, 91+seed%4, .15, .07)
    elif kind in ("hit", "metal", "hurt", "stone", "slam"):
        signal += noise*.25*np.exp(-t*(25 if kind!="slam" else 9))
        freq = 65 if kind in ("stone", "slam") else 105
        signal += np.sin(2*np.pi*(freq*t+2*(1-np.exp(-t*20))))*np.exp(-t*18)
        if kind=="metal":
            for note in (73, 85, 92):
                tone(0,note,.24,.13)
        if kind=="hurt":
            tone(.025,48,.25,.35,"bass")
    elif kind in ("death", "bossdeath", "portal"):
        sweep = 430*t-100*t*t/duration
        signal += (np.sin(2*np.pi*sweep)*.3+noise*.1)*envelope(t,duration,.03,.3)*np.exp(-t*1.4)
        for j,note in enumerate((74,69,62) if kind=="death" else (38,50,57,62)):
            tone(j*.12,note,min(duration-.1,duration-j*.12),.21,"pad")
        if kind=="bossdeath":
            signal += noise*.23*np.exp(-t*3)
    elif kind=="potion":
        signal += noise*.18*np.exp(-t*80)
        for j,note in enumerate((48,43,51)):
            tone(.12+j*.11,note,.17,.4,"bass")
        for j,note in enumerate((81,86,93)):
            tone(.45+j*.1,note,.4,.16)
    elif kind in ("unlock","gem","chest","rune","rest","victory","defeat"):
        notes = {"unlock":(62,69,74,77), "gem":(81,86,89,93),
                 "chest":(55,62,67), "rune":(74+seed%3*3,81+seed%3*3),
                 "rest":(62,65,69,74), "victory":(62,69,74,77,81,86),
                 "defeat":(62,57,53,50)}[kind]
        spacing = .13 if kind not in ("victory","defeat") else .23
        for j,note in enumerate(notes):
            tone(j*spacing,note,min(duration-j*spacing,.8),.3,"bell" if kind!="defeat" else "pad")
        if kind in ("unlock","chest"):
            signal += noise*.08*np.exp(-t*7)
    elif kind=="error":
        tone(0,58,.2,.4,"strings"); tone(.13,55,.2,.35,"strings")
    elif kind=="warning":
        tone(0,55,.5,.35,"strings"); tone(.12,67,.45,.22)
    elif kind=="wave":
        signal += np.sin(2*np.pi*(180*t+280*t*t))*.2*envelope(t,duration,.06,.25)
        tone(0,74,.75,.32)
    elif kind=="ui":
        tone(0,86,.09,.3)
    save(name,signal,"SFX")


def main():
    for args in (("menu",50,84,"menu",10), ("entrada",50,98,"entrance",20),
                 ("cripta",52,78,"crypt",30), ("santuario",57,88,"sanctuary",40),
                 ("boss",50,126,"boss",50), ("boss_enraged",50,126,"enraged",50)):
        score(*args)
    cues = {"espada_1":"sword","espada_2":"sword","espada_3":"sword",
            "impacto_1":"hit","impacto_2":"hit","impacto_metal":"metal","dano":"hurt",
            "muerte_sombra":"death","muerte_acechador":"death","muerte_custodio":"bossdeath",
            "desbloqueo":"unlock","pocion":"potion","cristal":"gem","llave":"chest",
            "cofre":"chest","piedra":"stone","placa":"stone","runa_1":"rune","runa_2":"rune",
            "runa_3":"rune","runa_error":"error","acertijo":"gem","portal":"portal",
            "esquiva":"dodge","aviso_acechador":"warning","aviso_custodio":"warning",
            "mandoble":"slam","onda_sello":"wave","victoria":"victory","derrota":"defeat",
            "ui_confirm":"ui","cerrada":"stone","pagina":"page","santuario":"rest"}
    for index,(name,kind) in enumerate(cues.items()):
        effect(name,kind,100+index)
    (OUT/"catalog.json").write_text(json.dumps(CATALOG,indent=2),encoding="utf-8")
    assert all(c["clipped"]==0 and c["rms"]>.005 for c in CATALOG)
    print(json.dumps({"tracks":6,"effects":len(cues),"bytes":sum(c["bytes"] for c in CATALOG),
                      "clipped_samples":sum(c["clipped"] for c in CATALOG)},indent=2))


if __name__ == "__main__":
    main()
