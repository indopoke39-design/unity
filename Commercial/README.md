# Iron Sovereign — Command Edition 0.5.0
Source overlay on the exact Enhanced source archive (66bdaa6c2851e748f28077ea273c2c267dab1056); original main branch and archive remain unchanged.

## Implemented
- Shared obsidian/bronze button and panel system, pressed and selected states, improved title, HUD and vitals.
- Release-to-activate standard buttons; immediate guard/attack/use/free-camera hold inputs; independent attack and guard gesture origins and cancellation.
- Android safe-area-aware HUD fitting, coordinate transforms, protected overlay zones.
- Direct decrement/increment settings, guarded health and stamina bars, minimap rings and visible range.
- Persistent seven-control combat HUD editor (position, size, opacity, reset), collision bounds. Strike placement applies to swipe mode; the directional quartet remains fixed.
- Original game combat, AI, scenarios, save format and 3D assets retained. Added smoke coverage for cancellation, multitouch and settings/HUD editor.
- Build workflow applies overlays before running the original integration checks, export, signing and desktop visual captures. Artifact: IronSovereign-Command-APK.
- Existing build generates a new test keystore per build: uninstall the old APK before installing if Android reports a signature mismatch. Back up game data first; uninstalling can delete local saves.
- Not certified commercial release quality: Android device frame rate, touch targets in dp across hardware, long-session heat, visual appearance and accessibility still require testing. No new high-resolution models or animations are claimed.

## References
Android accessibility: https://developer.android.com/guide/topics/ui/accessibility/apps
Godot UI and safe area: https://docs.godotengine.org/en/stable/tutorials/ui/creating_applications.html
Game UI feedback: https://unity.com/blog/video-game-ui-ux-basics
