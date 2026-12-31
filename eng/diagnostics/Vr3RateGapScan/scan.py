# After trial 83: error of the solver's coupling factor (e^-a h - e^-b h)/(b - a) against its exact value, on a dense
# set of rate gaps, 10 ms steps. Diagnosis only; standard library only.
import math
from decimal import Decimal as D, getcontext
getcontext().prec = 40
LI, LX, BURN, H = 2.87e-5, 2.09e-5, 1.325e-4, 0.01

def factor_error(gap):
    level = (LI - LX + gap) / BURN
    removal = LX + BURN * level
    diff = removal - LI
    if abs(diff) <= 1e-12:
        return abs(diff), 0.0
    got = (math.exp(-LI * H) - math.exp(-removal * H)) / diff
    z = -D(diff) * D(H)
    exact = D(H) * (-D(LI) * D(H)).exp() * (1 + z / 2 + z * z / 6 + z ** 3 / 24)
    return abs(diff), abs(float(D(got) / exact - 1))

measured = factor_error(1.01e-12)[1]          # trial 83: this gap gave 0.0232 % on xenon after 12 h
print(f"gap 1.01E-12: factor error {measured:.3%}, xenon error measured in trial 83 0.0232%")
low, high, count = 1.0e-12, 1e-6, 400_000
bands = {}
for i in range(count):
    gap, error = factor_error(low * (high / low) ** (i / count))
    if gap > 1e-12:
        band = math.floor(math.log10(gap))
        bands[band] = max(bands.get(band, (0, 0)), (error, gap))
for band, (error, gap) in sorted(bands.items()):
    print(f"gap 1E{band}..1E{band + 1}: largest factor error {error:.3%} at {gap:.3E} 1/s; scaled xenon error {0.0232 * error / measured:.4f}%; flux within {10.0 ** (band + 1) / BURN:.1E} of full flux")
