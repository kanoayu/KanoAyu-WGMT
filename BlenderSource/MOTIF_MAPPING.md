# Motif mapping (homage code -> real car) — assumptions

Inferred from blueprint ids/names/dimensions in `car_blueprints.py`
(dimension values already match the real cars within a few cm; kept as-is).
Where the mapping is ambiguous, the most defensible real car is chosen and
flagged. Generated 2026-12-24 by the car-model workstream.

| id | code | Real motif | Confidence / notes |
|---|---|---|---|
| subaru_levorg_vm | VM-G | Subaru Levorg VM (2014-) | High — name "TOURER GT-S", wagon dims 4.69x1.78x1.49, wheelbase 2.65. |
| subaru_wrx_vab | VAB | Subaru Impreza WRX STI VA (2014-) | High — "V-REX TYPE-S", hex hawkeye lamps, tall STI wing. |
| subaru_impreza_gc8 | GC-8 | Subaru Impreza WRX STI GC8 (1992-2000) | High — 4.35x1.73x1.40, WB 2.52. |
| subaru_rex_k21 | K-21 | Subaru Sambar Kei Truck/660 (K21/K61 era) | Medium — retro kei pickup/van, 3.0m, round lamps; K-21 matches Sambar generation code. |
| subaru_360_k111 | K-111 | Daihatsu Midget / Subaru Sambar 360 | Medium — 3.0x1.30x1.38 "tentou" (beetle) microcar; K-111 treated as 360cc kei. |
| nissan_gtr_r35 | VR-35 | Nissan Skyline GT-R R35 | High. |
| nissan_skyline_r32 | BN-32 | Nissan Skyline GT-R R32 | High — quad round rear, bridge wing. |
| nissan_skyline_r33 | BC-33 | Nissan Skyline GT-R R33 | High — BC prefix (sedan variant) used in-world; R33 aero. |
| nissan_skyline_r34 | BN-34 | Nissan Skyline GT-R R34 | High — round xenons, asymmetric quad rear, twin-blade wing. |
| mazda_rx8 | SE-3P | Mazda RX-8 (SE) | High — "smile" grille. |
| mazda_rx7_fc3s | FC-3S | Mazda RX-7 FC3S | High — flat pop-up lids, offset scoop. |
| mazda_rx7_fd3s | FD-3S | Mazda RX-7 FD3S | High — raised pop-up lids, capsule rear lamps. |
| mazda_roadster_nd | ND-5R | Mazda MX-5 Miata ND | High — open top, round rear lamps. |
| toyota_levin_ae86 | AE-86 | Toyota Sprinter Trueno AE86 | High — fixed square lamps, panda two-tone. |
| toyota_levin_ae92 | AE-92 | Toyota Levin AE92 | High — fixed lamps, 90s coupe. |
| toyota_levin_ae111 | AE-111 | Toyota Levin AE111 (BZ) | High — twin round headlights per side. |
| toyota_86_gn6 | GN-6 | Toyota GR86 / Subaru BRZ (ZN8) | Medium — GN-6 reads as GR86-era code; wide mouth, low-lip wing. |
| toyota_supra_jza70 | JZ-70 | Toyota Supra A70 (MA70) | High — pop-ups, wrap wing. |
| toyota_supra_jza80 | JZ-80 | Toyota Supra A80 | High — twin round front, pod rear lamps, hoop wing. |
| dmc_delorean_dmc12 | DM-12 | DeLorean DMC-12 | High — stainless wedge, quad lamps, gullwing doors. |
| opel_calibra | C-20T | Opel Calibra 2.0 Turbo | High — narrow slit headlights, 1990s fastback. |
| alfa_155_v6_ti | MC-155 | Alfa Romeo 155 V6 DTM | High — DTM box sedan, tall wing, quad exhaust. |
| alfa_159 | MC-159 | Alfa Romeo 159 | High — 6-eye front, slit rear. |
| alfa_brera | MC-939 | Alfa Romeo Brera (939) | High — 939 is Brera's platform code; shooting brake. |
| ferrari_f40 | SF-40 | Ferrari F40 | High — Lexan headlights, integral wing, mesh rear panel. |
| ferrari_f50 | SF-50 | Ferrari F50 | High — closed coupe (open_top removed: real F50 has no roof opening). |
| ferrari_enzo | SF-60 | Ferrari Enzo | High — F1 nose, proud quad rear. |
| ferrari_laferrari | SF-150 | Ferrari LaFerrari | High — suspended front lamps, round rain-light rear. |
| ferrari_sp12_ec | SP-12EC | Ferrari SP12 EC (Boxer tribute) | High — eggcrate grille, side intakes. |
| ferrari_f80 | SF-80 | Ferrari F80 | High — visor front, slit LED rear, s-duct. |
| bmw_m3_e46 | E-46 | BMW M3 E46 Coupe | High — kidney grille, ducktail (CSL-ish). |
| bmw_m3_e92 | E-92 | BMW M3 E92 Coupe | High — twin round lamps, L rear lamps. |
| bmw_m3_gtr_e46 | E-46R | BMW M3 GTR E46 (Street) | High — widebody, tower wing, side-exit exhaust. |

## Per-car silhouette changes in this pass

Dimensions/wheelbase were already within ~1-2 cm of the real cars, so no
dimension changes were made. The recognizable-silhouette gap was the
generic body shaping (fixed hood/screen/deck exponents for all cars) and
missing distinctive features. Fixed parametrically:

- `hood_rise` / `screen_exp` / `deck_fall` per car in `_MOTIF_FIELDS`:
  upright boxy kei/AE86/R32 bonnets and steep screens vs. long sloped
  bonnets and laid-back screens on F80/Enzo/LaFerrari, FD, A80, RX-8, GN-6.
- FD-3S pop-up lids raised; FC-3S lids stay flat (was identical).
- DMC-12: glazed gullwing upper-door bands added.
- F40/F50/SP-12EC: large side-intake scoops behind the front wheels.
- Ferrari F50: corrected from open-top to a closed coupe.
- All other cars keep their existing lamp/grille/wing/exhaust branches,
  which were already style-specific (verified every front/rear style has a
  builder branch). No Unity C# changed.
