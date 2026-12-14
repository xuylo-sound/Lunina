# Lunina — 2D stealth horror (Unity 2022.3.62f3, URP 2D)

```
Lunina games/
├── Game/      Unity project (Assets, Packages, ProjectSettings). All scripts, scenes and prefabs live here.
└── source/    Raw authoring files: dialogue CSV/JSON, concept art, sprite sources, sound stems, design docs.
```
See `source/README.md` for the asset pipeline and `source/docs/GDD.md` for the design.

## Практика

[Геймдизайн-документ 3.2](source/docs/Lunina_GDD_v3.2.docx) · [Защита с таймером и звуками](source/docs/Demo.html) · [Результаты проверки](source/docs/Verification.md)

«Играть» запускает пролог о связисте Лу и его отце, часовщике Банка минут. Пробел или A пропускает вступление. Через «Главы» можно сразу перейти к ограблению. Банк продаёт повторы в обмен на годы будущего. В четвёртой главе нажмите прыжок повторно в воздухе. Четыре монеты откроют дверь, пятая подключит общую линию. Выбранная линия сохраняется при выходе с лестницы. Чтобы увидеть другой финал, повторите главы 4 и 5. Монета у голубя на лестнице активирует возврат с полным здоровьем до перезапуска главы. На Олимпе атакуйте при золотой надписи «УЯЗВИМ». В паузе доступны записи Лу и пять документов, по одному на главу.


[Монтаж на 5 минут, речь трёх участников и план проверки](source/docs/Practice.md) · [Черновик аттестационного листа](source/docs/Attestation-draft.docx)

Открывайте папку **Game**. Запуск из MainMenu. В меню «Главы» доступны уже достигнутые уровни. При повторном входе глава начинается сначала. Для сборки в редакторе используйте **Lunina → Build Windows x64**. Запускать Game/Builds/Windows-3.2/Lunina.exe вместе со всеми файлами из той же папки. Для обычного запуска пересоздавать сцены не требуется.

| Глава | Что продемонстрировать |
|---|---|
| Банк | Подбор добычи, взлом удержанием, шумный бег, отвлечение охраны броском, закрытый до выполнения цели выход |
| Подворотни | Обход луж, слежение прожекторов, тревога и поиск укрытия, сбор трёх мешков |
| Подземелье | Поиск ключа, погоня Хранителя, повтор главы при поражении |
| Лестница | Прыжки разной высоты, движущиеся платформы, уклонение от кирпичей, четыре монеты из пяти |
| Олимп | Уклонение от трёх видов атак и ответные удары, три фазы босса |

Приманка летит в последнем направлении движения до первой стены. Шкала тревоги показывает максимальную настороженность врагов и прожекторов. Кадры StoryCamera привязаны к порядку реплик в source/dialogue/narrative.csv. Если меняете количество строк, обновите планы в StoryCamera.cs. PixelArt.cs оформляет предметы и поверхности при загрузке, поэтому вид в режиме редактирования и старые превью отличаются от Play Mode.

## Run it
1. Open `Game/` in Unity Hub with **2022.3.62f3**.
2. Open `Assets/Scenes/MainMenu.unity` and press **Play** (ИГРАТЬ / НАСТРОЙКИ / ГЛАВЫ / ВЫХОД). You can also start directly in
   `BankHeist`, `Alleys`, `Dungeon`, `Stairs` or `MountOlympus`: the GameManager boots itself and starts the mission for whichever scene is open.

Chapters: 1 Ограбление (bank) → 2 Подворотни (rain, searchlights) → 3 Подземелье → 4 Шепчущая лестница (platforming) → 5 Олимп (boss).
The full design document is `source/docs/Lunina_GDD_v3.docx`; sound sources are listed in `source/audio/SOUND_SOURCES.md`.
3. If you edit the layouts or dialogue: run **Lunina > Build Prototype Scenes**, or **Lunina > Import Dialogue**
   if only the dialogue changed.

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move | WASD / arrows | Left stick |
| Lure in facing direction (8 s cooldown) | Q | RB |
| Skip story camera | Space | A / South |
| Sprint (noisy) | Left Shift | LB |
| Interact (hold on the vault) | E | Y / North |
| Jump (press again mid-air on stairs) | Space | A / South |
| Attack (boss arena) | J / left mouse | X / West |
| Pause (settings inside) | Esc | Start |

## Code map (`Game/Assets/Scripts`, assembly `Lunina.Runtime`)
| Folder | Contents |
|---|---|
| `Core/` | `GameManager` (persistent, self-bootstrapping), `GameState` base, `States/` (Mission, Transition, GameOver, Victory), `EventBus` and `GameEvents` structs, `PlayerLocator`, `GameSettings` (PlayerPrefs) |
| `Audio/` | `AudioService` (pooled one-shots, volume groups), `SoundLibrary` (all cues), `AmbienceLoop`, `RandomSoundEmitter`, `FootstepAudio` |
| `Hazards/` | `BrickDropper`, `Spikes`, `MovingPlatform` (the staircase) |
| `Vfx/` | `VfxService` (particles + floating text), `PostFxService` (bloom, vignette, pulses), `ParticlePresets` |
| `Dialogue/` | `DialogueSystem` (subtitles: event-bus barks and blocking narrative sequences), `DialogueTrigger` (proximity- and alert-rule barks), `DialogueSelector` (weighted, cooldown, alert-band selection), `DialogueParser` (CSV/JSON), `DialogueDatabase` (ScriptableObject) |
| `AI/` | `EnemyAI` (FSM: Idle/Patrol/Search/Chase/Interact), `EnemyStates`, `EnemyPerception` (vision cone, hearing, alert), `NavGrid2D` (A* over the wall Tilemap), `InteractionPoint`, `VisionConeRenderer`, `Searchlight` |
| `Player/` | `InputReader` (Input System, bindings in code), `PlayerTopDownController`, `Interactor` and `IInteractable`, `PlatformerController2D`, `PlayerMeleeAttack` |
| `Missions/` | `Collectible`, `Vault` (hold-to-crack, noisy), `ObjectiveTracker`, `MissionExitTrigger`, `ExitBeacon`, `Puddle`, `WhisperZone` |
| `Boss/` | `BossController` (phases, attack loop, vulnerability windows), `BossAttack` base, `StompAttack`, `BeamAttack`, `SwipeAttack`, `BossHurtbox`, `BossHealthBar` |
| `Combat/` | `Health` and `IDamageable`, `DamageZone`, `DamageFeedback`, `PlayerHealthRelay` |
| `UI/`, `Utils/` | Code-built UI (`ScreenFader` + loading indicator, `HudUI` + title cards, `MainMenuController`, `SettingsMenu`, `PauseMenu`, `UiButtonFx`), coroutine `Tween` library, `CameraRig2D`, `SirenLight` |
| `Editor/` | `PrototypeSceneBuilder` (6 greybox scenes from ASCII maps, app icon), `DialogueImporter`, `AudioAssetImporter`, `CharacterArtImporter`, `ScenePreviewCapture` |

Systems talk through `EventBus` (struct events, no allocations) rather than direct references.
For example, an NPC asks for a subtitle and the exit trigger reports mission completion,
and neither knows the GameManager or the DialogueSystem exists.

## Tests (`Game/Assets/Tests`)
* **EditMode** `DialogueTests`: the CSV/JSON parser, alert bands, cooldowns, no back-to-back repeats, `{token}` templates.
* **PlayMode** `GameFlowTests`: two scenarios including an end-to-end run in the generated scenes. Every sound cue present → menu, settings →
  loading indicator, chapter card, pause → bank (locked exit, loot, vault) → alleys (bags, searchlight alarm, van) →
  instant cut to black → dungeon (search, chase, game over, retry, A*) → stairs (spikes, bricks, coins, exit beacon) →
  boss through all 3 phases → victory → ending. Takes about 2.5 min, because the narrative plays in real time.

In the editor, use Window > General > Test Runner. Headless:
```
Unity.exe -batchmode -nographics -projectPath Game -runTests -testPlatform PlayMode -testResults results.xml
```
