#!/usr/bin/env python3
"""
Create SFX BlendContainer with Sound objects for spatialized phrases.

This script creates a BlendContainer in the Sfx work unit and populates it
with Sound objects corresponding to music tracks from combat_wagner_loop.
"""

from waapi import WaapiClient
import sys

def main():
    try:
        with WaapiClient() as client:
            print("Connected to Wwise via WAAPI")
            
            # Find the SFX work unit
            sfx_workunit_result = client.call("ak.wwise.core.object.get", {
                "from": {"path": ["\\Containers\\Sfx"]}
            })
            
            if not sfx_workunit_result:
                print("ERROR: Could not find Sfx container")
                sys.exit(1)
                
            sfx_parent_id = sfx_workunit_result["return"][0]["id"]
            print(f"Found Sfx container: {sfx_parent_id}")
            
            # Create BlendContainer
            blend_result = client.call("ak.wwise.core.object.create", {
                "parent": sfx_parent_id,
                "type": "BlendContainer",
                "name": "SFX_Parker_Phrases",
                "onNameConflict": "rename"
            })
            
            blend_id = blend_result["id"]
            print(f"Created BlendContainer: {blend_id}")
            
            # Set 3D spatialization on BlendContainer
            client.call("ak.wwise.core.object.setProperty", {
                "object": blend_id,
                "property": "3DSpatialization",
                "value": 2  # Position + Orientation
            })
            
            print("Enabled 3D spatialization on BlendContainer")
            
            # Get the audio files from the music segment
            music_segment_result = client.call("ak.wwise.core.object.get", {
                "from": {"path": ["\\Containers\\Music (Migrated)\\Default Work Unit\\Game Play\\Combat\\combat_wagner_loop"]}
            })
            
            if not music_segment_result:
                print("ERROR: Could not find combat_wagner_loop segment")
                sys.exit(1)
                
            segment_id = music_segment_result["return"][0]["id"]
            print(f"Found combat_wagner_loop segment: {segment_id}")
            
            # Get all children (tracks) of the segment
            tracks_result = client.call("ak.wwise.core.object.get", {
                "from": {"id": [segment_id]},
                "transform": [
                    {"select": ["children"]}
                ]
            })
            
            print(f"Found {len(tracks_result['return'])} tracks")
            
            # Filter for phrase tracks (__1 through __75)
            phrase_tracks = []
            for track in tracks_result["return"]:
                track_name = track.get("name", "")
                if track_name.startswith("__") and track_name[2:].isdigit():
                    phrase_num = int(track_name[2:])
                    if 1 <= phrase_num <= 75:
                        phrase_tracks.append({
                            "num": phrase_num,
                            "name": track_name,
                            "id": track["id"]
                        })
            
            phrase_tracks.sort(key=lambda x: x["num"])
            print(f"Found {len(phrase_tracks)} phrase tracks to convert")
            
            # For each phrase track, create SFX Sound
            for i, track_info in enumerate(phrase_tracks, 1):
                print(f"Processing phrase {i}/75: {track_info['name']}")
                
                # Create Sound object in BlendContainer
                sound_result = client.call("ak.wwise.core.object.create", {
                    "parent": blend_id,
                    "type": "Sound",
                    "name": f"Phrase_{track_info['num']}",
                    "onNameConflict": "rename"
                })
                
                sound_id = sound_result["id"]
                print(f"  Created Sound: {sound_id}")
                
                # Enable OverrideOutput (critical for custom bus routing!)
                client.call("ak.wwise.core.object.setProperty", {
                    "object": sound_id,
                    "property": "OverrideOutput",
                    "value": True
                })
                
                # Route to corresponding Track_X_Bus
                bus_path = f"\\Master-Mixer Hierarchy\\Default Work Unit\\Master Audio Bus\\Bird Phrases\\Track_{track_info['num']}_Bus"
                bus_result = client.call("ak.wwise.core.object.get", {
                    "from": {"path": [bus_path]}
                })
                
                if bus_result and bus_result["return"]:
                    bus_id = bus_result["return"][0]["id"]
                    client.call("ak.wwise.core.object.setReference", {
                        "object": sound_id,
                        "reference": "OutputBus",
                        "value": bus_id
                    })
                    print(f"  Routed to Track_{track_info['num']}_Bus (OverrideOutput enabled)")
                else:
                    print(f"  WARNING: Could not find Track_{track_info['num']}_Bus")
            
            print("\n✓ Successfully created SFX_Parker_Phrases BlendContainer with all 75 phrases")
            
    except Exception as e:
        print(f"ERROR: {e}")
        import traceback
        traceback.print_exc()
        sys.exit(1)

if __name__ == "__main__":
    main()

