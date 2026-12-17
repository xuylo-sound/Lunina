# Lunina — 2D stealth horror (Unity 2022.3.62f3, URP 2D)

```
Lunina games/
├── Game/      Unity project (Assets, Packages, ProjectSettings). All scripts, scenes and prefabs live here.
└── source/    Raw authoring files: dialogue CSV/JSON, concept art, sprite sources, sound stems, design docs.
```
See `source/README.md` for the asset pipeline and `source/docs/GDD.md` for the design.

## Практика

[Геймдизайн-документ 3.2](source/docs/Lunina_GDD_v3.2.docx) · [Защита с таймером и звуками](source/docs/Demo.html) · [Результаты проверки](source/docs/Verification.md)

В сборке доступны пролог и десять глав. Пятая монета на лестнице открывает дверь и включает громкую связь. После победы над Колоссом Лу получает телефон и бежит во дворы. За калиткой начинается служебная улица. У ворот Лу находит планы банка и возвращается за четырьмя цифрами кода. Из тайной комнаты Лу попадает в Нижний архив. За двойной дверью начинается финальный бой. После победы Лу освобождает отца. Концовка одна.

[Монтаж на 5 минут, речь трёх участников и план проверки](source/docs/Practice.md) · [Черновик аттестационного листа](source/docs/Attestation-draft.docx)

Открывайте папку **Game**. Запуск из MainMenu. В меню «Главы» доступны уже достигнутые уровни. При повторном входе глава начинается сначала. Для сборки в редакторе используйте **Lunina → Build Windows x64**. Запускать Game/Builds/Windows-FinalArt/Lunina.exe вместе со всеми файлами из той же папки. Для обычного запуска пересоздавать сцены не требуется. Спрайты глав 8–10 находятся в Game/Assets/Resources/FinalArt. Для обновления из perosnalsource используйте Lunina → Import Final Art.

| Глава | Что продемонстрировать |
|---|---|
| Банк | Подбор добычи, взлом удержанием, шумный бег, отвлечение охраны броском, закрытый до выполнения цели выход |
| Подворотни | Обход луж, слежение прожекторов, тревога и поиск укрытия, сбор трёх мешков |
| Подземелье | Радиус обзора до 4,2 единицы. Стены и решётки преграждают свет. Короткие кольца в тумане указывают примерное место шагов или голоса Хранителя. Найти ключ и лестницу. |
| Лестница | 104 ряда, 30 площадок, 15 мест падения кирпичей. Собрать все пять монет. Любой урон сбрасывает подъём и монеты |
| Олимп | Уклонение от трёх видов атак и ответные удары, три фазы босса |
| Дворы после закрытия | E / Y — спрятаться в баке и выйти после прохода патрульного. У стрелок повернуться вверх и бросить приманку в нишу. Когда часовой свернёт, пересечь второй двор мимо двух патрулей. Перед последним есть ещё один бак. |
| Служебная улица | Выйти из бака до подхода собаки, обойти оранжевые круги и отвлечь часового. За ним у первой клумбы есть бак. Пройти мимо двух патрулей и кинолога с собакой ко входу в банк. При хватке быстро нажать E / Y пять раз. |
| Комната за планом | В десяти кабинетах спрятаны четыре цифры и тайный проход. ГБР проверяет оба ряда комнат. E / Y — взаимодействие. Сверяйте записку с порядком символов на часах. После отвлечения часового есть 12 секунд. При поимке записка сохраняется. Код вводится цифрами или крестовиной и A. Backspace / B стирает цифру. |
| Нижний архив | WASD / левый стик — идти, мышь / стрелки влево и вправо / правый стик — поворачивать. ЛКМ, пробел или RT — выстрелы с интервалом 0,2 с. ПКМ / LT — пять струй в конусе 48° на 3,5 клетки. Демона гасят шесть обычных попаданий или два залпа. R / X — заправка за 1,5 с. При пустом магазине она начинается автоматически. Два попадания по Лу за 3 с завершают попытку. Следовать по кабелю с белой изолентой до двойной двери. |
| Последняя смена | WASD / левый стик — движение, мышь / правый стик — прицел, ЛКМ / RT — стрелять водой, ПКМ / LT — мощный залп (в обеих главах 5 зарядов, тройной урон, пауза 0,66 с), R / X — заправка. У Лу три жизни, у босса 360 очков здоровья. При половине здоровья Магнат ускоряется и снимает по два сердца. После поражения Магнат отматывает бой к началу. Пробел / A — следующая реплика, Enter / Y — перейти к бою. Следить за разметкой на циферблате. |

Приманка летит в последнем направлении движения до первой стены, максимум на три единицы. Охрана слышит звон при приземлении. В главах 6–8 приманка отвлекает и патрульных, и часовых, пока они не бросились в погоню. При попадании в поле зрения растёт тревога. Чтобы избежать поимки, скройтесь из виду и уйдите с места, где Лу видели в последний раз. Shift / LB в главах 1–3 и 6–9 даёт до 4 секунд бега со скоростью ГБР (4,2 ед./с). После 0,8 секунды ходьбы или покоя запас восстанавливается за 5 секунд. После истощения нужно вернуть 40% запаса. Лай у бака привлекает ближайшего бойца. При хватке на открытом месте пёс не зовёт охрану. Шкала тревоги показывает максимальную настороженность врагов и прожекторов. Кадры StoryCamera привязаны к порядку реплик в source/dialogue/narrative.csv. Если меняете количество строк, обновите планы в StoryCamera.cs. PixelArt.cs оформляет предметы и поверхности при загрузке, поэтому вид в режиме редактирования и старые превью отличаются от Play Mode.

## Run it
1. Open `Game/` in Unity Hub with **2022.3.62f3**.
2. Open `Assets/Scenes/MainMenu.unity` and press **Play** (ИГРАТЬ / НАСТРОЙКИ / ГЛАВЫ / ВЫХОД). You can also start directly in
   `BankHeist`, `Alleys`, `Dungeon`, `Stairs`, `MountOlympus`, `Courtyards`, `ServiceStreet`, `HiddenRoom`, `LowerArchive` or `LastShift`: the GameManager boots itself and starts the mission for whichever scene is open.

Chapters: 1 Ограбление (bank) → 2 Подворотни (rain, searchlights) → 3 Подземелье → 4 Шепчущая лестница (platforming) → 5 Олимп (boss) → 6 Дворы после закрытия → 7 Служебная улица → 8 Комната за планом → 9 Нижний архив → 10 Последняя смена.
The full design document is `source/docs/Lunina_GDD_v3.2.docx`; sound sources are listed in `source/audio/SOUND_SOURCES.md`.
3. If you edit the layouts or dialogue: run **Lunina > Build Prototype Scenes**, or **Lunina > Import Dialogue**
   if only the dialogue changed.

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move | WASD / arrows | Left stick |
| Lure in facing direction (8 s cooldown) | Q | RB |
| Skip story camera | Space | A / South |
| Sprint (noisy) | Shift | LB |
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
| `Editor/` | `PrototypeSceneBuilder` (11 scenes, app icon), `DialogueImporter`, `AudioAssetImporter`, `CharacterArtImporter`, `ScenePreviewCapture` |

Systems talk through `EventBus` (struct events, no allocations) rather than direct references.
For example, an NPC asks for a subtitle and the exit trigger reports mission completion,
and neither knows the GameManager or the DialogueSystem exists.

## Menu and ending music

The menu loops `INTRO.mp3` until the first victory over the final boss. The winning hit starts
`OUTRO.mp3` and saves `Lunina.Completed` in PlayerPrefs. The same loop continues through the
ending, credits and menu. Combat sounds stop at the winning hit. The ending keeps the clock
animation and subtitles silent so only the music plays. After victory, «Выбрать музыку» below
«Выход» switches the menu between sense of serenity (OUTRO, initially selected) and aspersion
(INTRO). PlayerPrefs stores the choice in `Lunina.MenuOutro`. Repeat victories still play OUTRO
through the credits and restore the chosen track when the menu opens.
Both tracks use the «Музыка» slider.
Older saves only record chapter access, so they need a victory in this version to switch themes.

The credits move from the top of the screen to the bottom for 33.5 seconds. Press Space
to return to the main menu immediately. The menu also opens automatically after the last credit.

## Chapter ambience

Each chapter loops one fixed recording from `source/audio/music`. Chapter 5 uses the «Музыка»
slider for the Colossus battle track. The other chapters use «Окружение» for ambience.
The same assignment applies on retries and when selecting chapters from the menu.

| File | Recording | Chapters |
|---|---|---|
| `1.mp3` | ambience | 2 |
| `m m.wav` | Colossus battle | 5 |
| `2.mp3` | Track 2 | 3, 7 |
| `3.wav` | guts wet | 1, 6, 9 |
| `4.wav` | cry in agony | 4, 8, 10 |

Rain and wind remain scene effects.

## Tests (`Game/Assets/Tests`)
* **EditMode** `DialogueTests`: the CSV/JSON parser, alert bands, cooldowns, no back-to-back repeats, `{token}` templates.
* **PlayMode** `GameFlowTests`: eight scenarios including an end-to-end run in the generated scenes. Every sound cue present → menu, settings →
  loading indicator, chapter card, pause → bank (locked exit, loot, vault) → alleys (bags, searchlight alarm, van) →
  instant cut to black → dungeon (search, chase, game over, retry, A*) → stairs (spikes, bricks, coins, exit beacon) →
  boss through all 3 phases → phone → courtyard → service street → bank plans → keypad → safe room. A virtual gamepad also checks both failure paths and a successful crossing.

In the editor, use Window > General > Test Runner. Headless:
```
Unity.exe -batchmode -nographics -projectPath Game -runTests -testPlatform PlayMode -testResults results.xml
```
