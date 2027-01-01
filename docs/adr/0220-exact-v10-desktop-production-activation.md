# ADR 0220 — Exact-v10 becomes the desktop default

## Status

Accepted (2027-01-01). Authorised by the approval of review 123 and of phase C of plan 114.

## Context

The water/steam closure of exact-v9 does not match IAPWS-IF97 in the hot circuit. The C4 candidate does, and passed the command trial, R3, R4, P4 and R5
(contracts 118 to 122) for a declared field of 5 to 6 MWe.

## Decision

- **Identity:** the C4 plant is `integrated-operations-desktop-stable@10`, with its own production scenario and training plan. It is the default policy.
- **Earlier versions:** 2 to 9, their scenarios and the 5→10→5 missions are unchanged and replayable. Exact-v9 stays selectable; the emergency fallback stays exact-v2.
- **Mission:** `bounded-demand-following-5-6-5@1` completes only if the output really reached 6 MWe. Conditions are not remembered by the challenge tracker, so a
  condition may now be declared *latched*: once satisfied it stays satisfied until a reset. Historical packs declare none.
- **Training:** on exact-v10 the increased-load step asks for 5.9 to 6.1 MWe, because the historical 9.5 MWe cannot be requested.
- **Control room:** the increments, the limit, the ramp and the running target come from the command policy of the loaded plant. They are excluded from snapshot
  fingerprints, so recorded sessions still verify.

Rollback is one line: `AuthoritativeDefaultPolicy` returns to exact-v9.

## Consequences

- One load press is worth 0.1 MWe and no command exceeds 6 MWe.
- A complete normal shutdown in the training takes about 25 minutes of unloading and leaves the verified field below 5 MWe.
- The final long campaign (P5) must run on exact-v10.
