# Comparison images

Screenshots from the reference recovery (Unity 2022.3.62f3c1, Mono, URP 14.0.12 2D game "Dash!Dash").

| File | What it shows |
|---|---|
| `comparison_before_after_original.png` | Side-by-side: broken export → repaired project → original shipped build |
| `before_black_world_and_stripes.png` | Export with player-built URP DLLs + decompiled shaders: black background band, red/cyan stripes, player and enemies as black boxes |
| `before_black_player_enemy.png` | Earlier stage: world completely black, only HUD visible |
| `after_fixed_level_start.png` | After the three-layer repair: sky, three skyline layers, roofs, player, drone, coins render correctly |
| `after_fixed_level_mid.png` | Same project further into the level |
| `after_fixed_main_menu.png` | Main menu in the Game view after repair |
| `original_game_level.png` | The original `Dash!Dash.exe` running, used as the acceptance reference |

Notes:

- The "before" images were captured with the player frozen / fall detector disabled purely to observe the scene.
- "After" images were captured from the live Editor through MCP (Game view and camera RenderTexture readback).
- The original build is a trial build and auto-starts into a level, so no original main-menu shot is included.
