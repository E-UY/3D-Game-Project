# Fixes applied

1. Split VectorRunPrototype.cs into one file per class (Unity needs the file name to match the MonoBehaviour name; the scene's bootstrap script was failing to load). PrototypeBootstrap.cs keeps the original .meta GUID so the scene reference still works.
2. TargetHealth: health is now set in Start, so maxHealth values set after AddComponent (35 / 50 / 80) are respected.
3. Ramp tilted the right way (-15 degrees) so it rises toward the arena instead of being a wall.
4. Target_Left and Target_High no longer spawn inside platforms.
5. Chaser no longer spawns inside ArenaCenter; it now uses a CharacterController (gravity, wall collision) and can't hit the player from far above/below.
6. Extraction zone moved in front of the exit tower (it was hidden behind it with a 1 m gap).
7. Kill plane at y = -20 respawns the player when they fall off the map.
8. Respawn disables/enables the CharacterController so the teleport actually sticks.
9. Ambient light set to Flat mode so the configured ambient colour applies; camera clears to solid colour.
10. Shader lookup has extra fallbacks to avoid a null-shader crash in builds.
11. "EXTRACTION COMPLETE" message stays on screen; magenta pillar uses a magenta material.

# Menus, animation, obstacles (rubric pass)

New scripts: GameMenu.cs, AnimationFactory.cs, LaserGate.cs, WeaponRecoil.cs.

1. GameMenu: main menu, controls, pause (Esc, freezes time), win screen with stats. Restart skips the title screen.
2. Escape is now owned by the pause menu (removed the old cursor toggle from PrototypePlayer).
3. PrototypePlayer: camera recoil kick, head bob, sprint/launch FOV. Ignores input while a menu is open.
4. ImpulseShotgun: ignores input while a menu is open (so clicking PLAY doesn't fire), triggers camera kick + weapon recoil.
5. AnimationFactory: builds legacy AnimationClips at runtime and plays them with the Animation component.
6. LaserGate: kinematic trigger hazard; 3 gates (corridor + 2 at the exit) slide via animation clips.
7. Extraction beacon: bobbing/pulsing cube above the goal. Spotlight on the goal (third light type).
8. TargetHealth.AliveCount feeds the HUD's HOSTILES counter and the win screen.

# Photo mode

9. PhotoMode.cs: P freezes the game (timeScale 0, so enemies, laser gate animations and the timer stop),
   detaches the camera and lets you fly it (WASD, mouse, Space/Ctrl, Shift). Hides the weapon and HUD.
   P again snaps the camera back to the player and resumes. Esc is ignored while in photo mode.

# Sound, particles, best time

10. GameAudio.cs: all sounds synthesized at startup (no audio files). Shotgun blast, target hit,
    looping 3D hum on each laser gate (louder up close), win jingle. Audio pauses with menus/photo mode;
    the win jingle ignores the pause so it plays over the win screen.
11. GameEffects.cs: ParticleSystems built in code. Muzzle flash (particles + 0.05 s point light),
    sparks where shots land (orange on walls, red on targets), bigger burst when a target dies.
12. Best time: saved with PlayerPrefs. Main menu shows it (with a RESET BEST button); win screen shows
    "NEW BEST TIME!" when you beat it.
