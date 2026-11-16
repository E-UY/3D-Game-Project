# VectorRun Prototype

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
- Space: jump
- Left mouse: impulse shotgun
- Escape: release or lock the cursor

Shoot the floor or walls to launch yourself across the gap. Shoot red targets to destroy them. Reach the yellow extraction zone.

## Prototype contents

- Graybox cyberpunk-inspired arena
- First-person CharacterController movement
- Sprint, jump, and impulse movement
- Impulse shotgun with damage and knockback
- Static targets and one chasing enemy
- Health, respawn, crosshair, instructions, and extraction message

## GitHub setup

The repository root is this folder. Use GitHub Desktop or the command line:

    git init
    git branch -M main
    git add .
    git commit -m "Initial VectorRun prototype"
    git remote add origin https://github.com/YOUR_USERNAME/VectorRunPrototype.git
    git push -u origin main

Do not commit Unity's Library, Temp, Obj, Build, Logs, or UserSettings folders. The included .gitignore handles those folders.

For team work, pull before editing, commit small changes, and avoid having two people edit the same Unity scene at the same time.
