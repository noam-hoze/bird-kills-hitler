#!/usr/bin/env python3
"""
Copy AudioFileSource objects from music tracks to SFX sounds.

This script copies the AudioFileSource objects (with proper audio file references)
from the music tracks in combat_wagner_loop to the corresponding SFX Sound objects
in the SFX_Parker_Phrases BlendContainer.
"""

from waapi import WaapiClient
import sys

def main():
    try:
        with WaapiClient() as client:
            print("Copying AudioFileSource objects from music tracks...")
            
            # Get the music segment
            segment_result = client.call("ak.wwise.core.object.get", {
                "from": {"path": ["\\Containers\\Music (Migrated)\\Default Work Unit\\Game Play\\Combat\\combat_wagner_loop"]}
            })
            
            segment_id = segment_result["return"][0]["id"]
            
            # Get all music tracks
            tracks_result = client.call("ak.wwise.core.object.get", {
                "from": {"id": [segment_id]},
                "transform": [{"select": ["children"]}],
                "options": {"return": ["name", "id"]}
            })
            
            count = 0
            errors = []
            
            for track in tracks_result["return"]:
                track_name = track.get("name", "")
                if track_name.startswith("__") and track_name[2:].isdigit():
                    phrase_num = int(track_name[2:])
                    if 1 <= phrase_num <= 75:
                        # Get the AudioFileSource from music track
                        music_children = client.call("ak.wwise.core.object.get", {
                            "from": {"id": [track["id"]]},
                            "transform": [{"select": ["children"]}],
                            "options": {"return": ["id"]}
                        })
                        
                        if music_children and music_children["return"]:
                            source_audio_id = music_children["return"][0]["id"]
                            
                            # Get the SFX sound
                            sfx_result = client.call("ak.wwise.core.object.get", {
                                "from": {"path": [f"\\Containers\\Sfx\\SFX_Parker_Phrases\\Phrase_{phrase_num}"]}
                            })
                            
                            if sfx_result and sfx_result["return"]:
                                sfx_sound_id = sfx_result["return"][0]["id"]
                                
                                # Delete existing AudioFileSource in SFX sound
                                sfx_children = client.call("ak.wwise.core.object.get", {
                                    "from": {"id": [sfx_sound_id]},
                                    "transform": [{"select": ["children"]}],
                                    "options": {"return": ["id"]}
                                })
                                
                                if sfx_children and sfx_children["return"]:
                                    for child in sfx_children["return"]:
                                        client.call("ak.wwise.core.object.delete", {
                                            "object": child["id"]
                                        })
                                
                                # Copy AudioFileSource from music track to SFX sound
                                try:
                                    copy_result = client.call("ak.wwise.core.object.copy", {
                                        "object": source_audio_id,
                                        "parent": sfx_sound_id,
                                        "onNameConflict": "replace"
                                    })
                                    count += 1
                                    if count % 10 == 0:
                                        print(f"  Copied {count}/75...")
                                except Exception as e:
                                    errors.append(f"Phrase_{phrase_num}: {e}")
            
            print(f"\n✓ Completed {count} copies")
            
            if errors:
                print(f"\nErrors encountered:")
                for error in errors:
                    print(f"  - {error}")
            
            # Verify a few
            print("\nVerifying first 3 phrases:")
            for phrase_num in [1, 2, 3]:
                sfx_result = client.call("ak.wwise.core.object.get", {
                    "from": {"path": [f"\\Containers\\Sfx\\SFX_Parker_Phrases\\Phrase_{phrase_num}"]}
                })
                
                if sfx_result and sfx_result["return"]:
                    sfx_id = sfx_result["return"][0]["id"]
                    
                    children = client.call("ak.wwise.core.object.get", {
                        "from": {"id": [sfx_id]},
                        "transform": [{"select": ["children"]}],
                        "options": {"return": ["id"]}
                    })
                    
                    if children and children["return"]:
                        audio_id = children["return"][0]["id"]
                        props = client.call("ak.wwise.core.object.get", {
                            "from": {"id": [audio_id]},
                            "options": {"return": ["sound:originalWavFilePath"]}
                        })
                        
                        wav_path = props["return"][0].get("sound:originalWavFilePath", "")
                        if wav_path and f"_ {phrase_num}.wav" in wav_path:
                            print(f"  Phrase_{phrase_num}: ✓ Audio file correctly linked")
                        else:
                            print(f"  Phrase_{phrase_num}: ✗ Path: {wav_path}")
                    else:
                        print(f"  Phrase_{phrase_num}: ✗ No audio source")
            
    except Exception as e:
        print(f"ERROR: {e}")
        import traceback
        traceback.print_exc()
        sys.exit(1)

if __name__ == "__main__":
    main()

