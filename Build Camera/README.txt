========================================
BUILD CAMERA - KSP MOD
========================================

A real-time independent camera system for KSP VAB/SPH with live streaming
to OBS via FFmpeg.

========================================
FEATURES
========================================

✓ Independent camera - doesn't interfere with standard KSP view
✓ Live camera preview in game window (Alt+B to toggle)
✓ Full 3D positioning controls (X, Y, Z pivot adjustment)
✓ Auto-rotate orbital camera option
✓ Adjustable camera distance and height
✓ Automatic settings persistence (saves to settings.json)
✓ FFmpeg streaming to OBS Studio via TCP
✓ 1280×720 @ 30fps resolution

========================================
QUICK START
========================================

1. Install mod to: GameData\BuildCamera\
2. Install FFmpeg to: (KSP Root)\ffmpeg\
3. Launch KSP
4. Enter VAB or SPH
5. Press ALT+B to open camera GUI
6. Adjust camera with sliders
7. (Optional) Click "Start FFmpeg Stream" to stream to OBS

For detailed instructions, see: INSTALLATION.txt

========================================
FILES IN THIS MOD
========================================

Plugins/
├── Build Camera.dll          - Main mod DLL
└── settings.json             - Camera settings (auto-generated)

Documentation:
├── INSTALLATION.txt          - Quick installation guide for testers
├── FFMPEG_SETUP.txt          - Detailed FFmpeg & OBS setup
├── README_QUICKSTART.txt     - Quick reference
└── README_IMPLEMENTATION.txt - Technical implementation details

========================================
SYSTEM REQUIREMENTS
========================================

- KSP 1.12.5 or compatible version
- .NET Framework 4.7.2
- Windows (code may support Linux/Mac but untested)
- FFmpeg (required for streaming feature)
- OBS Studio (optional, for streaming to video)

========================================
WHAT IS FFmpeg?
========================================

FFmpeg is a free tool that:
1. Takes raw video frames from the game
2. Encodes them to H.264 format
3. Sends them to OBS as a TCP stream

This allows you to:
- Stream your KSP build session to OBS
- Broadcast to Twitch/YouTube
- Record your camera feed

FFmpeg is NOT included with the mod - you must download it separately.
See INSTALLATION.txt for setup instructions.

========================================
WHAT IS OBS?
========================================

OBS Studio (Open Broadcaster Software) is free video streaming/recording software.

It allows you to:
- Capture and display the Build Camera feed
- Add overlays, text, other sources
- Stream live to Twitch, YouTube, etc.
- Record high-quality video

Download: https://obsproject.com/

========================================
HOW IT WORKS
========================================

1. Build Camera creates an independent camera in KSP
2. It renders to a texture at 1280×720 pixels
3. Each frame is sent to FFmpeg via subprocess
4. FFmpeg encodes it to H.264 MPEG-TS format
5. Sends TCP stream to localhost:1234
6. OBS connects and displays the video

Total latency: ~100-200ms (good for streaming)

========================================
KEYBOARD SHORTCUTS
========================================

Alt+B = Toggle Build Camera GUI

GUI Controls:
- X/Y/Z Sliders: Move camera pivot point (±100 units)
- Camera Distance: How far from pivot (10-200 units)
- Camera Height: Vertical offset (-50 to +50 units)
- Auto-Rotate: Toggle orbital camera rotation
- Rotation Speed: How fast to rotate (0.1-5.0)
- Reset Pivot: Center camera on (0,0,0)
- Start/Stop FFmpeg Stream: Begin/end streaming

========================================
KNOWN LIMITATIONS
========================================

⚠ Camera must have parts in the scene (showing black preview if empty)
⚠ Settings only save in VAB/SPH editor scenes
⚠ Streaming requires FFmpeg (cannot stream without it)
⚠ One stream per KSP instance (cannot run multiple)
⚠ Close KSP window will pause streaming (must stay in focus)
⚠ OBS setup required for external streaming (cannot record directly in game)

========================================
TROUBLESHOOTING
========================================

GUI doesn't appear?
→ Make sure mod is in GameData\BuildCamera\Plugins\
→ Check KSP.log for errors
→ Try pressing Alt+B again

Camera doesn't move?
→ Check you have parts added to the editor
→ Try Reset Pivot button
→ Adjust sliders (they should have visible numbers)

FFmpeg error?
→ Verify ffmpeg.exe is installed (see INSTALLATION.txt)
→ Check it's in: (KSP Root)\ffmpeg\ffmpeg.exe
→ Try running it from Command Prompt to verify

OBS shows no video?
→ Make sure FFmpeg is actively streaming (status should show STREAMING)
→ Try restarting the OBS Media Source
→ Check port 1234 isn't blocked by firewall

Settings don't save?
→ Check settings.json exists in Plugins folder
→ Make sure folder has write permissions
→ Try toggling GUI and adjusting sliders again

========================================
TESTING CHECKLIST
========================================

For bug reports, please test:

[ ] GUI appears with Alt+B
[ ] GUI hides with Alt+B
[ ] Camera preview is visible
[ ] Pivot X/Y/Z sliders work (numbers should change)
[ ] Camera distance slider works
[ ] Camera height slider works
[ ] Reset Pivot button resets to 0,0,0
[ ] Auto-Rotate toggle works
[ ] Settings save after adjusting (check settings.json)
[ ] Settings load after restarting KSP
[ ] FFmpeg stream starts (status changes to STREAMING)
[ ] FFmpeg stream stops
[ ] OBS can connect (shows video)

========================================
CONTACT & FEEDBACK
========================================

For bugs, questions, or feature requests:
1. Check this documentation first
2. Look at KSP.log for error messages
3. Test with basic setups first (simple ship)
4. Report with full description of what went wrong

========================================
VERSION & CREDITS
========================================

Build Camera v1.0
- Developed for KSP 1.12.5
- .NET Framework 4.7.2
- Uses FFmpeg for streaming capability

========================================

For detailed setup help, see: INSTALLATION.txt
For FFmpeg-specific questions, see: FFMPEG_SETUP.txt
For technical details, see: README_IMPLEMENTATION.txt
