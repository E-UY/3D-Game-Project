Exit door

Model:    SciFiDoor.fbx (with its own opening animation)
          "Sci-Fi Door" by Stas_SayHallo (Stanislav Sivachek) on Sketchfab
          https://sketchfab.com/3d-models/sci-fi-door-ccb2c125b06f4c9097ea708cb82ca967
License:  CC BY 4.0 (Creative Commons Attribution)
          https://creativecommons.org/licenses/by/4.0/
          Free to use, but the author must be credited (this file, and the
          credits in the main README).

Our changes (redesign to match the level):
- T_ExitDoor_Dark.png: the original color texture made dark (gunmetal).
- T_ExitDoor_Glow.png: made from the original color texture; only the
  yellow pipes and stripes glow (ExitDoor_Neon.mat).
- T_ExitDoor_Normal.jpeg: the original normal map (unchanged).
- The original light-gray color, AO, roughness and metallic maps are not used.
- Resources/Doors/ExitDoor.prefab: the model with our material.
- Resources/Animations/ExitDoor_Open.anim and ExitDoor_Close.anim: the
  author's door animation (Close = played backwards) plus our door light,
  played by ExitDoor.controller (states Closed and Open).
- The circuit-board neon and the "V//R" logo are drawn by our scripts
  (DoorCircuit.cs, DoorLogo.cs), not part of the model.
