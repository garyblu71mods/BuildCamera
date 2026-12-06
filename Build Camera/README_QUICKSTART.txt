BUILD CAMERA MOD - QUICK START GUIDE
====================================

INSTALLATION:
=============

1. Download Build Camera DLL
   - Release: bin/Release/BuildCamera.dll

2. Install in KSP
   - Copy to: KSP_ROOT/GameData/BuildCamera/Plugins/BuildCamera.dll
   - Create folder structure if needed:
	 KSP_ROOT/
	 └─ GameData/
		└─ BuildCamera/
		   ├─ Plugins/
		   │  └─ BuildCamera.dll
		   └─ start_build_camera.bat (copy here too!)

3. Restart KSP

USAGE:
======

## Basic Workflow:

1. Open KSP → VAB or SPH
2. Press Alt+B → Build Camera GUI appears
3. In GUI: Click "Start FFmpeg Stream"
4. Log shows: "Waiting for FFmpeg to connect to pipe: BuildCameraFeed"
5. Double-click: start_build_camera.bat
   - Script auto-downloads FFmpeg (first run only)
   - Connects to mod
   - FFmpeg shows encoding stats
6. In OBS:
   - Add Source → Media Source
   - URL: mpegts://127.0.0.1:1234
   - Preview shows Build Camera
7. Click "Start Recording" in OBS
8. Build! 🚀
9. OBS → Stop Recording

## That's it!

TROUBLESHOOTING:
================

### FFmpeg script fails to download

Reason: No internet or firewall issue

Solution:
1. Download manually from: https://ffmpeg.org/download.html
2. Download "full" build (Windows)
3. Extract zip
4. Find ffmpeg.exe in bin\ folder
5. Create folder: KSP_ROOT/GameData/BuildCamera/ffmpeg/
6. Copy ffmpeg.exe there
7. Re-run start_build_camera.bat

### "Waiting for FFmpeg..." but script doesn't connect

Reason: Pipe not active or FFmpeg already running

Solution:
1. Check KSP log (KSP_ROOT/KSP.log)
2. Search for [BuildCamera]
3. Should see: "Waiting for FFmpeg to connect..."
4. Kill any ffmpeg.exe in Task Manager
5. Re-run script

### "Connection refused" / "Invalid pipe"

Reason: KSP mod not running or crashed

Solution:
1. Close Build Camera GUI (Alt+B)
2. Wait 2 seconds
3. Open GUI again (Alt+B)
4. Click "Start FFmpeg Stream" 
5. Re-run FFmpeg script

### OBS doesn't show video

Reason: UDP stream not working

Solution:
1. Check FFmpeg is running (should show encoding stats)
2. Check port 1234 not used: netstat -ano | findstr :1234
3. Check GUI shows "Pipe Status: CONNECTED"
4. In OBS: right-click Media Source → Properties → URL should be: mpegts://127.0.0.1:1234

### Lag / Stuttering

Reason: Network buffer or encoding preset

Solution:
Edit start_build_camera.bat, find line with -preset ultrafast and change:
- ultrafast → fast (better quality, slight lag)
- ultrafast → medium (best quality, more lag)

Or increase bitrate: -b:v 8000k → -b:v 15000k (better quality)

CUSTOMIZATION:
==============

### Change resolution

Edit start_build_camera.bat:
Find: -video_size 512x512
Change to: -video_size 1024x1024 (or any resolution)

Also edit BuildCameraRenderer.cs:
```csharp
private int textureWidth = 1024;
private int textureHeight = 1024;
```
Recompile mod.

### Change bitrate

Edit start_build_camera.bat:
Find: -b:v 8000k
Change to:
- -b:v 15000k (high quality)
- -b:v 4000k (low bandwidth, lower quality)

### Change compression preset

Edit start_build_camera.bat:
Find: -preset ultrafast
Change to:
- -preset fast (faster, better quality)
- -preset medium (balanced)
- -preset slow (slower, best quality)

### Stream to Twitch/YouTube Live

Edit start_build_camera.bat, replace the last part with:
```
-f flv rtmp://live.twitch.tv/app/YOUR_STREAM_KEY
```
Get YOUR_STREAM_KEY from Twitch Studio.

PERFORMANCE:
=============

Typical usage:
- CPU: 30-40% (render + encode)
- GPU: 5-10% (ReadPixels)
- Network: ~8 Mbps (UDP)
- RAM: ~200 MB

Recommended PC:
- CPU: i5-6600K or better
- GPU: GTX 970 or better
- Internet: 10 Mbps upload (for 8 Mbps stream)

FEATURES:
=========

✓ Independent camera (doesn't affect building)
✓ Orbital view around vessel
✓ Live preview in GUI
✓ Adjustable pivot, distance, height, rotation
✓ 60fps smooth streaming
✓ H.264 compression
✓ OBS integration
✓ FFmpeg auto-download

FUTURE UPDATES:
===============

Planned for v0.2:
- Multiple camera positions
- Camera path recording/playback
- Custom camera animations
- UI hiding (optional)
- Camera presets

SUPPORT:
========

Check KSP.log in:
C:\Users\YourName\AppData\LocalLow\Squad\Kerbal Space Program\KSP.log

Look for [BuildCamera] entries.

Report issues with:
- OS version
- KSP version
- Build Camera version
- Error messages from log
- FFmpeg version (ffmpeg -version)

Enjoy! 🎬
