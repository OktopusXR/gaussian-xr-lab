"""Inspect and uniformly sample vertex-only float32 Gaussian PLYs. No dependencies."""
import argparse
from pathlib import Path
import shutil

REQUIRED = {"x", "y", "z", "f_dc_0", "f_dc_1", "f_dc_2", "opacity",
            "scale_0", "scale_1", "scale_2", "rot_0", "rot_1", "rot_2", "rot_3"}

def header(f):
    lines = []
    while f.tell() < 65536:
        raw = f.readline(65536 - f.tell())
        if not raw:
            break
        line = raw.decode("ascii").strip()
        lines.append(line)
        if line == "end_header":
            break
    if not lines or lines[0] != "ply" or lines[-1] != "end_header" or "format binary_little_endian 1.0" not in lines:
        raise ValueError("Expected binary little-endian PLY")
    elements = [s.split() for s in lines if s.startswith("element ")]
    if len(elements) != 1 or len(elements[0]) != 3 or elements[0][1] != "vertex":
        raise ValueError("Expected one vertex element")
    count = int(elements[0][2])
    props = [s.split() for s in lines if s.startswith("property ")]
    if any(len(p) != 3 or p[1] != "float" for p in props):
        raise ValueError("Expected float32 properties only")
    names = [p[2] for p in props]
    if count <= 0 or len(set(names)) != len(names) or not REQUIRED.issubset(names):
        raise ValueError("Missing Gaussian attributes or invalid count")
    stride = 4 * len(names)
    start = f.tell()
    f.seek(0, 2)
    if f.tell() - start != count * stride:
        raise ValueError("Payload size mismatch")
    f.seek(start)
    return lines, count, stride, start

def sample(src, dst, limit):
    if limit <= 0:
        raise ValueError("Limit must be positive")
    if src.resolve() == dst.resolve():
        raise ValueError("Source and destination must differ")
    with src.open("rb") as f:
        lines, count, stride, start = header(f)
        target = min(count, limit)
        with dst.open("xb") as out:
            try:
                if target == count:
                    f.seek(0)
                    shutil.copyfileobj(f, out)
                else:
                    lines = [f"element vertex {target}" if s.startswith("element vertex ") else s for s in lines]
                    out.write(("\n".join(lines) + "\n").encode("ascii"))
                    for i in range(target):
                        index = (i * count) // target
                        f.seek(start + index * stride)
                        row = f.read(stride)
                        if len(row) != stride:
                            raise IOError("Short read")
                        out.write(row)
            except Exception:
                out.close()
                dst.unlink()
                raise
    return target

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="cmd", required=True)
    inspect = sub.add_parser("inspect")
    inspect.add_argument("source", type=Path)
    reduce = sub.add_parser("sample")
    reduce.add_argument("source", type=Path)
    reduce.add_argument("destination", type=Path)
    reduce.add_argument("--limit", type=int, default=150000)
    args = parser.parse_args()
    try:
        if args.cmd == "inspect":
            with args.source.open("rb") as f:
                _, count, stride, _ = header(f)
            print(f"{count:,} Gaussian splats; {stride} bytes per vertex")
        else:
            print(f"Wrote {sample(args.source, args.destination, args.limit):,} splats")
    except (ValueError, OSError) as exc:
        parser.exit(1, f"Error: {exc}\n")

if __name__ == "__main__":
    main()
