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

# Landing page

10. LandingPage.cs: new main menu. Title with chromatic split + periodic glitch, staggered fade/slide intro, angular
    (chamfered) menu buttons with accent-colour highlight, operation brief card (live hostile count), HUD corner brackets,
    scrolling warning ticker, scanlines and vignette. Mouse hover/click and keyboard (W/S or arrows + Enter) both work.
11. MenuCameraRig.cs: while the main menu is open, a second camera flies a looping spline through the actual level.
    Player camera, weapon and HUD are hidden until the run starts, then control returns to the player camera.
12. UiArt.cs: procedural UI sprites (gradient, vignette, scanlines, 9-sliced chamfer) so no imported art is needed.
13. LandingButton.cs: forwards pointer hover/click to the page.
14. GameMenu.BuildMainMenu now just calls LandingPage.Build(). PrototypeBootstrap.BuildMenus also creates the camera rig.
    Menu animation uses unscaled time because Time.timeScale is 0 while any menu is open.

# Dash and momentum

- PrototypePlayer: Left Ctrl dash (burst in the steering direction, or forward with no input). 2 charges, one regained
  every 1.4s; air dashes cancel the fall. Dash speed becomes "momentum", separate from the shotgun's impulse.
- Bunny hop: momentum is only worn down by ground friction after a short window (0.12s) following landing or the end of a
  dash. Jump inside the window (jump presses are buffered 0.15s early) and ~92% of the speed carries into the air, where
  drag is very light. Jump late and the speed is gone. Hitting a wall slides along it instead of stopping dead.
- HUD: dash charge pips at the bottom centre. Controls screen, instruction line and README updated.
- Tunables (public fields on PrototypePlayer): dashSpeed, dashDuration, maxDashCharges, dashRechargeTime, bhopWindow,
  jumpBuffer, bhopRetention, groundFriction, airDrag.

# Double jump

- PrototypePlayer: one extra jump in the air (Space), refilled on landing. It cancels the fall, keeps all dash/bunny-hop
  momentum, and ends a dash's glide. Tunables: maxAirJumps, doubleJumpHeight.
- A jump press made just above the ground (a raycast check) is left in the buffer so it becomes a bunny hop on landing
  instead of being spent as a double jump.

# Sound, particles, best score

- GameAudio.cs: all sounds synthesized at startup (no audio files). Shotgun blast, target hit,
  looping 3D hum on each laser gate (louder up close), cyberpunk win sting. Audio pauses with menus/photo mode;
  the win sting ignores the pause so it plays over the win screen.
- GameEffects.cs: ParticleSystems built in code. Muzzle flash (particles + 0.05 s point light) at the
  barrel tip (measured from the gun model at startup), sparks where shots land (orange on walls,
  cyan on targets), bigger burst when a target dies.
- Best score: lowest score saved with PlayerPrefs. Shown under the landing page's brief card (with a
  RESET BEST button) and on the win screen, which says "NEW BEST SCORE!" when you beat it.
