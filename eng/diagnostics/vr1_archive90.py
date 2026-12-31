"""Contract, freeze and check for the single repetition of VR1. Usage: vr1_archive90.py contract|freeze|check"""
import csv, hashlib, io, json, pathlib, sys

ID = "vr1-point-kinetics-archive90"
CONTRACT, RETURNED = pathlib.Path(f"eng/{ID}-contract.json"), pathlib.Path(f"eng/{ID}-returned.json")
SOURCE, FROZEN = pathlib.Path("artifacts/m10-final-physical-reference-vr1"), pathlib.Path(f"eng/frozen-evidence/{ID}")
SOLVER = next(p.as_posix() for p in pathlib.Path("src").rglob("PointKineticsSolver.cs"))
PINS = [f"eng/contracts/{ID}.md", "eng/diagnostics/vr1_archive90.py", "eng/m10-final-physical-reference-vr1-contract.json", SOLVER,
        "tests/NuclearReactorSimulator.Simulation.Tests/Physics/Reactor/Neutronics/M10FinalPhysicalReferenceVr1PointKineticsBenchmarkTests.cs"]

def digest(path): return hashlib.sha256(pathlib.Path(path).read_bytes()).hexdigest().upper()
def write(path, value):
    with open(path, "x", encoding="utf-8", newline="\n") as f: f.write(json.dumps(value, indent=2) + "\n")
def authenticate():
    contract = json.loads(CONTRACT.read_text(encoding="utf-8"))
    for pin in contract["files"]: assert digest(pin["path"]) == pin["sha256"], "drift: " + pin["path"]

stage = sys.argv[1]
if stage == "contract":
    assert not SOURCE.exists(), "previous output present"
    write(CONTRACT, {"schema": ID + "-v1", "attempts": 1, "files": [{"path": p, "sha256": digest(p)} for p in PINS]})
elif stage == "freeze":
    authenticate()
    names = sorted(p.name for p in SOURCE.iterdir())
    assert len(names) == 10, names
    FROZEN.mkdir()
    for name in names: (FROZEN / name).write_bytes((SOURCE / name).read_bytes())
    write(RETURNED, {"schema": ID + "-returned-v1", "contract_sha256": digest(CONTRACT), "files": [{"file": n, "sha256": digest(FROZEN / n)} for n in names]})
elif stage == "check":
    authenticate()
    returned = json.loads(RETURNED.read_text(encoding="utf-8"))
    assert returned["contract_sha256"] == digest(CONTRACT)
    for entry in returned["files"]: assert digest(FROZEN / entry["file"]) == entry["sha256"], "drift: " + entry["file"]
    print((FROZEN / "09-vr1-assessment-summary.txt").read_text(encoding="utf-8-sig"))
else: raise SystemExit("unknown stage")
print("PASS", stage)
