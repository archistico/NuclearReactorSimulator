# ADR 0217 — The paralleled governor follows the requested power in the opt-in C4 candidate

## Status

Accepted (2027-01-01) for the opt-in C4 candidate. Qualification 109 and trials 110 and 111 met their rules; their reviews are approved.

## Context

With the generator paralleled, the integral term of the governor followed synchronous speed, which the grid already imposes. Nothing compared
the requested power with the delivered one, so the admission valve opened only while the generator was slipping. A rise of 1 MWe was completed after a temporary
loss of synchronism; small rises were never completed (document 108).

## Decision

`TurbineGovernorIntegralReferenceMode.RequestedPowerWhenParalleled`:

```text
integral reference = synchronous speed + 100 rpm/MW * (requested - delivered mechanical power)
```

- The missing power is the opposite of the phase and frequency corrections of the grid law, read from the committed state.
- Breaker-open behaviour and the proportional and derivative terms are unchanged.
- One load command of the candidate is 0.1 MWe. The shared default stays 5 MWe, because recorded sessions store the command, not the megawatts.
- Exact-v9, the desktop default and every historical mode are unchanged.

## Consequences

- From 5 to 6 MWe with one command a minute the phase angle stays below 0.37 rad.
- A single step of 1 MWe still loses synchronism: the fine command is part of the design. Between 50 and 400 rpm/MW steps of 0.25 MWe or less stay in step.
- The governor no longer holds the valve still, so it no longer limits the drum pressure by itself. See document 112.
- The gain is an educational choice, not data of a real governor.
