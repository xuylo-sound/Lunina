# source/ — raw asset workspace

Everything here is **authoring material**. It sits outside the Unity project (`../Game`), so Unity never
imports half-finished files, and big raw files (PSDs, Blender scenes, multitrack stems) stay out of `Assets/`.
Only finished, exported files get copied or compiled into `Game/Assets/`.

| Folder | What goes here | How it reaches the game |
|---|---|---|
| `dialogue/` | Dialogue tables (`*.csv` or `*.json`) | Unity menu **Lunina > Import Dialogue** compiles each file into `Game/Assets/Resources/Dialogue/<name>.asset` |
| `art/concepts/` | Mood boards, paintovers, concept sheets | Reference only |
| `art/references/` | Photo and film references | Reference only |
| `art/sprites/` | Source files (`.psd`, `.aseprite`, `.blend`) | Export PNGs to `Game/Assets/Art/` |
| `audio/stems/` | Multitrack music stems | Mix down and export to `Game/Assets/Audio/Music/` |
| `audio/sfx/` | Raw SFX recordings | Trim and export `.wav`/`.ogg` to `Game/Assets/Audio/SFX/` |
| `audio/voice/` | Raw voice takes | Export clips named after the CSV `audio` column to `Game/Assets/Audio/Dialogue/` |
| `audio/music/` | Mastered music | Export to `Game/Assets/Audio/Music/` |
| `docs/` | Design docs | — |

## Dialogue format

CSV with a header row. Columns can be in any order. Only `context` and `text` are required.

| column | meaning |
|---|---|
| `id` | Unique key. Used for per-line cooldowns. Defaults to `<file>_<row>`. |
| `context` | Situation tag (see below). |
| `speaker` | Name shown above the subtitle. |
| `text` | The line. Supports `{tokens}` such as `{player}` (see `DialogueTemplate.Globals`). |
| `min_alert`, `max_alert` | Alert band, 0..1, in which the line may play. Use these for calm and angry variants. |
| `weight` | Relative pick chance. |
| `cooldown` | Seconds before this exact line may repeat for the same NPC. |
| `duration` | Seconds on screen. Empty means it is derived from the text length or the voice clip. |
| `audio` | Voice clip file name without extension, looked up in `Assets/Audio/Dialogue`. |

Rows whose first cell starts with `#` are comments. Use `.` as the decimal separator.

### Context conventions

* **NPC barks** (`keeper.csv`, `guard.csv`):
  * `idle`, `patrol`, `search`, `chase`, `interact`: ambient lines for the NPC's current FSM state.
  * `<state>_near`: same, but only when the player is within 4 m.
  * `<state>_start`: played once when the NPC enters that state, e.g. `chase_start`.
  * `interact_<thing>`: played by an `InteractionPoint`, e.g. `interact_cell`.
  * `caught`: played when the NPC catches the player.
* **Narrative** (`narrative.csv`): `seq_*` contexts are played in file order by the GameStates.
  * `seq_heist_intro`: start of the heist.
  * `seq_wake`: the abrupt cut into the dungeon.
  * `seq_ascend`: dungeon to mountain.
  * `seq_gameover`: after a defeat.
  * `seq_victory`: after the boss is beaten.

JSON alternative, with the same field names: `{ "entries": [ { "id": "x", "context": "patrol", "text": "..." } ] }`
