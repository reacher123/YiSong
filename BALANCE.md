# Damage and timing in 0.1.9.1

Sword and bow multipliers default to 1.5 and can be set from 1.0 to 2.0 in steps of 0.1. The sword setting covers the three normal cuts, the third-cut wave and Charged Strike. Sprint attacks, Skull Kick and talismans keep their own damage.

| Arrow type | Level 1 | Level 2 | Level 3 |
|---|---:|---:|---:|
| Cloud and Explosive at 1.0 | 21 | 29 | 36 |
| Cloud and Explosive at 1.5 | 32 | 44 | 54 |
| Cloud and Explosive at 2.0 | 42 | 58 | 72 |
| Tracking per hit at 1.0 | 13 | 19 | 23 |
| Tracking per hit at 1.5 | 20 | 28 | 35 |
| Tracking per hit at 2.0 | 27 | 37 | 46 |

Tracking uses 64% of base damage per hit. Apply the multiplier before rounding halves up. Tracking lasts up to 5 seconds with at least 0.30 seconds between hits on the same target. Explosive radii are 5, 5.5 and 6. Cloud pierces, Explosive hits an area and Tracking homes. The table shows damage per eligible target before other mods or enemy defenses.

| Style | Qi | Base | One boost | Both | With specialization | With backstab |
|---|---:|---:|---:|---:|---:|---:|
| Qi Blast | 1 | 15 | 19 | 21 | 21 | 31 |
| Qi Blast | 2 | 21 | 27 | 31 | 31 | 46 |
| Qi Blast | 3 | 28 | 35 | 41 | 47 | 70 |
| Water Flow | 2 or 1 upgraded | 19 | 23 | 27 | 27 | 40 |
| Full Control | 1 | 15 | 19 | 21 | 21 | 31 |
| Full Control | 2 | 21 | 27 | 31 | 31 | 46 |
| Full Control | 3 | 28 | 35 | 41 | 41 | 61 |
| Full Control | 4 | 35 | 43 | 51 | 51 | 76 |
| Full Control II | 5 | 60 | 73 | 88 | 88 | 132 |

Internal damage settles on detonation before the 50% backstab bonus. Each common upgrade adds 23% of base damage. Qi Blast II adds another 23% only at 3 Qi.

Extra parry window defaults to 0.05 s, adjustable from 0 to 0.10 s in steps of 0.01. With the default setting the initial precise window is 152 ms, total standard window 220 ms and counter window 383 ms. Parry knockback is on by default. Normal recovery lasts 130 ms or 100 ms with Steely Jade. Unbounded Counter recovery lasts 200 ms. Protection defaults to 400 ms and is adjustable from 300 to 520 ms. Divine Hand chains between 200 and 520 ms after success.
