import struct
import tempfile
import unittest
from pathlib import Path
from ply_budget import REQUIRED, header, sample

class BudgetTest(unittest.TestCase):
    def test_sample_and_no_overwrite(self):
        with tempfile.TemporaryDirectory() as temp:
            src = Path(temp) / "a.ply"
            dst = Path(temp) / "b.ply"
            props = sorted(REQUIRED)
            text = "ply\nformat binary_little_endian 1.0\nelement vertex 10\n"
            text += "".join(f"property float {p}\n" for p in props) + "end_header\n"
            src.write_bytes(text.encode() + b"".join(struct.pack("<" + "f" * len(props), *([i] * len(props))) for i in range(10)))
            self.assertEqual(sample(src, dst, 4), 4)
            with dst.open("rb") as f:
                _, count, stride, _ = header(f)
                self.assertEqual(count, 4)
                self.assertEqual([struct.unpack("<f", f.read(stride)[:4])[0] for _ in range(count)], [0, 2, 5, 7])
            with self.assertRaises(FileExistsError):
                sample(src, dst, 3)
            with self.assertRaises(ValueError):
                sample(src, src, 3)

if __name__ == "__main__":
    unittest.main()
