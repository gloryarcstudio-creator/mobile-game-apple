#!/usr/bin/env python3
"""Packs foliage_poses.json (8 wind poses of an 11x17 vertex grid per world, from the 1.7 source) into
Assets/Resources/Data/foliage_poses.bytes for fast loading in Unity.

Layout (little endian): int32 worldCount, then per world: uint8 nameLength, ASCII name,
8 * 374 float32 (x, y pairs, fractions of the painting, y measured from the top).

Usage: python3 tools/art/pack_foliage.py tools/art/foliage_poses.json Assets/Resources/Data/foliage_poses.bytes
"""
import json
import struct
import sys


def main(source, target):
    with open(source, encoding="utf-8") as handle:
        poses = json.load(handle)
    out = bytearray(struct.pack("<i", len(poses)))
    for name in sorted(poses):
        frames = poses[name]
        assert len(frames) == 8 and all(len(frame) == 374 for frame in frames), name
        encoded = name.encode("ascii")
        out += struct.pack("<B", len(encoded)) + encoded
        for frame in frames:
            out += struct.pack("<374f", *frame)
    with open(target, "wb") as handle:
        handle.write(out)
    print("packed", len(poses), "worlds,", len(out), "bytes")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
