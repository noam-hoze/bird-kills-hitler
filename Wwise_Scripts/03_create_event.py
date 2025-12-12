#!/usr/bin/env python3
"""
Create Wwise event to trigger the SFX BlendContainer.

This script creates the Play_SFX_Parker_Phrases event that Unity will use
to trigger the BlendContainer containing all 75 spatialized phrase sounds.
"""

from waapi import WaapiClient
import sys

def main():
    try:
        with WaapiClient() as client:
            print("Creating Play_SFX_Parker_Phrases event...")
            
            # Find the SFX events work unit
            events_wu_result = client.call("ak.wwise.core.object.get", {
                "from": {"path": ["\\Events\\SFX"]}
            })
            
            if not events_wu_result or not events_wu_result.get("return"):
                print("ERROR: Could not find SFX events work unit")
                sys.exit(1)
            
            events_parent_id = events_wu_result["return"][0]["id"]
            print(f"Found SFX events work unit: {events_parent_id}")
            
            # Find the BlendContainer
            blend_result = client.call("ak.wwise.core.object.get", {
                "from": {"path": ["\\Containers\\Sfx\\SFX_Parker_Phrases"]}
            })
            
            if not blend_result or not blend_result.get("return"):
                print("ERROR: Could not find SFX_Parker_Phrases BlendContainer")
                sys.exit(1)
                
            blend_id = blend_result["return"][0]["id"]
            print(f"Found SFX_Parker_Phrases BlendContainer: {blend_id}")
            
            # Create the event
            event_result = client.call("ak.wwise.core.object.create", {
                "parent": events_parent_id,
                "type": "Event",
                "name": "Play_SFX_Parker_Phrases",
                "onNameConflict": "rename"
            })
            
            event_id = event_result["id"]
            print(f"Created event: {event_id}")
            
            # Create Play action for the event
            action_result = client.call("ak.wwise.core.object.create", {
                "parent": event_id,
                "type": "Action",
                "name": "",
                "onNameConflict": "replace"
            })
            
            action_id = action_result["id"]
            print(f"Created action: {action_id}")
            
            # Set the action type to Play (1)
            client.call("ak.wwise.core.object.setProperty", {
                "object": action_id,
                "property": "ActionType",
                "value": 1  # 1 = Play
            })
            
            # Set the action target to the BlendContainer
            client.call("ak.wwise.core.object.setReference", {
                "object": action_id,
                "reference": "Target",
                "value": blend_id
            })
            
            print(f"\n✓ Successfully created Play_SFX_Parker_Phrases event")
            print(f"  Event ID: {event_id}")
            print(f"  Target: SFX_Parker_Phrases BlendContainer")
            print(f"\nThis event can now be called from Unity:")
            print(f'  AkSoundEngine.PostEvent("Play_SFX_Parker_Phrases", gameObject);')
            
    except Exception as e:
        print(f"ERROR: {e}")
        import traceback
        traceback.print_exc()
        sys.exit(1)

if __name__ == "__main__":
    main()

