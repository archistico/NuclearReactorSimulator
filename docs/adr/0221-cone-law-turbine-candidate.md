# ADR 0221 — Cone law and smaller steam volumes at the turbine, opt-in candidate

## Status

Accepted (2027-01-02) for an internal candidate only. Not qualified; the desktop default stays exact-v10 (ADR 0220).

## Context

The stage flow was the smaller of a resistance law and the flow of the admission valves. When the load falls the valves win: what leaves the turbine equals what
enters, and the steam stored in between can never leave. Every 5→6→5 MWe manoeuvre left more of it, and the valve had to open further (review 125, document 127).

## Decision

- **Flow law:** `TurbineConeLawDefinition`, after Stodola: the flow is proportional to √(p·ρ·(1−(p exhaust/p inlet)²)). It passes through the turbine state of trial 103,
  so the 5 MWe point does not move. A stage group follows either this law or the expansion resistance.
- **Admission cap:** the flow never exceeds twice that of the admission valves. A closed valve still stops the stage, and a generator that loses its load does not reach
  the overspeed trip. This is a numerical choice, not plant data; 1.5 and 3 behave the same in the study, while without a cap the turbine trips.
- **Volumes:** 10 m³ instead of 100 for each of the two nodes between the control valve and the turbine, at the same pressure and specific energy.

All of it is off by default. Exact-v9 and exact-v10 never reach the new code and repeat bit by bit the trajectories they had before.

## Consequences

- The turbine state after a manoeuvre returns to where it was, and the valve keeps a wide margin at 6 MWe.
- The candidate needs its own command trial, R3, R4, P4, R5 and P5 before it can become a desktop version.
- The closure audit of M10 compares `src` and `tests` with those of P5, so it no longer passes. M10 stays closed (document 126).
