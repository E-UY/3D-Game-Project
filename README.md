# 3D Platform Shooter Game Prototype

Group Members:
Elijah,
Khalid,
Pranith,
Dred

Small first-person movement shooter prototype for Unity 6000.5.9f1.

## Open and play

1. Open this folder from Unity Hub with editor version 6000.5.9f1.
2. Open Assets/_Project/Scenes/Prototype.unity.
3. Press Play.
4. If Unity asks to switch input handling, choose Both and restart.

The scene builds the level at runtime from simple primitives. No external assets are required.

The project uses GitHub through normal Git/GitHub Desktop workflows and does not require Unity Version Control or Plastic SCM.

## Controls

- WASD: move
- Mouse: look
- Left Shift: sprint
- Space: jump (press again in mid-air for a double jump; momentum is kept)
- Left Ctrl: dash (faster than sprint, 3 second cooldown)
- Left mouse: impulse shotgun (launches player back as well)
- Escape: pause menu
- P: photo mode (freezes the game; fly the camera with WASD + mouse, Space/Ctrl up/down, Shift fast, H hides the hint, P again to exit)

There are two ways across the gap: dash in the air, or launch yourself with shotgun recoil. You only get one shot over the gap. Recoil is harder and takes 5 seconds off your score. Shoot cyan targets to destroy them. Dodge the magenta laser gates. Reach the yellow extraction zone.

## Prototype contents

- Graybox cyberpunk-inspired arena
- First-person CharacterController movement
- Sprint, jump, dash, and impulse movement
- Impulse shotgun with damage and knockback
- Static targets and one chasing enemy
- Health, respawn, crosshair, instructions, and extraction message
- Landing page (animated title, flythrough of the level behind it, W/S + Enter or mouse), controls screen, pause menu (Esc), win screen with run time / hostiles destroyed / resets
- Three light types: directional moonlight, colored point lights, spotlight on the extraction zone
- Animation: runtime-built AnimationClips (sliding laser gates, bobbing goal beacon) + procedural shotgun recoil
- Camera feel: recoil kick, head bob, FOV punch when sprinting or launching
- Moving obstacles: three animated laser gates that damage and knock back the player
- HUD timer and hostiles counter
- Sound (generated in code): shotgun blast, target hit, positional laser hum, win jingle
- Muzzle flash (particles + light), hit sparks, and a burst when targets are destroyed
- Best time saved between sessions, shown on the main menu and win screen ("NEW BEST TIME!")

## Music credit

Looping music: "Vigilante" by Karl Casey @ White Bat Audio.
Use the AUDIO menu to adjust master and music volume.

## GitHub setup

The repository root is this folder. Use GitHub Desktop or the command line:

    git init
    git branch -M main
    git add .
    git commit -m "Initial VectorRun prototype"
    git remote add origin https://github.com/YOUR_USERNAME/VectorRunPrototype.git
    git push -u origin main

