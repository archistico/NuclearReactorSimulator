# ADR 0216 — Drum-to-suction recirculation follows the pressure difference in the opt-in C4 candidate

## Status

Accepted (2027-01-01) for the opt-in C4 candidate. Trial 103 confirmed the 5 MWe equilibrium, after trials 98, 100 and 101 had failed, and
qualification 104 held it for 12,000 steps. Trial 105 then kept the main pump at 100.05 kg/s
after one hour at 6 MWe, where ADR 0082 had reached 195 kg/s.

## Context

ADR 0082 returns to the suction header exactly the liquid that the main circulation pump removes. The mass of that rigid,
liquid-full node is therefore locked: when it warms, its pressure rises and nothing brings it back to the drum pressure.
Contracts 92 and 94 measured the effect at 6 MWe: pump flow grows from 99 to 195 kg/s in one hour.

The same mode also returns liquid above the pump demand when the channel return is larger. The suction node could not give it back.

## Decision

`SteamDrumLiquidRecirculationMode.PressureBalancedCirculation`:

```text
F_liquid = max(0, F_MCP + k * (p_drum + 1000 Pa - p_suction)),  k = 1e-5 kg/(s Pa)
```

- The 1 kPa offset keeps the balanced suction liquid. Without it the balance falls on the boiling boundary (trial 98).
- The separable-liquid limit of ADR 0093 is unchanged.
- Return liquid above the pump demand stays in the drum.
- Only the confirmed C4 candidate is meant to use the mode. Exact-v9, the desktop default and ADR 0082 are unchanged.

A purely pressure-driven pipe was rejected by the calculations of design 96: with saturated drum liquid it is unstable at low
resistance and makes steam before the pump at high resistance; one static head alone circulates water with the pumps stopped.

## Consequences

- The suction pressure follows the drum in about two seconds; the pump flow no longer depends on the heating of that node.
- Compared with ADR 0082 the drum balance changes only by the inventory exchanged with the suction node.
- The offset leaves a small loop circulation, about 3 kg/s, when the pumps are stopped and their path stays open.
- `k` is a modelling gain, not a measured conductance. The flow never reverses, so a heated suction node with stopped pumps keeps its liquid.
- The R5 comparison, repeated on the states of trial 105, has no blocking row (contract 106).
