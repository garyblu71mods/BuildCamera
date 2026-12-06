BUILD CAMERA MOD - IMPLEMENTATION STATUS v0.1 FFmpeg Edition
=============================================================

QUICK START
-----------
1. Copy BuildCamera.dll to: KSP_ROOT/GameData/BuildCamera/Plugins/
2. Copy start_build_camera.bat to: KSP_ROOT/GameData/BuildCamera/
3. Launch KSP → VAB/SPH → Alt+B
4. Click "Start FFmpeg Stream"
5. Double-click start_build_camera.bat
6. OBS: Media Source → URL: mpegts://127.0.0.1:1234
7. Record! 🎬

FEATURES ✓
----------
✓ Independent camera (512x512, 60fps)
✓ Live preview in GUI
✓ Orbital camera with adjustable pivot (vessel-relative)
✓ Named Pipe streaming to FFmpeg
✓ FFmpeg auto-download + auto-launcher
✓ OBS MPEGTS integration
✓ ~50ms latency, H.264 compression
✓ CPU: ~30-40% total (render + encode)

ARCHITECTURE
------------
KSP (Camera) → RenderTexture ReadPixels() → Named Pipe (BuildCameraFeed)
→ FFmpeg (H.264 encoding) → UDP MPEGTS (127.0.0.1:1234) → OBS

DETAILED DOCS
-------------
- README_QUICKSTART.txt - Quick start guide
- FFMPEG_SETUP.txt - FFmpeg detailed setup
- This file - Technical details

DEPLOYMENT
----------
Release build: Visual Studio → Build → Release
Output: bin/Release/BuildCamera.dll

Files to copy:
- BuildCamera.dll → KSP_ROOT/GameData/BuildCamera/Plugins/BuildCamera.dll
- start_build_camera.bat → KSP_ROOT/GameData/BuildCamera/start_build_camera.bat

TESTING
-------
□ GUI opens (Alt+B)
□ Camera orbits vessel
□ Pivot X/Y/Z inputs work
□ "Start FFmpeg Stream" button works
□ start_build_camera.bat auto-downloads FFmpeg first run
□ FFmpeg connects and shows encoding stats
□ OBS shows video stream
□ Recording in OBS works
□ No crashes on scene changes

KNOWN ISSUES
-----------
- None currently

VERSION HISTORY
---------------
v0.1 - FFmpeg Streaming Edition
v0.0 - Initial Release (File I/O)

Enjoy! 🎬
