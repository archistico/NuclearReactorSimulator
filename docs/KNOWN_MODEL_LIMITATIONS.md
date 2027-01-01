# Limiti del modello

Il desktop corrente usa `integrated-operations-desktop-stable@9` e la chiusura
`CorrelationConsistentInverseDomain`. La variante C4 è implementata come
opzione esplicita, non attiva nel desktop, con questi limiti:

- **Potenza costante:** è qualificata in R3 solo per 120 s a 5 MWe.
- **Manovre:** è qualificata solo una salita da 5 a 6 MWe con un'ora di osservazione (R4). Due salite verso 6 MWe si sono fermate per difetti della chiusura, uno nel vapore e
  uno nel liquido. Dopo le riparazioni la terza è arrivata in fondo,
  con giudizio conforme e approvato, ma la portata della pompa principale sta ancora salendo dopo un'ora.
- **Vapore molto surriscaldato con C4:** la pressione è entro il 5% fino a 30 K sopra la saturazione; oltre, l'errore arriva
  al 22,7%. In R4 l'impianto resta vicino alla saturazione.
- **Calore di decadimento assente:** il modello esiste ma nessun impianto lo usa e il suo contributo è zero. Dopo uno spegnimento il
  simulatore sottostima il calore da smaltire. Non è dichiarata alcuna conformità ad ANS-5.1.
- **Xeno a bassa potenza:** se il flusso resta fermo dove xeno e iodio spariscono alla stessa velocità, il solutore può sbagliare
  lo xeno fino allo 0,29% in 12 ore. Basta una minima variazione del flusso per annullare l'effetto.
- **Liquido vicino a 350 °C:** dove la tabella finisce restano salti di pressione fino a 1,5 MPa, lontano dal campo di
  lavoro dell'impianto, circa 280 °C.
- **Vapore sotto 0,005 MPa:** la sua tabella ha errori di pressione fino all'1,2% rispetto a IF97.

Lo [stato corrente](PROJECT.md#stato-corrente) e i [passaggi di qualifica](PROJECT.md#che-cosa-manca-per-chiudere-r3)
distinguono questi risultati dalla selezione produttiva.

Questo registro raccoglie i limiti di applicabilità. I richiami alle versioni
Exact @2, @3 e @4 descrivono la provenienza storica delle rispettive verifiche:
non identificano il profilo desktop corrente e non trasferiscono automaticamente
una qualifica da una versione all'altra.

## Thermodynamics and fluid mechanics

- Water/steam properties remain reduced-order educational correlations, not an industrial IAPWS/steam-table implementation across the full operating envelope.
- La versione storica Exact `@4` usa `CorrelationConsistentInverseDomain`. Le sue verifiche della riparazione risolsero i tre stati senza radice osservati, le 7/7 sonde ai due lati del raccordo e le 231/231 sonde a bassa temperatura; completarono inoltre i percorsi di carico, replay, protezione e prestazioni previsti da quella versione. Il vuoto o la sovrapposizione al raccordo del vapore e il punto cieco dell'inversa fra 4 e 8 °C sono quindi risolti nel dominio qualificato di @4. Questa è una prova storica delimitata, non l'identificazione del desktop attuale né una qualifica IAPWS-IF97.
- Le versioni storiche desktop Exact `@2` e `@3` conservano `HistoricalCorrelationTopology` per la compatibilità dei replay esatti. Il loro comportamento storico ai raccordi e alle basse temperature appartiene a quelle identità; salvataggi e scenari non vengono reinterpretati attraverso una versione successiva.
- `CorrelationConsistentInverseDomain` is still a simplified closure. Matching the phase boundary removes an internal inverse-map inconsistency; it does not make the model a complete high-fidelity steam-table implementation, nor does it validate arbitrary metastable/supercritical states outside the declared envelope. Genuinely unsupported states continue to fail closed.
- Fluid nodes and most components are zero-dimensional lumped control volumes.
- Pipe/valve hydraulics use reduced resistance laws; general distributed pressure loss, elevation/static head, acoustic waves and water hammer are not modeled.

- The passive reduced quadratic hydraulic inversion is continuous through zero flow but has unbounded local slope as driving pressure approaches zero; the ideal pump discharge check transition is continuous but non-smooth. No epsilon/laminar/check-leakage regularization is currently claimed. M12.2 owns the frozen near-zero/conditioning audit before any trajectory-changing law change.
- `ThermodynamicBranchContinuityModel` retains historical “shadow” naming/provenance, but in the authoritative corrected-commit path its bounded previous-phase selection can contribute to a committed candidate when trigger/authority contracts permit. The base inverse resolver remains memoryless; retirement or unification requires separate evidence.
- Pump hydraulic power and positive shaft demand are modeled, while motor/electrical dynamics and inefficiency-to-heat deposition were deliberately outside the original M1.5 primitive. M12.4 must close that ownership before stronger severe-accident/full-plant energy claims.
- Generic `SimulationRuntime.Advance(elapsed)` has no intrinsic per-call catch-up ceiling. The desktop production path is separately bounded through fixed cooperative step batches; M11.3 owns the supported generic-API/catch-up policy audit.
- General wet-steam/two-phase critical-flow and choking fidelity remains limited to explicitly implemented reduced-order paths.
- Cavitation/NPSH, detailed non-condensable gases and full circulating-water dynamics are not modeled.
- Drum swell/shrink and detailed separator carryover/carryunder are not modeled at industrial fidelity. The reviewed nuclear steam-generator literature reinforces that separator efficiency, separator pressure loss, moisture carryover and steam carry-under can alter steam quality and recirculation. Review 2 sharpens the omitted feedback: carry-under can lower returning-liquid density and therefore reduce hydrostatic driving head, while separator pressure loss belongs to total loop loss. The current deterministic ideal separation remains an explicit reduced-order approximation rather than an implicit tuning seam.
- The liquid returned from drum to pump suction is lumped. With the default law the suction mass is locked and its pressure rises when it warms (main pump flow 99→195 kg/s in one hour at 6 MWe). The internal C4 candidate uses an opt-in mode that adds a pressure return whose gain is a modelling choice, not a measured conductance; it never reverses ([ADR 0216](adr/0216-pressure-balanced-drum-to-suction-recirculation.md)).
- Main-steam relief and turbine-bypass opening are stateless pressure functions. They do not model safety-valve blowdown/reseat hysteresis, lift dynamics or actuator memory; reopening and reclosing therefore use the same pressure threshold family. This is a deliberate reduced-order limitation, not a hidden state elsewhere.

## Validated reference drift / inventory redistribution

La verifica storica I.3 mantenne lo stato sano per 300 s sul percorso Exact-V3 allora produttivo, ma i 60 s finali **non dimostrano equilibrio asintotico**. Exact @3 resta una provenienza congelata; Exact @4 superò separatamente la riqualifica di 300 s rispetto ai 19 budget I.3 invariati, senza ereditare l'esito di @3. Questi riferimenti storici non descrivono una nuova prova di Exact-V9. Le osservazioni di regressione congelate comprendono:

- drum inventory slope: approximately **+8.245 kg/s**;
- main-steam-header inventory slope: approximately **-0.3529 kg/s**;
- total fluid internal-energy slope: approximately **-2.062 MW**.

Exact regression values are frozen in `../eng/frozen-evidence/ordinary/I3_ValidatedAuthoritativeReferenceSlopes.csv` and `../eng/evidence-manifests/i3-validated.csv`. These values are a regression baseline, not a claim of asymptotic steady state and not calibration targets. They indicate continuing reduced-order inventory/energy redistribution over the reference window. Future work may investigate whether a longer horizon, improved initialization/trim, or a separately validated physical model should reduce those drifts; production physics must not be tuned merely to make the slopes approach zero.

- The first M10 final LR-H1 healthy exact-v4 long-soak acceptance execution exposed a real fail-closed thermodynamic-domain exit at fluid node `outlet` (`v=0.0026153411609661885 m^3/kg`, `u=1615124.4119888516 J/kg`) after the 300 s checkpoint and before 600 s. Diagnostic 1 proves a real pre-failure primary inventory redistribution inside 0..300 s: outlet mass falls from about 7,504.6 kg to 4,605.0 kg, final-60 s `dm/dt` is about -7.914 kg/s and total node mass slope closes to numerical zero. Diagnostic 2 then measures mean final-60 s `channel-return` residual `-7.91379 kg/s`, essentially identical to outlet `dm/dt`; the primary flow controller is Manual/100% with zero integral slope, while the level controller reacts to the redistribution. The remaining limitation is therefore the authored whole-plant/reference operating-point seed rather than a demonstrated controller-driven drift. Diagnostic 3 then probes a distinct exact-v5 260 kg/s instantaneous hydraulic reference point for 600 s without changing exact-v4 or production selection. The run survives, and late branch continuity improves to about -0.178 kg/s, but exact-v5 is not qualified: drum level reaches ~0.9567 and keeps rising, pressure continues falling by about 1 kPa/s, and fuel/structure remain in thermal decline. Diagnostic 4 then confirms that the model remains conservative: the correct M4.4 drum balance uses the internal feedwater pump, and ~98.4% of the late drum accumulation comes from feedwater exceeding separated steam, while late net external power (~-2.477 MW) matches stored-energy decline with microscopic closure residual. Diagnostic 5 completed the whole-cycle census. Its evidence also corrects the earlier 260 kg/s interpretation: exact-v5 did not omit pump internal resistance; it relied on a non-stationary suction/drum pressure separation. Diagnostic 6 therefore authors exact-v6 from the closed equations with `P_suction=P_drum`, yielding a 100 kg/s primary point plus analytically matched steam-path, condenser, feedwater and 32.484 MW thermal state. Exact-v6 remains candidate-only until its 600 s evidence is returned. The envelope and frozen long tolerances must not be widened. See `M10_FINAL_LONG_FAILURE_DIAGNOSTIC6.md`.

- The project does not yet provide a general full-plant operating-point equilibrium solver. Current operational seeds are authored/versioned initial conditions with bounded deterministic preconditioning, not automatically solved fixed points. `FullPlantSteadyStateCriteria` and supervisory `HoldCurrentOperatingPoint` must not be interpreted as proof of whole-plant equilibrium. The planned M12.0 work adds residual/stability qualification first and a bounded trimmer only if evidence justifies it.
- Domain support is currently fail-closed rather than expressed as a general distance-to-boundary metric. A planned validation-only domain-headroom probe will use the canonical thermodynamic resolver as the support authority rather than duplicating water/steam equations.

## Reactor physics

- The core model is reduced-order rather than a full 3D neutronic/thermal-hydraulic solver.
- Point kinetics and quasi-spatial/group behaviour are educational approximations; they are not a licensing transient-analysis model. `Applied Reactor Physics` reinforces that global point kinetics assumes no independently solved changing flux shape and is distinct from full-core space-time kinetics; effective kinetic parameters may themselves depend on the spatial/energy weighting in higher-fidelity treatments. M14 must not present derived/mapped local layers as solved space-time neutron transport.
- Xenon, feedback and decay-heat behaviour are deterministic reduced-order models with configured coefficients rather than plant-certified data. Fuel/moderator/coolant/void feedback coefficients are reduced surrogates for spectral/material effects such as Doppler broadening and moderator scattering, not plant-specific RBMK coefficient fields.
- External quantitative model assessment is not yet complete for point kinetics, simplified water/steam properties, I-135/Xe-135 shutdown response or decay heat. Plan Amendment 3 therefore inserts VR0–VR5 independent-reference assessment before P3-R1; until VR5, these owners retain their current VERIFIED/QUALIFIED reduced-order claims and must not be described as blanket physically validated models.
- Current control-rod worth curves are reduced global mappings. They do not solve the spatial flux/importance redistribution that makes physical rod worth nonlinear and state-dependent; any stronger local rod-influence claim belongs to M14 with explicit spatial provenance.
- No detailed fuel failure, channel rupture propagation, graphite damage or severe core-damage mechanics are currently authoritative.

## Turbine / electrical system

- Turbine expansion, losses and valve capacity are reduced-order thermodynamic/mechanical models.
- The grid is an educational infinite-bus/reduced coupling model, not a full electromagnetic transient or multi-machine load-flow solver.
- Electrical protection is reduced-order supervised/delayed logic, not impedance/differential/EMT relay simulation.
- The current plant does not claim an industrial coordinated unit-load/direct-energy-balance controller. Reactor-power control, turbine governing, steam inventories and generator/grid demand are separate canonical owners whose coupled behavior is qualified by explicit trajectories; a future P3-W path may coordinate them only if P2R authorizes that branch.
- Review 2 also makes explicit that an industrial-style unit-load master would normally distinguish raw request, rate/limit-conditioned effective demand, controller/actuator demand and committed physical actuator state, with directional hold/inhibit reasoning. The current simulator does not claim this complete plant-wide demand-shaping layer.
- No qualified 5→10 MWe ramp-rate/stable-range claim exists until the Closure Plan reaches P4 PASS; frequency recovery or a transient load response alone is not equivalent to a qualified sustained operating point.
- A hand calculation on trial 105 puts the steady limit of the present turbine flow resistance near 6.3 MWe at 6.64 MPa drum pressure, and that of the 40 MW condenser near 7 MWe. Both belong to the shared desktop composition, exact-v9 included; not measured (document 107).
- Except in the opt-in C4 candidate (ADR 0217), with the generator paralleled the governor does not follow the requested power: the droop reference moves the admission valve by only 0.15% per MWe and the integral term follows synchronous speed. Load rises of 1 MWe were completed in the R4 trials only after a temporary loss of synchronism (document 108).
- P4 113 qualified one 5→6→5 MWe manoeuvre of the opt-in C4 candidate with 0.1 MWe commands one minute apart. It supports no claim above 6 MWe, for faster ramps or for exact-v9.
- Except in the opt-in C4 candidate (ADR 0218), the condenser computes condensation from the steam temperature instead of the saturation temperature. After a trip the superheated exhaust steam keeps condensing below the lowest pressure possible with 20 °C cooling water (2.3 kPa): exact-v9 reaches about 41 Pa (document 114).
- Natural circulation is not modelled. With the main circulation pump stopped the C4 candidate trips the reactor and uses a linear flow law below 40 kg/s, a numerical choice; the steam drum can then fill completely (ADR 0219, document 116). Exact-v9 has neither the trip nor the law.
- During the descent of P4 113 the hotwell water reaches the boiling boundary near 47 °C and the C4 closure gives up to 14.3 kPa where IAPWS-IF97 gives 10.8 kPa. The calculated effect on the condensate flow is below 1% (review 113).
- P4 121 repeats the manoeuvre with the common ramp of 0.2 MWe per minute. The main circulation pump reaches 104.4 kg/s against a limit of 105, so faster ramps are not qualified; electrical power settles within 0.05 MWe of 6 MWe only 570 s after the requested load arrives. 15 hotwell pressures exceed the 25% band of R5 during the descent, up to 32.3% (accepted, review 123).
- The turbine flow is the smaller of the stage law and the flow of the admission valves. After a load reduction the steam between valve and turbine keeps its pressure (about 5.2 MPa instead of 3.9), so the valve does not return to its earlier position. Exact-v9 uses the same law (document 112).
- That steam accumulates with every 5→6→5 MWe manoeuvre: in campaign 124 the turbine inlet pressure at 5 MWe rose by 0.038 MPa a cycle without slowing down, and the admission valve at 6 MWe went from 57.3% to 62.2% in four cycles. Four consecutive cycles are tested; a hand extrapolation puts the fully open valve at about 14 (review 125).
- After a manoeuvre the drum level returns to its 0.5 setpoint with a time constant of about 28 hours (hand estimate, review 125).
- After a scram followed by manual control the steam in the channels collapses and the drum empties within about nine minutes of the scram, with the main pump still running. No protection watches a low drum level (review 125).
- Repeated descents give more hotwell pressures above the 25% band of R5: 111 in four cycles, up to 36.3% and 3.65 kPa; 96 of them are new and await a decision (review 125).
- After a rise to 6 MWe the C4 candidate needs about 70 minutes to settle; the admission valve is fully open for part of that time, so the margin at 6 MWe is small (document 112).

## Numerical coupling

- La promozione storica H.30 RQ1 portò il desktop Exact `@3` a corrected-commit dopo le discontinuità osservate nel percorso esplicito @2. Exact @3 rimane una provenienza di replay immutabile. La successiva @4 conservò quella responsabilità con la chiusura riparata; il profilo desktop corrente è @9, come indicato all'inizio del registro.
- `pre-synchronization-grid-loading@2` is retained as an exact explicit compatibility/reference identity, but it is not the supported sustained low-load synchronization journey: the I.5 long diagnostic reproduced late rotor/export instability and reverse-admission steps. Synchronization exact `@3` preserves the @2 physical/control/grid seed and uses corrected-commit for the supported sustained journey. This synchronization version family is independent from the desktop version family.
- Historical H.28 remains `bounded-but-costly` provenance for the old closure. Repaired Stage 4 compares repaired explicit vs repaired corrected on the same thermodynamic closure and passed the original relative ceilings (approximately median wall ratio **0.977**, p95 **0.834**, allocation ratio **1.116**); the validated repaired classification is `bounded-at-or-below-explicit` on that machine-local benchmark. Exact values remain in the corresponding frozen Phase-I/H.28 evidence rather than being treated as human-facing calibration targets.
- Repaired Stage 2 observed zero branch overrides but 3,720 previous-phase holds across 58 trigger steps, including 50 post-startup continuity-active steps. Branch override machinery may now be topologically obsolete, but previous-phase hysteresis remains materially exercised and must not be removed merely because the vapor seam became single-root. Any retirement requires separately scoped evidence after Phase-I closure.
- `DeterministicHybridSemiImplicit` and `FourNodeBranchContinuityShadowIntegrated` are **source-retained historical modes**. They are not production choices, not exact-version compatibility requirements and not current-CI dependencies. I.4 defers physical deletion because historical executable seams still preserve provenance.

## Plant completeness

Still simplified or omitted:

- regenerative feed heating/deaeration/moisture-separator-reheater detail;
- complete emergency core cooling/residual heat removal;
- detailed ventilation/fire/suppression systems;
- detailed structural/mechanical failure progression;
- complete severe-accident chemistry and containment behaviour.

## Recorder / replay evidence

- Full-step M9.1 recording intentionally retains one fingerprinted frame per logical step and can grow substantially during hour-scale sessions. Current v1 has no silent decimation/truncation contract; M11.3 owns measured memory/streaming/chunking work and M11.2 owns any versioned retention-format change.
- `ControlRoomSnapshotFingerprint` v1 is JSON-shape-derived deterministic evidence. M10.9.7.4 added the populated golden anchor and subsequent replay/checkpoint gates preserve it; a future fingerprint v2 requires explicit multi-algorithm compatibility rather than redefining v1.
- `ScenarioRecorder` is observational with respect to plant state/authority but executes synchronously. Its long-term evidence-failure/continue policy is not yet generalized; M11.3 owns that robustness decision.
- `ScenarioChallengeTracker.LifecycleChanged` currently preserves per-step observation-refresh semantics while a challenge is active; M10.9.7.3 suppresses redundant UI work independently through presentation cadence and structural change detection. Any outcome-only notification split is future measured Application hardening.

## HMI / operator model

- The control room is educational rather than a one-to-one reproduction of a specific historical plant.
- Some operator-facing values are intentionally filtered/presented differently from raw solver diagnostics.
- Numerical diagnostics remain engineering evidence and are not automatically exposed as operator controls or predictions.

## Digital I&C, timing and human-system fidelity

- The desktop simulator is not a hard-real-time safety-I&C platform. Simulation semantics use deterministic 10 ms logical time; wall-clock/UI responsiveness is a release-performance property measured separately.
- The current instrumentation fault framework models deterministic signal/component degradation but does not yet model explicit signal age, transport latency, lost updates, inconsistent redundant indications or delayed command-feedback observation. These are planned post-release M13.9 educational extensions.
- Multiple indications or algorithms are not described as safety-grade redundant/diverse merely because they are duplicated. No protection-diversity claim is made without explicit shared-dependency and functional-diversity analysis.
- The current desktop workspaces may still exhibit bounded keyhole/information-load tradeoffs inherent in a single-window F1–F8 architecture. Critical protection/authority/quality context is required to remain persistently understandable; deeper anti-keyhole and part-task human-system work is planned for M13.9.
- .NET, Avalonia and other dependencies are normal commercial/open-source software dependencies. M11 applies proportional version/configuration/package assurance; the project does not claim nuclear-grade COTS qualification.
- No quantitative software failure probability or nuclear safety reliability figure is claimed. Digital-I&C hazards are handled through deterministic contracts, tests, representative tasks and explicit limitations.

## Severe incidents

Faults, leaks/LOCA-class scenarios, blackout-class scenarios, trips and post-incident analysis exist within the currently modeled physics. The simulator must not be described as a general severe-accident, fire or explosion simulator until explicit persistent-damage owners and validated consequence models exist.

## Validation interpretation

A green regression gate means the current reduced-order contract is internally consistent for the tested domain. It does not imply industrial accuracy outside that domain.


## Desktop host / session-save integrity

The M10.9.7.3 Hotfix 2 REV2 host/session-integrity corrections and subsequent timeline/archive gates are validated: expected archive/step failures cross an explicit desktop boundary, session replacement avoids destructive truncate-first semantics, and M10.9.7.4/8.4 replay/checkpoint evidence is green. Current candidate/validation status belongs only in [`PROJECT.md`](PROJECT.md).

These validated boundaries are not reasons to change physics, challenge/scoring semantics or archive schema. UI-thread responsiveness, notification fan-out, long-session memory/recorder cost, stable-ID command-target selection and `MainWindowViewModel` decomposition remain M11.3/M13 work as described in [`DESKTOP_HOST_FAILURE_AND_SESSION_SAVE_INTEGRITY_REVIEW.md`](DESKTOP_HOST_FAILURE_AND_SESSION_SAVE_INTEGRITY_REVIEW.md).

- M10.9.8 manual acceptance intentionally adds no general challenge launcher or manual-only fault injector; injected instrumentation/fault combinations remain deterministic validation compositions owned by automated M10.9.8.3/8.4 evidence until a separately justified user-facing launcher is designed.


## Two-phase thermal-hydraulic fidelity — Todreas/Kazimi deep-review clarification

- The current water/steam mixture treatment is **reduced HEM-like fidelity**: it does not own independent liquid/vapor velocities, interfacial momentum exchange or independent phasic temperatures.
- Current quality/void evidence therefore must not be interpreted as a measurement of phase slip, drift-flux state or a two-fluid interfacial state.
- The model does not explicitly own ONB, net vapor generation, onset of saturated boiling or local flow-regime history. A diagnostic may record canonical phase/quality/void but may not synthesize those missing boiling-history quantities.
- Current aggregate channel/loop behavior is not qualified as a physical density-wave-instability model. Time-domain oscillations, if observed, require separate physical-versus-numerical classification and later model assessment before such a label is used.
- The 10 MWe reference plant is a **reduced-order RBMK-like educational plant**, not a geometrically or dynamically scaled RBMK prototype. Simulator time constants and component dimensions are not full-scale RBMK predictions unless a future explicit scaling analysis establishes that claim.
- Parallel representative channel-group flows are currently reduced-model quantities. A future higher-fidelity split should close total flow and shared hydraulic boundaries; no claim is made that current groups reproduce individual RBMK pressure-channel flow redistribution.
- Low-flow gravity-dominated circulation, stagnation/reversal and detailed natural-circulation takeover are not qualified merely because the current network contains pumps, density and elevation-like pressure effects. Such claims require a dedicated physical milestone.
- DNB and dryout are distinct physical mechanisms. No current generic simulator thermal limit should be described as a validated representation of either unless a dedicated future model/assessment establishes it.

## VR2 physical-reference thermodynamic inverse-closure limitation

Since ADR 0220 the desktop default is exact-v10 on the reference-consistent closure, which passed this comparison (R5, reviews 81, 106 and 122). "The C4 candidate" in this page is exact-v10. The rest of this section concerns exact-v9, still selectable and used by its archives.

Independent IAPWS-IF97 assessment of the exact-v9 water/steam closure is `MODEL-DISCREPANCY-BLOCKING`, and the returned Materiality Diagnostic 1 adjudication classifies the discrepancy `HYDRAULIC-MATERIALITY-CONFIRMED` on the exact-v9/P1B path.

The limitation is not confined to absolute compressed-liquid pressure magnitude. The same conserved `(v,u)` inventories are classified differently at the hot primary boundary: all 72 sampled `pressure` states are production `SubcooledLiquid` but IF97 Region-4 `SaturatedMixture`, with the same reinterpretation in 55 of 72 `suction` samples. Current exact-v9 thermodynamic pressure/phase outputs in this domain therefore remain educational reduced-model behavior and must not be described as IF97-qualified.

La chiusura C4 sostituisce quella di Exact-V9 soltanto nella versione 10. La discrepanza
di Exact-V9 rispetto a IF97 resta un limite dichiarato delle sue sessioni. La nuova
versione non riscrive
la semantica storica di `CorrelationConsistentInverseDomain` o di Exact-V9.
