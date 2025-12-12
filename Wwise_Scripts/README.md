# Wwise WAAPI Scripts

This folder contains WAAPI scripts for automating Wwise project operations, along with a knowledge base of lessons learned.

## Files

- **WAAPI_KB.md** - Knowledge base documenting common issues, solutions, and best practices
- **01_create_sfx_blendcontainer.py** - Creates SFX BlendContainer structure with Sound objects
- **02_copy_audio_sources.py** - Copies audio sources from music tracks to SFX sounds
- **03_create_event.py** - Creates the Play_SFX_Parker_Phrases event
- **04_configure_3d_spatialization.py** - Enables 3D spatialization on Bird Phrases bus
- **05_set_bus_routing.py** - Sets bus routing with OverrideOutput enabled (critical!)
- **06_set_rtpc_simulation_values.py** - Sets RTPC simulation values for testing in Wwise

## Prerequisites

1. **Wwise Authoring** must be running with WAAPI enabled (port 8080)
2. **Python virtual environment** with waapi-client installed:
   ```bash
   cd /Users/noonejoze/Projects/BKH
   source .venv/bin/activate
   ```

## Usage

Run scripts in order for initial setup:

```bash
# Activate virtual environment
cd /Users/noonejoze/Projects/BKH
source .venv/bin/activate

# Run scripts
python3 Wwise_Scripts/01_create_sfx_blendcontainer.py
python3 Wwise_Scripts/02_copy_audio_sources.py
python3 Wwise_Scripts/03_create_event.py
python3 Wwise_Scripts/04_configure_3d_spatialization.py
python3 Wwise_Scripts/05_set_bus_routing.py  # If routing isn't working
python3 Wwise_Scripts/06_set_rtpc_simulation_values.py  # For testing in Wwise
```

## What These Scripts Do

### 1. Create SFX BlendContainer
- Creates `SFX_Parker_Phrases` BlendContainer in the Sfx work unit
- Creates 75 Sound objects (Phrase_1 through Phrase_75)
- Routes each to corresponding Track_X_Bus
- Enables 3D spatialization on the BlendContainer

### 2. Copy Audio Sources
- Copies AudioFileSource objects from music tracks (`__1` through `__75`)
- Properly links audio files with full paths
- Uses `ak.wwise.core.object.copy` for reliable copying

### 3. Create Event
- Creates `Play_SFX_Parker_Phrases` event
- Adds Play action targeting the BlendContainer
- Ready for Unity integration

### 4. Configure 3D Spatialization
- Enables 3D spatialization on Bird Phrases bus
- All Track_X_Bus children inherit this setting

### 5. Set Bus Routing
- Enables `OverrideOutput` property on all Sound objects
- Sets OutputBus references to corresponding Track_X_Bus
- **CRITICAL**: Without `OverrideOutput=True`, sounds route to parent's bus instead

## Troubleshooting

If scripts fail, check:

1. **Wwise is running** and WAAPI is enabled (Edit > Project Settings > WAAPI)
2. **Virtual environment is activated** (check for `(.venv)` in terminal prompt)
3. **Port 8080 is available** (not used by another application)
4. **Paths in scripts match your project structure**

For detailed troubleshooting, see **WAAPI_KB.md**.

## Project Context

These scripts are specifically designed for the "Bird Kills Hitler" project to:
- Convert 75 Charlie Parker musical phrases from Music Tracks to SFX Sound objects
- Enable 3D spatialization for phrases while keeping background music non-spatialized
- Maintain existing RTPC volume control system (Bus_X_Volume)
- Integrate with Unity's CombatMusicController.cs via the "playPhrases" cue

## Important Notes

⚠️ **Always read WAAPI_KB.md first** if encountering issues with paths, audio imports, or property settings.

⚠️ Scripts use `onNameConflict: "rename"` or `"replace"` - running them multiple times may create duplicates or overwrite existing objects.

⚠️ These scripts assume the source music tracks exist in:
`\Containers\Music (Migrated)\Default Work Unit\Game Play\Combat\combat_wagner_loop`

