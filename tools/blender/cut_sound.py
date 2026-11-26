"""
Cuts, fades and converts a sound with Blender's audio library (aud), headless:

    blender -b --factory-startup -P tools/blender/cut_sound.py -- <in> <out.wav> <start_s> <end_s> [fade_s] [gain]

Used for the few authored clips in Sandflip, so no extra Python audio packages are needed. Output is mono
22.05 kHz 16-bit WAV, the same rate as the procedural sounds.
"""
import sys

import aud

args = sys.argv[sys.argv.index("--") + 1:]
src, dst, start, end = args[0], args[1], float(args[2]), float(args[3])
fade = float(args[4]) if len(args) > 4 else 0.03
gain = float(args[5]) if len(args) > 5 else 1.0

sound = aud.Sound(src).rechannel(1).resample(22050, False).limit(start, end)
length = end - start
sound = sound.fadein(0.0, min(0.004, length / 4)).fadeout(max(0.0, length - fade), fade).volume(gain)
sound.write(dst, rate=22050, channels=aud.CHANNELS_MONO, format=aud.FORMAT_S16,
            container=aud.CONTAINER_WAV, codec=aud.CODEC_PCM)
print(f"[cut_sound] {src} [{start:.3f}-{end:.3f}] -> {dst}")
