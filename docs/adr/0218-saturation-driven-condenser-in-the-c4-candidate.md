# ADR 0218 — The condenser of the opt-in C4 candidate is driven by the saturation temperature

## Status

Accepted (2027-01-01) for the opt-in C4 candidate. Repeated qualification (trials 118 to 122) passed; review 123 is approved. Active in the desktop through exact-v10 (ADR 0220).

## Context

The condenser heat transfer used the temperature of the exhaust steam. For a mixture this is the saturation temperature. Superheated steam after a trip
stayed hotter than the coolant at any pressure, so it condensed below 2.3 kPa, the saturation pressure of the 20 °C coolant. The candidate stopped with an
out-of-range error; exact-v9 reached about 41 Pa.

## Decision

`CondenserDrivingTemperatureMode.SaturationAtSteamSpacePressure`: for superheated vapor the driving temperature is the saturation temperature at the
steam-space pressure. A mixture keeps its committed temperature, without another inversion, so its results stay bit-identical.
The mode is optional, the default is the historical law, and only the confirmed C4 candidate selects it.

## Consequences

- After a generator trip the exhaust stays above 2.3 kPa and the candidate no longer stops.
- A 5→6→5 MWe ramp gives the same state at every step with either law.
- Cooling of superheated steam without condensation is not modelled. Exact-v9 and the desktop default keep the old defect.
