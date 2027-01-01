"""Makes the game's sound effects. Run from the repository root:

    python tools/make_sounds.py               makes all of them
    python tools/make_sounds.py shot_light    makes only the ones you name

Each sound is a list of samples between -1 and 1. Change the numbers, run it again, and Godot
picks up the new files.

The jump, hurt, pickup and empty weapon sounds are not made here. They are recordings, see game/sounds/CREDITS.md.
"""

import math
import random
import struct
import sys
import wave

RATE = 44100


def make(seconds, sample):
    """Calls sample(time, progress) for each point in the sound, with progress from 0 to 1."""
    count = int(seconds * RATE)
    return [sample(i / RATE, i / count) for i in range(count)]


def sweep(seconds, start, end, wave_shape=math.sin):
    """A tone that slides from one pitch to another."""
    phase = 0.0
    result = []
    for i in range(int(seconds * RATE)):
        progress = i / (seconds * RATE)
        phase += 2 * math.pi * start * (end / start) ** progress / RATE
        result.append(wave_shape(phase))
    return result


def square(phase):
    return 0.6 if math.sin(phase) >= 0 else -0.6


def noise(seconds, start, end):
    """Hiss without the pitches above a limit, which slides from start to end."""
    value = 0.0
    result = []
    for i in range(int(seconds * RATE)):
        limit = start * (end / start) ** (i / (seconds * RATE))
        value += (random.uniform(-1, 1) - value) * (1 - math.exp(-2 * math.pi * limit / RATE))
        result.append(value)
    return result


def fade(samples, speed):
    """Dies away. A higher speed makes a shorter, snappier sound."""
    return [s * math.exp(-speed * i / len(samples)) for i, s in enumerate(samples)]


def thin(samples, limit):
    """Removes the pitches below a limit, so the sound has no boom or thump."""
    value = 0.0
    result = []
    for s in samples:
        value += (s - value) * (1 - math.exp(-2 * math.pi * limit / RATE))
        result.append(s - value)
    return result


def soften(samples, limit):
    """Turns down the pitches above a limit, so the sound does not hiss."""
    value = 0.0
    result = []
    for s in samples:
        value += (s - value) * (1 - math.exp(-2 * math.pi * limit / RATE))
        result.append(value)
    return result


def crunch(samples, amount):
    """Overdrives the sound, which makes it harder and grittier."""
    return [math.tanh(s * amount) for s in samples]


def echo(samples, *echoes):
    """Adds quieter copies, given as (seconds later, volume)."""
    result = samples + [0.0] * int(max(delay for delay, _ in echoes) * RATE)
    for delay, volume in echoes:
        for i, s in enumerate(samples):
            result[i + int(delay * RATE)] += volume * s
    return result


def gunshot(seconds, brightness, thinness, snap, grit):
    """A sharp crack followed by a short, gritty tail that bounces off the walls."""
    crack = thin(noise(0.015, 18000, 9000), 1500)
    tail = thin(noise(seconds, brightness, brightness / 5), thinness)
    shot = crunch(mix((1.5, fade(crack, 4)), (1.0, fade(tail, snap))), grit)
    return echo(soften(soften(shot, brightness), brightness), (0.027, 0.25), (0.052, 0.12))


# How loud a real rocket launcher is, measured in a public domain recording of US Marines firing a
# SMAW: https://commons.wikimedia.org/wiki/File:Mk_153_Mod_2_SMAW_firing.webm (39.75 seconds in).
# Each row is a time in seconds, then the loudness in decibels of each pitch range in LAUNCH_PITCHES. The camera missed
# the deep end, so the sound below adds some back.
LAUNCH_PITCHES = [(40, 120), (120, 300), (300, 800), (800, 2000), (2000, 5000), (5000, 12000)]
LAUNCH_LEVELS = [
    (0.005, -64, -51, -29, -20, -19, -13),
    (0.015, -57, -39, -24, -16, -18, -17),
    (0.025, -49, -38, -21, -17, -20, -23),
    (0.040, -41, -32, -22, -22, -25, -25),
    (0.065, -43, -27, -20, -22, -29, -28),
    (0.100, -46, -28, -20, -23, -31, -30),
    (0.160, -41, -25, -20, -26, -35, -33),
    (0.250, -49, -31, -28, -24, -30, -33),
    (0.375, -50, -35, -35, -33, -37, -40),
    (0.525, -55, -44, -46, -44, -39, -42),
    (0.900, -75, -70, -70, -70, -70, -75),
]


# The same for a demolition charge, from a public domain US Army video of a training range:
# https://www.dvidshub.net/video/342953 (77.09 seconds in).
BLAST_PITCHES = [(20, 60), (60, 120), (120, 300), (300, 800), (800, 2000), (2000, 5000), (5000, 12000)]
BLAST_LEVELS = [
    (0.005, -25, -12, -4, -8, -13, -20, -36),
    (0.015, -13, -3, -6, -8, -18, -22, -34),
    (0.025, -7, -6, -7, -3, -10, -18, -32),
    (0.040, -9, -8, -7, -11, -21, -32, -50),
    (0.065, -5, -8, -6, -16, -29, -43, -57),
    (0.100, -10, -9, -10, -20, -33, -47, -62),
    (0.150, -17, -11, -12, -23, -38, -53, -67),
    (0.215, -22, -19, -15, -26, -44, -57, -70),
    (0.300, -24, -19, -18, -29, -47, -60, -71),
    (0.425, -25, -20, -21, -32, -50, -62, -71),
    (0.600, -30, -25, -26, -39, -53, -64, -72),
    (0.850, -33, -28, -30, -42, -55, -66, -72),
    (1.200, -50, -48, -50, -62, -75, -80, -80),
]


def level_at(levels, time, column):
    """The measured loudness at a time, sliding evenly between the rows."""
    before = levels[0]
    for row in levels:
        if row[0] >= time:
            part = (time - before[0]) / (row[0] - before[0]) if row[0] > before[0] else 0
            return before[column] + (row[column] - before[column]) * max(0, part)
        before = row
    return before[column]


def like_recording(pitches, levels, extra, grit):
    """New noise that follows measured levels. extra adds decibels to each pitch range."""
    layers = []
    for column, ((low, high), more) in enumerate(zip(pitches, extra, strict=True), start=1):
        layer = [random.uniform(-1, 1) for _ in range(int(levels[-1][0] * RATE))]
        layer = soften(soften(thin(thin(layer, low), low), high), high)
        even = math.sqrt(len(layer) / sum(s * s for s in layer))
        layers.append((even, [s * 10 ** ((level_at(levels, i / RATE, column) + more) / 20) for i, s in enumerate(layer)]))
    return crunch(mix(*layers), grit)


def gravel(pebbles, seconds, low, high):
    """A few tiny stones rattling, each quieter than the one before."""
    result = [0.0] * int((seconds + 0.02) * RATE)
    for pebble in range(pebbles):
        start = int(seconds * RATE * (pebble / pebbles) ** 1.5)
        tick = fade(soften(thin(noise(0.012, high, low), low), high), random.uniform(5, 9))
        volume = 0.75**pebble * random.uniform(0.6, 1)
        for i, s in enumerate(tick):
            result[start + i] += volume * s
    return result


def mix(*parts):
    """Plays several (volume, samples) at the same time."""
    length = max(len(samples) for _, samples in parts)
    return [sum(v * s[i] for v, s in parts if i < len(s)) for i in range(length)]


def notes(pitches, seconds):
    return [s for pitch in pitches for s in fade(sweep(seconds, pitch, pitch, square), 3)]


def recording(name):
    """Reads one of the recordings in game/sounds, so it can be used in another sound."""
    with wave.open(f"game/sounds/{name}.wav") as file:
        data = file.readframes(file.getnframes())
    return [s / 32768 for s in struct.unpack(f"<{len(data) // 2}h", data)]


def later(seconds, samples):
    return [0.0] * int(seconds * RATE) + samples


def faster(speed, samples):
    """Plays the samples faster, which also makes them a bit higher."""
    return [samples[int(i * speed)] for i in range(int(len(samples) / speed))]


def save(name, samples, volume=0.8):
    if len(sys.argv) > 1 and name not in sys.argv[1:]:
        return

    # Even out the volume, and fade the ends so they do not click.
    peak = max(abs(s) for s in samples)
    edge = int(0.003 * RATE)
    count = len(samples)
    data = bytearray()
    for i, s in enumerate(samples):
        ends = min(1, (i + 1) / 40, (count - i) / edge)
        data += struct.pack("<h", int(32767 * volume * ends * s / peak))
    with wave.open(f"game/sounds/{name}.wav", "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes(bytes(data))


def save_variant(name, make_samples, volume=0.8):
    """Saves another version of a sound, without changing the noise in the sounds after it."""
    state = random.getstate()
    save(name, make_samples(), volume)
    random.setstate(state)


random.seed(1)
save("shot_light", gunshot(0.22, brightness=2200, thinness=250, snap=8, grit=8))
save("shot_heavy", gunshot(0.12, brightness=1500, thinness=160, snap=7, grit=12))
save("rocket_launch", like_recording(LAUNCH_PITCHES, LAUNCH_LEVELS, extra=[8, 8, 0, 0, 0, 0], grit=2))
save_variant("explosion_far", lambda: like_recording(BLAST_PITCHES, BLAST_LEVELS, extra=[0, 0, 0, 0, 0, 0, 0], grit=1))
save_variant(
    "explosion_huge",
    lambda: like_recording(BLAST_PITCHES, BLAST_LEVELS, extra=[4, 4, 4, 9, 14, 18, 22], grit=5),
    volume=0.42,
)
save("explosion", like_recording(BLAST_PITCHES, BLAST_LEVELS, extra=[0, 0, 2, 6, 12, 16, 20], grit=1.5))
save_variant("dirt_hit_long", lambda: gravel(pebbles=9, seconds=0.11, low=1200, high=4500))
save("dirt_hit", gravel(pebbles=5, seconds=0.06, low=900, high=3500))
save("rope_throw", mix((1.0, fade(noise(0.2, 8000, 2000), 5)), (0.1, fade(sweep(0.2, 400, 900), 3))))
save("rope_attach", mix((0.7, fade(sweep(0.09, 1100, 700), 7)), (0.5, fade(noise(0.09, 6000, 2000), 9))))
save("death", mix((0.6, fade(sweep(0.7, 420, 55, square), 3)), (0.6, fade(noise(0.7, 3000, 200), 4))))
save("respawn", fade(sweep(0.35, 200, 800), 2))
save("win", notes([523, 659, 784, 1047, 784, 1047], 0.14))

# A deep bang, and then the real pump that also plays for a pickup.
shotgun_bang = mix(
    (1.0, gunshot(0.4, brightness=1900, thinness=90, snap=6, grit=14)),
    (0.9, fade(sweep(0.25, 130, 45), 5)),
)
save("shot_shotgun", mix((1.0, shotgun_bang), (0.5, later(0.28, recording("pickup_1")))))
save("grenade_throw", fade(soften(thin(noise(0.18, 2500, 900), 400), 2500), 3))
save("grenade_bounce", mix(
    (0.5, fade(sweep(0.09, 1900, 1800), 8)),
    (0.3, fade(sweep(0.09, 3100, 3000), 10)),
    (0.8, fade(noise(0.05, 1500, 500), 8)),
))
save("mine_drop", mix((0.8, fade(noise(0.08, 1200, 300), 7)), (0.5, later(0.05, fade(sweep(0.04, 2400, 1600), 6)))))
save("mine_armed", fade(sweep(0.07, 1500, 1500), 1) + [0.0] * int(0.05 * RATE) + fade(sweep(0.09, 2000, 2000), 2))

# The same idea, but deeper and longer. The pump comes at the end of the two second reload.
heavy_bang = mix(
    (1.0, gunshot(0.7, brightness=1500, thinness=50, snap=5, grit=18)),
    (1.2, fade(sweep(0.45, 105, 32), 4)),
)
save("shot_heavy_shotgun", mix((1.0, heavy_bang), (0.5, later(1.5, recording("pickup_2")))))

# A shovel pushed into the ground: a scrape that rises and falls, then a few loose stones.
for number in (1, 2, 3):
    scrape = soften(thin(noise(0.16, 2600, 1200), 350), 2600)
    scrape = [s * math.sin(math.pi * i / len(scrape)) for i, s in enumerate(scrape)]
    save(f"dig_{number}", mix((1.0, scrape), (0.35, later(0.09, gravel(pebbles=6, seconds=0.12, low=700, high=2800)))))

# Two soft bells, the second one higher, so it is easy to tell from picking up a weapon.
low_bell = mix((1.0, fade(sweep(0.4, 660, 660), 5)), (0.25, fade(sweep(0.4, 1320, 1320), 8)))
high_bell = mix((1.0, fade(sweep(0.5, 990, 990), 5)), (0.25, fade(sweep(0.5, 1980, 1980), 8)))
save("heal", mix((0.7, low_bell), (0.7, later(0.11, high_bell))))

# A hollow "thoonk" from the wide barrel of a grenade launcher, and then the drum clicks round.
thoonk = mix(
    (1.0, fade(sweep(0.3, 210, 75), 6)),
    (0.5, fade(sweep(0.18, 420, 190), 8)),
    (0.9, fade(soften(thin(noise(0.2, 2400, 500), 150), 2400), 7)),
)
click = mix((0.5, fade(noise(0.03, 7000, 3000), 6)), (0.4, fade(sweep(0.03, 2100, 1500), 6)))
save("cluster_launch", mix((1.0, crunch(thoonk, 2)), (0.3, later(0.32, click)), (0.3, later(0.4, click))))

# A crack of electricity with a thump under it, and a hum that slides down as the rail gun loses its charge.
crack = crunch(fade(thin(noise(0.12, 15000, 5000), 1200), 6), 3)
hum = [a * (0.6 + 0.4 * b) for a, b in zip(sweep(0.7, 1500, 130, square), sweep(0.7, 90, 45), strict=True)]
save("shot_rail", mix(
    (1.0, crack),
    (0.9, fade(sweep(0.25, 170, 45), 5)),
    (0.45, fade(soften(hum, 3500), 5)),
    (0.25, fade(sweep(0.5, 5200, 700), 6)),
))

# The magazine clicks out, a new one clicks in, and then the slide is pulled back.
magazine = recording("empty_click")
slide = faster(1.2, recording("pickup_1"))
save("reload", mix((0.6, magazine), (0.8, later(0.15, magazine)), (0.7, later(0.31, slide))))

# Thin and short, since it fires twenty times a second.
save("shot_uzi", gunshot(0.09, brightness=2700, thinness=420, snap=8, grit=8))

# A hard crack that rolls away over the hills.
sniper_shot = mix((1.0, gunshot(0.35, brightness=3200, thinness=180, snap=7, grit=14)), (0.8, fade(sweep(0.2, 190, 55), 6)))
save("shot_sniper", mix((1.0, sniper_shot), (0.35, later(0.12, fade(soften(noise(0.8, 1400, 250), 900), 4)))))

# The boom of a big revolver.
save("shot_magnum", mix(
    (1.0, gunshot(0.5, brightness=1700, thinness=70, snap=6, grit=16)),
    (1.1, fade(sweep(0.3, 150, 42), 5)),
))

# A soft puff of air, and then a wet lump of dirt that lands.
puff = fade(soften(noise(0.16, 1800, 400), 1500), 5)
save("shot_dirt", mix((1.0, fade(sweep(0.16, 240, 90), 6)), (0.9, puff)))
thud = fade(sweep(0.16, 130, 55), 6)
save("dirt_added", mix((1.0, thud), (0.6, gravel(pebbles=9, seconds=0.16, low=400, high=1800))))

# Quick bells climbing up a chord, with a rush of air under them.
climb = [(0.6, later(0.07 * i, fade(sweep(0.4, pitch, pitch), 7))) for i, pitch in enumerate((523, 659, 784, 1047, 1319))]
save("power_up", mix(*climb, (0.25, fade(soften(sweep(0.5, 200, 900, square), 1800), 4))))

# A knock on a hollow wooden box.
save("crate_hit", mix((1.0, fade(sweep(0.09, 430, 250), 7)), (0.5, fade(noise(0.05, 3500, 900), 8))))

# The box gives way with a crack, and then the pieces rattle down.
planks = [
    (0.6, later(at, mix((1.0, fade(sweep(0.07, pitch, pitch * 0.6), 7)), (0.6, fade(noise(0.05, 4000, 1000), 8)))))
    for at, pitch in ((0.0, 380), (0.07, 520), (0.15, 330), (0.24, 450), (0.36, 290))
]
split = crunch(fade(thin(noise(0.2, 5000, 900), 250), 6), 2)
save("crate_break", mix((1.0, split), (0.8, fade(sweep(0.22, 170, 60), 5)), *planks))

# A dry shot, and a bullet that whines away from a stone.
save("shot_ricochet", mix(
    (1.0, gunshot(0.18, brightness=2600, thinness=320, snap=8, grit=9)),
    (0.2, fade(sweep(0.12, 1400, 900), 6)),
))
for number, (start, end) in enumerate(((2900, 1300), (2300, 1500), (3400, 1700)), start=1):
    whine = [a * (0.7 + 0.3 * b) for a, b in zip(sweep(0.28, start, end), sweep(0.28, 38, 26), strict=True)]
    save(f"ricochet_{number}", mix((0.6, fade(whine, 5)), (0.7, fade(noise(0.02, 9000, 4000), 6))))

# A fat electric "pew". Each bounce is a short buzz, and a hit is a crackling thump.
buzz = [a * (0.5 + 0.5 * b) for a, b in zip(sweep(0.45, 1700, 160, square), sweep(0.45, 120, 60), strict=True)]
save("shot_zapper", mix((0.8, fade(soften(buzz, 4000), 4)), (0.7, fade(sweep(0.3, 220, 60), 5)), (0.4, fade(noise(0.08, 9000, 3000), 6))))
spark = [a * (0.5 + 0.5 * b) for a, b in zip(sweep(0.12, 900, 1500, square), sweep(0.12, 140, 140), strict=True)]
save("zap_bounce", mix((0.8, fade(soften(spark, 4500), 5)), (0.3, fade(noise(0.04, 9000, 4000), 6))))
crackle = [s if random.random() < 0.5 else 0.0 for s in noise(0.4, 12000, 4000)]
save("zap_hit", mix(
    (1.0, fade(sweep(0.35, 160, 40), 5)),
    (0.7, fade(crunch(crackle, 3), 5)),
    (0.4, fade(soften(sweep(0.35, 1200, 120, square), 3500), 5)),
))

# A handful of metal balls that leave the hand, and one that lands on its spikes.
clinks = [
    (random.uniform(0.3, 0.6), later(0.022 * i, fade(sweep(0.05, pitch, pitch * 0.97), 8)))
    for i, pitch in enumerate((3100, 2600, 3500, 2900, 3900, 2400, 3300))
]
save("spikes_throw", mix((1.0, fade(soften(thin(noise(0.2, 3000, 900), 400), 2800), 4)), *clinks))
save("spike_land", mix((0.6, fade(sweep(0.05, 2700, 2500), 8)), (1.0, fade(noise(0.05, 2200, 600), 7))))

# A short breath of fire. The flamethrower plays a new one for each flame, and together they roar.
roar = soften(thin(noise(0.32, 2600, 900), 90), 1900)
flicker = [0.75 + 0.25 * a for a in soften(noise(0.32, 60, 40), 60)]
save("shot_flame", [
    a * b * math.sin(math.pi * i / len(roar)) ** 1.5 for i, (a, b) in enumerate(zip(roar, flicker, strict=True))
])

# A softer launch than the bazooka's, with two beeps from the seeker and a long hiss as the rocket leaves.
beep = fade(sweep(0.07, 1900, 1900), 2)
hiss = fade(soften(thin(noise(0.8, 5000, 1400), 250), 4200), 3)
save("homing_launch", mix(
    (0.9, crunch(fade(sweep(0.3, 190, 60), 5), 2)),
    (0.8, hiss),
    (0.22, beep),
    (0.22, later(0.11, beep)),
))

# A worm that lands too hard: a deep thud with a slap and some gravel.
save("land_hard", mix(
    (1.0, fade(sweep(0.2, 150, 45), 5)),
    (0.6, fade(noise(0.07, 1800, 300), 7)),
    (0.4, later(0.03, gravel(pebbles=6, seconds=0.12, low=400, high=1800)))))

# A shield that takes a hit: a short glassy ping. When it breaks, it slides down and shatters.
save("shield_hit", mix(
    (0.6, fade(sweep(0.16, 1500, 1100), 6)),
    (0.4, fade(sweep(0.12, 2270, 1700), 8)),
    (0.3, fade(thin(noise(0.03, 7000, 3000), 1500), 6))))
save("shield_break", mix(
    (0.8, fade(sweep(0.4, 1400, 160), 4)),
    (0.5, fade(sweep(0.35, 2100, 260), 5)),
    (0.5, fade(thin(noise(0.35, 8000, 1500), 1200), 6))))

# A soft hum that rises when the shield starts to come back.
hum = sweep(0.7, 220, 660)
save("shield_charge", [
    (0.7 * low + 0.3 * high) * math.sin(math.pi * i / len(hum))
    for i, (low, high) in enumerate(zip(hum, sweep(0.7, 440, 1320), strict=True))
])

# A blowgun: a short puff of air with a small thump.
save("shot_dart", mix(
    (0.9, fade(thin(noise(0.14, 4500, 900), 500), 6)),
    (0.6, fade(sweep(0.07, 420, 160), 6))))

# A poison grenade: a dull pop, then gas that hisses out.
gas = soften(thin(noise(1.4, 5200, 2200), 900), 4200)
save("poison_cloud", mix(
    (0.8, fade(sweep(0.16, 210, 60), 5)),
    (0.5, fade(noise(0.1, 2500, 500), 6)),
    (0.8, later(0.05, fade(gas, 3)))))

# An AK-47: deeper and louder than the light machine gun, with a hard crack first.
save("shot_ak", mix(
    (1.0, gunshot(0.26, brightness=1900, thinness=110, snap=6, grit=14)),
    (0.8, fade(sweep(0.14, 170, 55), 5))))

# The Desert Eagle: like the revolver, but deeper, with a heavy punch in the end.
save("shot_eagle", mix(
    (1.0, gunshot(0.6, brightness=1400, thinness=55, snap=5, grit=20)),
    (1.3, fade(sweep(0.4, 120, 32), 4))))

# The Winchester: a dry crack, and then the lever that goes down and up. It must be over before the next shot.
save("shot_winchester", mix(
    (1.0, gunshot(0.32, brightness=2300, thinness=120, snap=7, grit=14)),
    (0.9, fade(sweep(0.18, 180, 60), 6)),
    (0.55, later(0.2, faster(1.5, recording("pickup_1"))))))

# A mini rocket: a short "fwip" that rises as it leaves its tube. Eight of them follow each other closely.
save("mini_launch", mix(
    (1.0, fade(soften(thin(noise(0.24, 1500, 6500), 500), 6000), 4)),
    (0.6, fade(sweep(0.12, 260, 110), 6)),
    (0.2, fade(sweep(0.2, 700, 1900), 4))))

# The clock on the explosives. Short, since the last beeps follow each other closely.
save("beep", fade(sweep(0.06, 1250, 1250, square), 2))

# The Gauss gun: a deep electric thump as the coils let go of the slug, and a hum that dies out.
coils = [a * (0.5 + 0.5 * b) for a, b in zip(sweep(0.6, 420, 60, square), sweep(0.6, 70, 30), strict=True)]
save("shot_gauss", mix(
    (1.3, crunch(fade(sweep(0.4, 150, 30), 4), 2)),
    (0.6, fade(thin(noise(0.1, 9000, 2500), 700), 7)),
    (0.45, fade(soften(coils, 1800), 4))))

# The grasshopper: a springy "boing" that slides up while it wobbles.
wobble = sweep(0.4, 28, 16)
spring = [a * (0.55 + 0.45 * b) for a, b in zip(sweep(0.4, 190, 520), wobble, strict=True)]
save("boing", mix((1.0, fade(spring, 4)), (0.35, fade(sweep(0.4, 380, 1040), 6))))

# Napalm: a dull pop, and then a big "whoosh" as everything catches fire.
whoosh = soften(thin(noise(1.1, 900, 3200), 80), 2200)
save("napalm_burst", mix(
    (0.9, fade(sweep(0.25, 160, 45), 5)),
    (1.0, [a * math.sin(math.pi * (i / len(whoosh)) ** 0.45) for i, a in enumerate(whoosh)])))

# The fire on the ground: a low rumble with small cracks at odd times. It is played over and over while something burns.
rumble = soften(noise(2.0, 500, 500), 350)
cracks = [0.0] * len(rumble)
for number in range(34):
    start = (number * 7919 % 1900) / 1000 * RATE
    for i, a in enumerate(fade(thin(noise(0.012 + number % 4 * 0.006, 7000, 3000), 1200), 6)):
        cracks[int(start) + i] += a * (0.4 + number % 3 * 0.3)
edges = [min(1, i / 400, (len(rumble) - i) / 400) for i in range(len(rumble))]
save("fire_crackle", [(0.7 * a + 0.8 * b) * c for a, b, c in zip(rumble, cracks, edges, strict=True)])

# Gas that explodes: a deep "whoomp" that swells for a moment before it lets go, with a rush of air on top.
rush = soften(thin(noise(1.0, 600, 1800), 50), 1300)
save("gas_explosion", mix(
    (1.0, [a * min(1, i / RATE / 0.07) * math.exp(-4 * i / len(rush)) for i, a in enumerate(rush)]),
    (1.4, [a * min(1, i / RATE / 0.05) for i, a in enumerate(fade(sweep(0.8, 95, 28), 4))])))

# Falling into water: a slap on the surface, a rush of drops, and bubbles that come up a moment later.
bubbles = [
    (0.35, later(at, fade(sweep(0.07, pitch, pitch * 1.8), 4)))
    for at, pitch in ((0.1, 420), (0.17, 560), (0.22, 380), (0.3, 640))]
save("splash", mix(
    (0.7, fade(sweep(0.12, 240, 90), 5)),
    (1.0, fade(soften(thin(noise(0.45, 5000, 900), 350), 3000), 5)),
    *bubbles))

# A shot that goes into water: a short "plip".
save("small_splash", mix(
    (0.7, fade(sweep(0.08, 500, 1100), 5)),
    (0.6, fade(soften(thin(noise(0.12, 5000, 1500), 500), 3500), 6))))

# Water on lava: a sharp hiss that dies down slowly. It is played again for as long as the water boils.
steam = thin(noise(1.1, 9000, 5000), 2200)
save("hiss", [0.8 * a * min(1, i / RATE / 0.03) * (1 - i / len(steam)) ** 1.5 for i, a in enumerate(steam)])

# Falling into lava: a heavy, thick "blub" and a short sizzle.
blubs = [(0.7, later(at, fade(sweep(0.14, pitch, pitch * 1.6), 4))) for at, pitch in ((0.08, 95), (0.24, 120), (0.38, 80))]
save("lava_splash", mix(
    (1.0, fade(sweep(0.25, 130, 50), 5)),
    (0.35, fade(thin(noise(0.6, 7000, 3500), 1800), 4)),
    *blubs))
