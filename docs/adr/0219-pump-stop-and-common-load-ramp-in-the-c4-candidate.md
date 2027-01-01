# ADR 0219 — Calm pump stop and common load ramp in the opt-in C4 candidate

## Status

Accepted (2027-01-01) for the opt-in C4 candidate. Qualification (trials 118 to 122, contract 117) passed; review 123 is approved. Active in the desktop through exact-v10 (ADR 0220).

## Context

The quadratic pressure loss has an infinite slope at zero flow. With the main pump stopped the flows oscillated at every step and a step took about 200 ms.
No protection tripped the reactor. Load commands were applied at once and left the reactor behind, so quick presses lost synchronism (documents 114 and 115).

## Decision

- **Main loop:** below 40 kg/s the pressure loss of the pump, channel and return paths is proportional to the flow (`PipeDefinition.LinearFlowLimit`).
  The two laws meet at 40 kg/s. This is a numerical choice, not plant data.
- **Protection:** the reactor trips when the effective speed of the main pump falls to 5%. The trip can be reset from 50%. The thresholds are educational.
- **Load command:** a press moves a target by 0.1 MWe, between 0 and 6 MWe (`CoordinatedLoadPolicy`). Once per simulated second the requested load moves
  towards it at 0.2 MWe a minute, and the reactor is asked for 6.782505 W for each watt of load.
  - Outside manual authority the press itself puts the reactor under supervisory control. In manual only the load moves.
  - A trip, an open breaker or an explicit choice of authority or objective ends the ramp.
  - With the breaker open the request changes at once, because there is no grid to keep in step with.

Every option is off by default. Exact-v9, the desktop default and recorded sessions are unchanged.

## Consequences

- Nominal flow is about 100 kg/s, so a 5→6→5 MWe ramp gives the same state at every step with or without the new flow law.
- Natural circulation is still not modelled. After a pump stop the drum can fill completely.
- Unloading to zero also brings the reactor close to zero power.
- After a reconnection at low load, the first press lowers the reactor to the power that matches the load.
