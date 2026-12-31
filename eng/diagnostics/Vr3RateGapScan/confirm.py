# After trial 83: the solver's own step formula, 12 h at 10 ms, at the worst rate gap found by scan.py. The first line
# must give back the value recorded in trial 83. Diagnosis only; standard library only.
import math
from concurrent.futures import ProcessPoolExecutor

GI, GX, LI, LX, BURN, H = 0.0639, 0.00237, 2.87e-5, 2.09e-5, 1.325e-4, 0.01

def run(case):
    gap, drift = case                       # drift: relative change of flux applied once per second, up and down
    level = (LI - LX + gap) / BURN
    iodine, xenon = GI / LI, (GI + GX) / (LX + BURN)
    for second in range(12 * 3600):
        n = level * (1 + drift * math.sin(second / 60))
        source, direct, removal = GI * n, GX * n, LX + BURN * n
        steady, slow, fast, diff = source / LI, math.exp(-LI * H), math.exp(-removal * H), removal - LI
        for _ in range(100):
            deviation = iodine - steady
            coupled = LI * deviation * H * fast if abs(diff) <= 1e-12 else LI * deviation * (slow - fast) / diff
            iodine, xenon = steady + deviation * slow, xenon * fast + (direct + source) * (1 - fast) / removal + coupled
    return xenon

if __name__ == "__main__":
    exact = 973.55724                       # reference of trial 83 near equal rates; it moves by less than 1e-6 here
    cases = [(1.01e-12, 0.0), (1.003e-12, 0.0), (1.003e-11, 0.0), (1.003e-12, 1e-6), (1.003e-12, 1e-4)]
    with ProcessPoolExecutor(5) as pool:
        for (gap, drift), xenon in zip(cases, pool.map(run, cases)):
            print(f"gap {gap:.3E} 1/s, flux wobble {drift:g}: xenon {xenon:.7f}, error {abs(xenon - exact) / exact:.4%}")
