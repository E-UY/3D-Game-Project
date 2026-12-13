Robot models (shooting targets)

Model:    Enemy_EyeDrone.fbx (the "FBX (Unity)" version)
Textures: T_Enemies_Normal.png, T_Enemies_Emissive.png, and
          T_Drone_Red.png (made from T_Enemies_BaseColor.png)
From:     Sci-Fi Essentials Kit (Standard, free) by Quaternius
          https://quaternius.itch.io/sci-fi-essentials-kit
License:  CC0 1.0 (public domain), free to use in any project.

Our changes:
- T_Drone_Red.png is the kit's base color with the orange parts
  turned red. Red targets give points.
- DroneRed.mat makes the eye glow red.
- Imported as Legacy animation so the model's own clips
  (Idle, Look, Hit, ...) play with the Animation component.
- Resources/Enemies/EyeDrone.prefab is loaded by RobotTarget.cs.
