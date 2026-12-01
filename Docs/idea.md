# Build a Mobile Game: Don't Touch the Red

Act as an experienced Unity mobile game developer and mobile UI/UX designer. Build a complete, polished, production-ready Android arcade game in **Unity (C#)** called **Don't Touch the Red**.

Build in phases (see section 12). Get the core game playable and fun first, then add the remaining screens and features.

---

## 1. Game Concept

A simple, addictive, one-finger reflex game.

Coloured circles appear at random positions on the screen. The player taps safe circles to earn points and must never touch a red circle.

| Circle | Inner mark | Effect |
|---|---|---|
| Green | "+1" | +1 point |
| Blue | "+3" | +3 points (rarer, shorter-lived) |
| Red | "✕" | Game over |

- Missing a circle does not penalise the player.
- Circles disappear after a short time. A thin ring around each safe circle shows how much time it has left.
- The game speeds up continuously as the score rises (section 5).
- The whole game is playable with one finger.

**Accessibility:** every circle carries its inner mark (+1, +3, ✕) in addition to its colour, so colour-blind players can tell them apart. Never rely on colour alone.

---

## 2. Design Direction

A premium, minimalist arcade look: dark and calm, with soft glows on the circles. No neon, heavy gradients or distracting animation.

### Colour tokens

| Token | Hex | Use |
|---|---|---|
| Background | `#0E1116` | App background |
| Play area | `#12161C` | Rounded play-field panel |
| Surface | `#171B22` | Cards, secondary buttons |
| Border | `#252B35` | 1 dp borders, dividers, empty progress tracks |
| Text primary | `#E8EAED` | Main text |
| Text secondary | `#9AA3AF` | Labels, captions (keep ≥ 4.5:1 contrast) |
| Green (safe) | `#3DDC84` | Green circles, primary buttons, Beginner tag |
| Blue (bonus) | `#4C8DFF` | Blue circles, Daily Challenge accents, Intermediate tag |
| Red (danger) | `#FF4D4F` | Red circles |
| Red text | `#FF8A8C` | Expert tag text on dark backgrounds |

Text and icons placed on a coloured circle or green button use `#0E1116`.

### Typography

- Headings and numbers: **Space Grotesk** (Bold 700).
- Body and UI: **Inter** (400 / 500 / 600).
- Bundle both fonts in the app (both are under the SIL Open Font License). Don't download fonts at runtime.
- Score during play: 64 sp. Final score on Game Over: 96 sp. Section labels: 12 sp, uppercase, letter-spaced.

### Shape and effects

- Corner radius: 14 dp (icon buttons), 16–20 dp (cards and buttons), 28 dp (play area and dialogs).
- Circle glow: a soft coloured shadow (about 30% opacity, 24–32 dp blur). Red circles also get a faint 6–8 dp halo ring.
- Spawn animation: fade and scale in from 60% to 100% over about 120 ms.
- Disappear animation: fade and scale out over about 100 ms.
- Tap feedback: a quick ripple ring, plus a floating "+1" or "+3" that drifts up and fades out.
- Touch targets ≥ 48 dp. Primary buttons are 60–64 dp tall and full width.

### Reference design

All screens are mocked up on this design canvas. Match it:
https://claude.ai/artifact/T4ivhfrcdAAqoibgyk2Rhf

---

## 3. Screens

No placeholder screens and no buttons that don't work.

### Home
- Settings icon button (top right).
- Logo: a large red ✕ circle with a small green and a small blue circle beside it.
- Title "Don't Touch the Red" and the tagline "Tap the safe circles. Never the red."
- Best score card.
- Large green **Play** button.
- **Daily Challenge** button showing today's target (e.g. "Reach 60").
- Statistics: games played, highest score, achievements unlocked (e.g. 7/12).
- A small key at the bottom: +1 Green, +3 Blue, ✕ Game over.

### How to Play (first game only)
- Shown as a card over the play area the first time Play is pressed, then never again (store a flag).
- Explains the three circles, the countdown ring, and that the game gets faster.
- One button: "Got it — start".

### Gameplay
- Top bar: Pause button (left), current score (centre), best score (right).
- Under the score: a level tag (e.g. "LEVEL 3 · INTERMEDIATE", coloured by phase) and a thin progress bar toward the next level.
- When the score passes the best score, the best-score slot changes to "NEW BEST" in green.
- Rounded play area below the top bar. Circles spawn only inside it.
- "Level up" banner: a small, non-blocking card at the bottom for about 1.5 s whenever a new level starts.
- Achievement unlocks use the same banner style.
- Haptic feedback on every tap of a safe circle, and a stronger one on game over (if vibration is on).

### Paused
- The game is dimmed behind and the circles freeze.
- Current score at the top.
- Card with **Resume** (green), **Restart** and **Home**, plus quick sound and vibration toggles.
- The game pauses automatically when the app goes to the background.

### Game Over
- Red ✕ icon, "Game over", "You touched the red."
- Final score (large).
- Comparison card: best score, a progress bar showing how close this run came, and text such as "86 more to beat your best" or "New best!".
- **Revive** button: "Watch a short ad · N left" (up to 3 per run). It appears only if an ad is loaded and the run has revives left.
- Green **Play again** button, plus **Home** and **Share score** buttons.

### Daily Challenge
- Back button, title and today's date.
- Target card (e.g. "Reach 60 points in one run"), with the note "Everyone gets the same circles today. New challenge every midnight."
- Your best score today, with a progress bar toward the target.
- Streak: consecutive days the target was met, shown as a 7-segment bar.
- Green **Start challenge** button.

### Settings
- Sound & feel: Sound effects, Music, Vibration toggles.
- Themes: a grid of background themes. Locked ones show a lock icon and the score needed to unlock them (e.g. Midnight and Graphite open, Forest at 150, Ocean at 300).
- About: Privacy policy (opens a hosted URL), About the game.
- Version number at the bottom.

### App icon
- Dark rounded square (`#0E1116`), a large red circle with a ✕, and a small green and a small blue circle. Provide an adaptive icon (foreground and background layers) plus a monochrome layer for themed icons.

---

## 4. Gameplay Mechanics

Implement:
- Random circle positions inside the play area only, never under the top bar or the system navigation and gesture areas.
- Accurate tap detection by distance from the circle's centre, with a small 4 dp forgiveness margin for safe circles. Red circles get no extra margin.
- Each circle has its own lifetime and countdown ring.
- Progressive difficulty (section 5).
- Score calculation.
- Persistent best score and statistics.
- Pause and resume.
- Game-over detection.
- Restart in under one second from Game Over.

### Fair spawning (always enforced)
- Circles never overlap each other. Keep a minimum gap of 16 dp between edges.
- Never spawn a red circle within 80 dp of the last tap position for 300 ms after a tap.
- Whenever a red circle is visible, at least one green or blue circle must also be on screen.
- If a valid position can't be found after about 20 tries, skip that spawn rather than place a circle unfairly.

---

## 5. Progression and Difficulty

Difficulty rises continuously with the score and has no upper limit, like the Chrome Dinosaur Game.

### Levels
- Level = floor(score / 50) + 1.
- Phases: **Beginner** (levels 1–2, score 0–99), **Intermediate** (levels 3–5, 100–249), **Expert** (level 6+, 250+).
- At each new level, show the "Level up" banner. Never pause gameplay for it.

### Per-level values

Start at level 1 and change the values at each new level as follows:

| Parameter | Level 1 | Change per level | Limit |
|---|---|---|---|
| Spawn interval | 900 ms | × 0.87 | floor 220 ms |
| Green lifetime | 1600 ms | × 0.88 | floor 450 ms |
| Blue lifetime | 70% of green | — | — |
| Max circles on screen | 2 | +1 every two levels | max 8 |
| Red chance | 15% | rises to 40% by level 9 | cap 40% |
| Blue chance | 10% | constant | — |
| Circle diameter | 96 dp | × 0.95 | floor 52 dp |

Reference values:

| Level | Score | Phase | New circle every | Circle stays | Max on screen | Red | Size |
|---|---|---|---|---|---|---|---|
| 1 | 0–49 | Beginner | 0.90 s | 1.60 s | 2 | 15% | 96 dp |
| 2 | 50–99 | Beginner | 0.79 s | 1.41 s | 3 | 20% | 91 dp |
| 3 | 100–149 | Intermediate | 0.68 s | 1.24 s | 3 | 24% | 87 dp |
| 4 | 150–199 | Intermediate | 0.59 s | 1.09 s | 4 | 28% | 82 dp |
| 5 | 200–249 | Intermediate | 0.52 s | 0.96 s | 4 | 31% | 78 dp |
| 6 | 250–299 | Expert | 0.45 s | 0.85 s | 5 | 34% | 74 dp |
| 7 | 300–349 | Expert | 0.39 s | 0.75 s | 5 | 36% | 71 dp |
| 8 | 350–399 | Expert | 0.34 s | 0.66 s | 6 | 38% | 67 dp |
| 9 | 400–449 | Expert | 0.30 s | 0.58 s | 6 | 40% | 64 dp |
| 10 | 450–499 | Expert | 0.26 s | 0.51 s | 7 | 40% | 60 dp |
| 11+ | 500+ | Expert (endless) | down to 0.22 s | down to 0.45 s | 8 | 40% | down to 52 dp |

### Smoothing
- Within each level, move every value gradually from the current level's value to the next level's, based on how far the player is through that level's 50 points. The difficulty must never jump suddenly.

### Endless mode (score 500+)
- Every further 50 points, cut the spawn interval and lifetime by another 3%, until they reach their floors.

### Tuning
- Keep every difficulty value in one config file (e.g. `DifficultyConfig.cs`) so it can be tuned without touching game logic.

---

## 6. Retention Features

Keep these lightweight. They must never distract from the core game.

- **Personal best** tracking.
- **Daily challenge:** a fixed target score each day. The circle sequence comes from a random seed based on the date (e.g. `yyyyMMdd`), so every player gets the same run that day. Track your best score today and your streak of days hitting the target.
- **Achievements** (12), for example: first game, score 10 / 50 / 100 / 150 / 250 / 500, reach Expert, 10 blues in one run, 7-day challenge streak, 100 games played, first revive. Show the unlock banner in-game.
- **Unlockable background themes**, unlocked by best score (e.g. Forest at 150, Ocean at 300). Themes change only the background colours; circle colours stay the same.
- **Statistics:** total games played, highest score, achievements unlocked.

---

## 7. Monetisation (Google AdMob)

Keep ads in their own module behind an interface (e.g. `AdsManager`) so they can be configured, switched off or replaced later. Use Google's test ad unit IDs during development.

- **Rewarded ad, revive:** after game over, watch an ad to continue with the score kept. Up to 3 revives per run, each needing its own ad (`MaxRevivesPerRun` in `DifficultyConfig`). The button shows how many are left. On revive, clear every red circle from the screen and give the player a 1.5 s grace period before new circles appear.
- **Rewarded ad, shield start:** a "Start with a shield" card on Home (only while a rewarded ad is loaded). After the ad, the run starts with a shield: the first red touched is removed instead of ending the game. A shield icon shows in the HUD while it's active. Not available for the Daily Challenge, which stays the same for everyone.
- **Interstitial ad:** show it only after a game ends, and no more often than every 3 games and at least 2 minutes apart. Never show it on the first session of the day.
- No ads during active gameplay.
- No ads on app launch.
- Use Google's User Messaging Platform (UMP) for ad-consent requirements before loading ads.
- If an ad fails to load, hide the Revive button and carry on normally.

---

## 8. Technical Requirements

- **Engine:** Unity 6 LTS (project created with Unity 6000.6.11f1), 2D, Universal Render Pipeline (the "Universal 2D" template). Project folder: `DontTouchTheRed/`.
- **Language:** C#.
- **UI:** Unity UI (uGUI) with TextMeshPro for every screen, built from code. A single Screen Space Overlay canvas scaled by the device's display density, so 1 canvas unit = 1 dp (Android's `densityDpi / 160`).
- **Game rendering:** circles are pooled uGUI `Image`s (glow, red halo, countdown ring as a radial-filled image, body, inner mark) on their own sub-canvas, driven from `Update()`. Shapes are generated procedurally at startup, so there are no image files. The game logic is plain C# classes with no `UnityEngine` dependency, advanced with `Time.deltaTime` each frame, so speed stays the same at any refresh rate (60, 90 or 120 Hz). Clamp very large frame deltas (e.g. after a hitch) so circles never expire unseen.
- **Units:** all sizes in code are dp. `DisplayScale` reads the Android density and scales the canvas. If a screen is smaller than 320 × 560 dp, it scales down to fit.
- **Architecture:** separate folders and assembly definitions under `Assets/Scripts/`:
  - `Game/`: engine, spawner, difficulty, collision, game state machine. Pure C#, unit-tested.
  - `Presentation/`: circle views, pools, input, effects. MonoBehaviours.
  - `UI/`: screens, theme tokens.
  - `Data/`: persistence.
  - `Ads/`: the `IAdsManager` interface and its AdMob implementation.
  - `Platform/`: haptics and share bridges.
  - `Editor/`: scene and prefab builder scripts, and command-line build scripts.
- **Scene setup in code:** scenes and prefabs are generated by an editor script (menu: *Tools → Build Game Scene*) rather than hand-assembled, so the setup is reproducible.
- **Input:** the Input System package (touch), reading only the first touch.
- **Persistence:** a versioned JSON save file in `Application.persistentDataPath` (written atomically: write a temp file, then replace) for scores, statistics, settings, achievements, themes, the daily challenge and the first-run flag. Use `PlayerPrefs` only for trivial flags, if at all.
- **Randomness:** use our own seeded RNG (e.g. xorshift) rather than `UnityEngine.Random`, so the daily challenge sequence is identical on every device and Unity version.
- **Haptics:** a small Android bridge that calls `View.performHapticFeedback` through `AndroidJavaObject` (no VIBRATE permission). Don't use `Handheld.Vibrate`, because it adds the VIBRATE permission. Respect the vibration setting.
- **Audio:** preloaded `AudioClip`s (decompressed on load) played through a few `AudioSource`s for short effects. Music is optional and loops quietly. Respect each toggle. (Implemented: every sound and the music loop are synthesised in code at startup, so there are no audio files to license.)
- **Share:** the Android share sheet (`Intent.ACTION_SEND`) via `AndroidJavaObject`, with a short text such as "I scored 142 in Don't Touch the Red. Can you beat it?". No special permissions.
- **Android build:** IL2CPP scripting backend, ARM64 (plus ARMv7 only if needed), Android App Bundle (`.aab`) for the Play Store. Minimum API level 26 (Android 8.0, the lowest Unity 6.6 supports; the original spec asked for 24), target API level set to the latest stable level.
- **Screens:** portrait only. Edge-to-edge, using `Screen.safeArea` to keep the top bar and play area clear of notches, cut-outs and gesture areas. Support small to large phones and different aspect ratios.
- **Lifecycle:** pause automatically in `OnApplicationPause(true)` and `OnApplicationFocus(false)`. Resume only when the player taps Resume. Rotation is locked to portrait. Survive process death without crashing (save the in-progress run on pause, or end it cleanly).
- **Permissions:** the game itself needs only `INTERNET` and `ACCESS_NETWORK_STATE` (for ads). Check the merged manifest, because plugins can add permissions. Decision (Phase 5): keep the permissions the Google Mobile Ads SDK adds (`AD_ID`, the Privacy Sandbox `ACCESS_ADSERVICES_*`, `WAKE_LOCK`, `FOREGROUND_SERVICE`), as every AdMob app does; removing `AD_ID` noticeably lowers ad revenue. Declare the advertising ID in the Play Console.
- **Size:** keep the app lightweight. Strip unused engine modules and packages, use managed code stripping, and avoid third-party assets other than the AdMob plugin. Target under about 40 MB download.
- **Performance:** a steady 60 FPS or higher (request the display's highest refresh rate and set `Application.targetFrameRate` to it; some phones, e.g. OnePlus with Game Space, still cap apps at 60 Hz). No GC allocations per frame in the game loop: pool circles and effects, and avoid LINQ, string formatting and boxing in `Update()`. Update score text only when the score changes.
- **Testing:** the Unity Test Runner (EditMode tests) for the pure C# game logic.

---

## 9. Store Readiness

- A privacy policy hosted at a public URL, linked from Settings and the Play Console (required with AdMob).
- A completed Data safety form in the Play Console, declaring AdMob's data collection.
- Content rating questionnaire completed. Don't target children, to avoid Families-policy requirements unless you plan for them.
- Release build: IL2CPP, managed stripping, R8 minification for the Java/Kotlin plugin code, signed `.aab` with a release keystore that is kept out of version control.

---

## 10. Important Development Rules

- Working gameplay comes before extra features.
- Keep the design consistent with the colour, type and spacing tokens above.
- Keep the code modular and maintainable.
- Avoid unnecessary dependencies.
- No complicated game mechanics beyond what is described here.
- Test every gameplay interaction, including pause/resume, backgrounding the app, revive and restart.
- Fix crashes, rendering issues and performance problems.
- No placeholder screens or non-functional buttons.

---

## 11. Testing Checklist

- Tapping red always ends the game. Tapping just outside a circle does nothing.
- Circles never spawn off-screen, under the top bar, or overlapping each other.
- Level-ups happen at exactly 50, 100, 150… and the difficulty rises smoothly between them.
- The game feels the same speed on 60 Hz and 120 Hz screens.
- Pressing Home mid-game pauses it. Returning shows the Paused screen.
- Best score, statistics and settings survive an app restart.
- The daily challenge gives the same circle sequence on two devices on the same day.
- Revive works once per run, and the Revive button is hidden when no ad is available.
- Unit tests (Unity Test Runner, EditMode) cover the difficulty curve, the spawn rules, the score calculation and the daily-challenge seed.
- The profiler shows no per-frame GC allocations during gameplay.

---

## 12. Build Order

1. **Core game:** game screen, spawning, tapping, scoring, game over, restart, difficulty curve.
2. **Screens:** Home, How to Play, Pause, Game Over, Settings, with persistence of best score and settings.
3. **Retention:** statistics, achievements, themes, daily challenge.
4. **Ads:** AdMob module with consent, rewarded revive and interstitials.
5. **Polish:** animations, haptics, sounds, app icon, store readiness.

Finish and test each phase before starting the next.

---

## 13. Final Objective

A complete, polished Android game that feels like a professionally designed casual arcade game.

The player should be able to:
1. Open the app.
2. Tap Play.
3. Immediately understand the rules.
4. Play a complete session.
5. See their score.
6. Restart within seconds.

The most important goal: **extremely simple to understand, but difficult to master.**