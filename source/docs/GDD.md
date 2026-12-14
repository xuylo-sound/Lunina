# Lunina — prototype design notes

**Tone:** surreal horror. Flat-shaded, low-poly 2D: solid colour polygons, hard edges, no texture noise.
A muted palette (bruised purples, sodium yellow, bone white), with red reserved for danger and telegraphs.

## Flow
```
BankHeist ──service door──▶ BankToAlleys (fade) ──▶ Alleys
Alleys ──van door──▶ HeistToDungeon (ABRUPT cut to black, "awakening" text) ──▶ Dungeon
Dungeon ──exit──▶ DungeonToStairs (fade) ──▶ Stairs ──top door──▶ StairsToMountain ──▶ BossFight ──▶ Victory
Any mission ──defeat──▶ GameOver ──▶ retry that mission (scene reloaded)
```
The full, current design document is **Lunina_GDD.docx** in this folder.
`GameManager` runs this flow with the State pattern. See `Game/Assets/Scripts/Core`.

## Mission 1 — Bank Heist (top-down stealth)
* Walk (quiet) or sprint with Shift (fast, but emits noise).
* Collect loose loot (1 each). Hold **E** on the vault door to crack it (3 s, noisy). The vault holds 5.
* The quota is 6, so you must crack the vault. A guard patrols with a visible vision cone.
* Reach the getaway zone. The cut to black is instant: no fade, no sound tail.

## Alleys (intermediate) — rain and searchlights
* Collect 3 dropped money bags, then reach the van. Two guards patrol.
* Three searchlights sweep their cones; one that keeps the player in view raises the alarm: every guard nearby investigates.
* Puddles splash: each step in one is a noise. Crates are solid cover.

## Dungeon — The Keeper
* Dark, lit only by the player's small light. The Keeper is an offline FSM:
  **Idle → Patrol → (noise or glimpse) Search → (clear sight, high alert) Chase → caught = game over.**
* While calm, it wanders to interaction points: it rattles cell doors and whispers into grates.
  This tells the player where it is without showing it.
* What it says depends on its state, the player's distance and its alert level (`keeper.csv`).
* Find the key, then reach the stairwell.

## Whispering Staircase (intermediate) — vertical platforming
* Collect 4 of 5 "coins of the rate" (touch), climb to the door at the top.
* Spikes (−1 HP and a bounce), loose bricks that telegraph and drop, moving ledges, one-way ledges.
* Steps whisper the dollar rate as floating text; a pigeon in a tie remembers being a staircase.

## Mission 2 — Mount Olympus (platformer boss)
* The Colossus is far larger than the screen. Only its foot, hand and head enter the arena.
* **Phase 1 (100–66%) Stomp:** the foot tracks you from the sky, a red shadow telegraphs it, it slams,
  and shockwaves roll outward. Jump them.
* **Phase 2 (66–33%) + Beam:** the eye charges a flickering sight-line, locks, then fires a sweeping beam.
* **Phase 3 (33–0%) + Swipe, 25% faster:** the hand plants at the edge, trembles while a warning stripe
  blinks across the floor, then sweeps the ground lane. Get onto a platform.
* After each attack the boss is **vulnerable** for about 1.5 s and takes 4× damage (2× vs a 0.5× base).
  Hit the planted foot or the resting hand. Phase transitions are invulnerable roars.

## Next steps
* Replace placeholder shapes with authored low-poly sprites (`source/art/sprites` → `Assets/Art`).
* Grid A* for the Keeper (it currently steers straight and slides along walls).
* Voice clips: fill the `audio` column and drop clips into `Assets/Audio/Dialogue`.
* Turn hand-built scenes into prefabs once the layouts settle.
