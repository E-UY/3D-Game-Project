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
