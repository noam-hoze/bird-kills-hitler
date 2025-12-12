#!/usr/bin/env python3
"""
Configure 3D spatialization on the Bird Phrases bus hierarchy.

This script enables 3D spatialization on the Bird Phrases bus so that
all routed sounds will be spatialized in 3D space.
"""

from waapi import WaapiClient
import sys

def main():
    try:
        with WaapiClient() as client:
            print("Configuring 3D spatialization on Bird Phrases bus...")
            
            # Find the Bird Phrases bus
            bus_result = client.call("ak.wwise.core.object.get", {
                "from": {"path": ["\\Master-Mixer Hierarchy\\Default Work Unit\\Master Audio Bus\\Bird Phrases"]}
            })
            
            if not bus_result or not bus_result.get("return"):
                print("ERROR: Could not find Bird Phrases bus")
                sys.exit(1)
            
            bus_id = bus_result["return"][0]["id"]
            print(f"Found Bird Phrases bus: {bus_id}")
            
            # Enable 3D spatialization
            client.call("ak.wwise.core.object.setProperty", {
                "object": bus_id,
                "property": "3DSpatialization",
                "value": 2  # 2 = Position + Orientation
            })
            
            print("  Set 3DSpatialization to Position + Orientation (value: 2)")
            
            print(f"\n✓ Successfully configured 3D spatialization on Bird Phrases bus")
            print(f"\nAll sounds routed to Track_X_Bus (children of Bird Phrases) will now be spatialized.")
            
    except Exception as e:
        print(f"ERROR: {e}")
        import traceback
        traceback.print_exc()
        sys.exit(1)

if __name__ == "__main__":
    main()

