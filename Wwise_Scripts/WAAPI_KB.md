# Wwise WAAPI Knowledge Base

## Common Issues and Solutions

### 1. Object Path Resolution

**PROBLEM**: Using incorrect paths like `\Actor-Mixer Hierarchy\Default Work Unit\Containers\Sfx` causes "from path cannot be resolved" errors.

**SOLUTION**: Use the correct path format that starts with the hierarchy type:
- ✓ CORRECT: `\Containers\Sfx`
- ✓ CORRECT: `\Containers\Music (Migrated)\Default Work Unit\Game Play\Combat\combat_wagner_loop`
- ✗ WRONG: `\Actor-Mixer Hierarchy\Default Work Unit\Containers\Sfx`

For Master-Mixer Hierarchy (buses):
- ✓ CORRECT: `\Master-Mixer Hierarchy\Default Work Unit\Master Audio Bus\Bird Phrases`

### 2. Audio File Import Issues

**PROBLEM**: Using `ak.wwise.core.audio.import` sets the directory path but not the full file path in AudioFileSource objects.
- Expected: `Y:\Projects\BKH\Wwise\Originals\SFX\_ 1.wav`
- Got: `Y:\Projects\BKH\Wwise\Originals\SFX\` (missing filename)

**SOLUTION**: Instead of importing audio files, copy existing AudioFileSource objects from source to destination:

```python
# Delete existing AudioFileSource in target
sfx_children = client.call("ak.wwise.core.object.get", {
    "from": {"id": [sfx_sound_id]},
    "transform": [{"select": ["children"]}]
})

for child in sfx_children["return"]:
    client.call("ak.wwise.core.object.delete", {
        "object": child["id"]
    })

# Copy AudioFileSource from source
client.call("ak.wwise.core.object.copy", {
    "object": source_audio_id,
    "parent": sfx_sound_id,
    "onNameConflict": "replace"
})
```

### 3. Property Setting Errors

**PROBLEM**: Errors like "Property doesn't exist on the object" when setting properties.

**COMMON ISSUES**:
- `OverrideWavLoop` - This property exists on AudioFileSource, not Sound objects
- `OverridePositioning` - This property exists on Sound objects, not Bus objects
- `AudioFile` - Cannot be set directly via `setProperty`, must use audio import or copy
- `ActiveSource` - Cannot be set via `setProperty` on Sound objects

**SOLUTION**: 
- Set properties on the correct object type
- For audio file references, use `ak.wwise.core.object.copy` to copy AudioFileSource objects
- For 3D spatialization on containers/sounds: `3DSpatialization` property (value: 2 for Position + Orientation)
- For 3D spatialization on buses: `3DSpatialization` property works, but `OverridePositioning` doesn't exist on buses

### 3.5. Output Bus Routing - CRITICAL!

**PROBLEM**: Setting OutputBus reference doesn't work - object still routes to parent's bus.

**ROOT CAUSE**: The `OverrideOutput` property must be enabled for custom bus routing to take effect!

**SOLUTION**: Always enable `OverrideOutput` BEFORE or AFTER setting OutputBus reference:

```python
# Enable override
client.call("ak.wwise.core.object.setProperty", {
    "object": sound_id,
    "property": "OverrideOutput",
    "value": True
})

# Set the bus reference
client.call("ak.wwise.core.object.setReference", {
    "object": sound_id,
    "reference": "OutputBus",
    "value": bus_id
})
```

**WHY THIS MATTERS**:
- Without `OverrideOutput=True`, the object inherits its parent's bus routing
- Even if you set the OutputBus reference, it won't be used unless override is enabled
- This is the "Override Parent" checkbox in Wwise UI (Routing tab)

### 4. Enabling Audio Looping on AudioFileSource

**PROBLEM**: Setting loop properties via WAAPI doesn't work reliably. The "Loop → Enable" checkbox remains unchecked.

**ROOT CAUSE**: Loop properties need to be set in the XML file with specific property types and values.

**SOLUTION**: Modify the XML directly to add loop properties to AudioFileSource objects:

```xml
<AudioFileSource Name="_ 1" ID="{...}">
    <PropertyList>
        <Property Name="LoopEnd" Type="Real64" Value="0"/>
        <Property Name="OverrideWavLoop" Type="bool" Value="True"/>
        <Property Name="TrimEnd" Type="Real64" Value="0"/>
    </PropertyList>
    <!-- ... other elements ... -->
</AudioFileSource>
```

**REQUIRED PROPERTIES**:
- `OverrideWavLoop` (Type: bool, Value: True) - Enables the "Loop → Enable" checkbox
- `LoopEnd` (Type: Real64, Value: 0) - Sets loop point to end of file (0 = infinite loop)
- `TrimEnd` (Type: Real64, Value: 0) - No trimming at the end of the file

**AFTER MODIFYING XML**:
1. Save the XML file
2. In Wwise: Right-click the work unit → **Reload**
3. Verify the Loop checkbox is now enabled
4. Regenerate SoundBanks

**SCRIPT**: Use `07_enable_phrase_looping.py` to automate this for all phrases.

### 5. Creating Structure with Audio

**BEST PRACTICE WORKFLOW**:

1. Create container structure (BlendContainer, Sounds, etc.)
2. Set properties on containers (3D spatialization, output bus routing)
3. Copy AudioFileSource objects from existing sources rather than importing
4. Verify audio sources are properly linked before proceeding

**WHY THIS WORKS**:
- Copying preserves all audio source properties, references, and metadata
- Import API can be unreliable for complex scenarios
- Copying is faster and more reliable for duplicating existing audio

### 5. Query Syntax

**CORRECT QUERY PATTERNS**:

Get object by path:
```python
client.call("ak.wwise.core.object.get", {
    "from": {"path": ["\\Containers\\Sfx"]}
})
```

Get children:
```python
client.call("ak.wwise.core.object.get", {
    "from": {"id": [parent_id]},
    "transform": [{"select": ["children"]}]
})
```

Get descendants (recursive):
```python
client.call("ak.wwise.core.object.get", {
    "from": {"id": [root_id]},
    "transform": [{"select": ["descendants"]}]
})
```

### 6. Virtual Environment

**REMEMBER**: Always activate the virtual environment before running WAAPI scripts:

```bash
cd /Users/noonejoze/Projects/BKH
source .venv/bin/activate
python3 your_script.py
```

## Useful WAAPI Operations

### Create Object
```python
result = client.call("ak.wwise.core.object.create", {
    "parent": parent_id,
    "type": "BlendContainer",  # or "Sound", "Event", "Action", etc.
    "name": "ObjectName",
    "onNameConflict": "rename"  # or "replace", "fail"
})
```

### Set Property
```python
client.call("ak.wwise.core.object.setProperty", {
    "object": object_id,
    "property": "3DSpatialization",
    "value": 2
})
```

### Set Reference (Output Bus, Conversion Settings, etc.)
```python
client.call("ak.wwise.core.object.setReference", {
    "object": sound_id,
    "reference": "OutputBus",
    "value": bus_id
})
```

### Copy Object
```python
client.call("ak.wwise.core.object.copy", {
    "object": source_id,
    "parent": destination_parent_id,
    "onNameConflict": "replace"
})
```

### Delete Object
```python
client.call("ak.wwise.core.object.delete", {
    "object": object_id
})
```

## Project-Specific Notes

### Bird Kills Hitler Audio Structure

- **Music Tracks**: 76 tracks in `combat_wagner_loop` segment
  - Track `combat_wagner_loop`: Background music (non-spatialized)
  - Tracks `__1` through `__75`: Charlie Parker phrases (converted to SFX for 3D spatialization)

- **SFX Structure**: `\Containers\Sfx\SFX_Parker_Phrases`
  - BlendContainer with 75 Sound objects (Phrase_1 through Phrase_75)
  - Each routes to corresponding `Track_X_Bus` (Track_1_Bus through Track_75_Bus)
  - All controlled via RTPC (`Bus_X_Volume`)

- **Bus Hierarchy**: `Master Audio Bus > Bird Phrases > Track_X_Bus`
  - 3D spatialization enabled on Bird Phrases bus
  - Each Track_X_Bus has RTPC volume control

- **Unity Integration**:
  - Event: `Play_SFX_Parker_Phrases` triggers all 75 phrases
  - Cue: "playPhrases" (user-defined) triggers the event
  - Volume control via existing RTPC system

## Troubleshooting

### RTPC Simulation Values for Testing in Wwise Authoring

**PROBLEM**: When testing sounds in Wwise Authoring, some buses are silent even though routing is correct.

**ROOT CAUSE**: RTPCs have an `InitialValue` property (simulation value) that Wwise uses when testing without the game. If this is set to 0, the bus volume will be 0.

**SOLUTION**: Set the `InitialValue` property to a reasonable value (e.g., 50 or 100) for testing:

```python
client.call("ak.wwise.core.object.setProperty", {
    "object": rtpc_id,
    "property": "InitialValue",
    "value": 100  # Full volume for testing
})
```

**NOTE**: 
- InitialValue = Simulation Value in Wwise UI (RTPC tab)
- This only affects testing in Wwise Authoring
- In Unity, the game script will override these values with `AkSoundEngine.SetRTPCValue()`
- Use script `06_set_rtpc_simulation_values.py` to set all Bus_X_Volume RTPCs at once

### Audio Shows Waveform but "No Audio Source"
- The AudioFileSource exists but the file path is incomplete
- Solution: Copy AudioFileSource from a working source object

### "WAMP server failed to start (port 8080)"
- Another application is using port 8080
- Check if Wwise Authoring is running with WAAPI enabled
- Restart Wwise if needed

### "Property doesn't exist on the object"
- Check the object type supports that property
- Refer to Wwise SDK documentation for property names
- Some properties can only be set on specific object types

### Import Succeeds but Audio Still Missing
- The import might have created the structure but not linked the file
- Use `ak.wwise.core.object.copy` instead of audio import
- Verify with: `client.call("ak.wwise.core.object.get", {"from": {"id": [audio_source_id]}, "options": {"return": ["sound:originalWavFilePath"]}})`

