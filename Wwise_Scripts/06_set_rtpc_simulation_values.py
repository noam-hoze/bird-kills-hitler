#!/usr/bin/env python3
"""
Set RTPC Simulation Values for testing in Wwise Authoring.

The "InitialValue" property of Game Parameters is used as the simulation value
when testing in Wwise Authoring (without the game running). This script sets
all Bus_X_Volume RTPCs to 100 so you can hear all phrases when testing.

Note: In Unity, the game will override these values with AkSoundEngine.SetRTPCValue()
"""

from waapi import WaapiClient
import sys

def main():
    try:
        with WaapiClient() as client:
            print("Setting RTPC Simulation Values for Wwise Authoring testing...\n")
            
            # Search for all Game Parameters
            all_objects = client.call("ak.wwise.core.object.get", {
                "from": {"ofType": ["WorkUnit"]},
                "transform": [{"select": ["descendants"]}],
                "options": {"return": ["name", "type", "id"]}
            })
            
            rtpcs_found = []
            for obj in all_objects.get("return", []):
                if obj.get("type") == "GameParameter":
                    rtpcs_found.append(obj)
            
            print(f"Found {len(rtpcs_found)} Game Parameters total")
            
            # Filter for Bus_X_Volume RTPCs and set their simulation value
            count = 0
            errors = []
            
            for rtpc in rtpcs_found:
                rtpc_name = rtpc.get("name", "")
                
                if rtpc_name.startswith("Bus_") and rtpc_name.endswith("_Volume"):
                    try:
                        # Set InitialValue (simulation value) to 100
                        client.call("ak.wwise.core.object.setProperty", {
                            "object": rtpc["id"],
                            "property": "InitialValue",
                            "value": 100  # Full volume for testing
                        })
                        
                        count += 1
                        if count % 10 == 0:
                            print(f"  Updated {count} RTPCs...")
                            
                    except Exception as e:
                        errors.append(f"{rtpc_name}: {e}")
            
            print(f"\n✓ Updated {count} Bus_X_Volume RTPCs to simulation value = 100")
            
            if errors:
                print(f"\nErrors encountered:")
                for error in errors[:10]:  # Show first 10 errors
                    print(f"  - {error}")
            
            print(f"\n✓ You can now test all phrases in Wwise Authoring!")
            print(f"  The simulation values will be used when testing without Unity running.")
            print(f"  In Unity, the game script will control these RTPC values dynamically.")
            
    except Exception as e:
        print(f"ERROR: {e}")
        import traceback
        traceback.print_exc()
        sys.exit(1)

if __name__ == "__main__":
    main()

