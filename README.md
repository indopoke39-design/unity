# IRON DUEL — C# / Unity 3D prototype

A standalone medieval 1v1 arena game. All geometry, materials, lighting, animation, combat logic and UI are generated in C#. No paid assets or third-party packages are required. This is a new low-poly prototype, not the full Iron Sovereign project.

## Open and play
1. Install Unity Hub and Unity 6 (6000.0.23f1).
2. Clone this repository and open its root in Unity Hub.
3. Allow import. The setup script creates Assets/Arena.unity and adds it to the build scene list automatically.
4. Press Play.

## Controls
- WASD or arrows: move relative to the opponent.
- J or Space: attack (22 stamina).
- Hold L or right mouse: guard.
- K or Left Shift: dodge (24 stamina).
- R: rematch.
- Android: left virtual joystick; right Attack, Guard (hold), Dodge; tap Rematch.

## Build APK
Install Android Build Support, SDK & NDK Tools and OpenJDK in Unity Hub. Select Iron Duel > Build Android APK. Output: Builds/IronDuel.apk.

## Cloud build
Configure Unity license secrets using https://game.ci/docs/github/activation/ (never commit credentials). Open Actions > Build Iron Duel APK > Run workflow. Download IronDuel-APK under Artifacts if successful. Extract the debug-signed APK and install it on an ARM64 Android device.

## Limitations
Compilation, APK build, device testing, performance and shader behavior are unverified. Visuals use basic geometry, motion is procedural, and there is no multiplayer, progression or audio. No APK is included.
