Robot models (shooting targets and the chaser)

Models:   Enemy_EyeDrone.fbx  - the floating targets
          Enemy_QuadShell.fbx - the spider chaser
          (both are the "FBX (Unity)" versions)
Textures: T_Enemies_Normal.png, T_Enemies_Emissive.png, and two
          recolors of T_Enemies_BaseColor.png (see below)
From:     Sci-Fi Essentials Kit (Standard, free) by Quaternius
          https://quaternius.itch.io/sci-fi-essentials-kit
License:  CC0 1.0 (public domain), free to use in any project.

Our changes:
- T_Drone_Cyan.png: the kit's orange parts turned cyan.
  Cyan is good for you: targets give points. DroneCyan.mat makes the eye glow cyan.
- T_Chaser_Magenta.png: the orange parts turned magenta, because
  magenta means danger. ChaserMagenta.mat also darkens the shell
  to gunmetal and makes the lights glow magenta.
- Both models are imported as Legacy animation, so their own clips
  (Idle, Run, Attack, Look, Hit, TurnOff, ...) play with the
  Animation component.
- Resources/Enemies/EyeDrone.prefab is loaded by RobotTarget.cs.
- Resources/Enemies/SpiderChaser.prefab is loaded by RobotChaser.cs.
