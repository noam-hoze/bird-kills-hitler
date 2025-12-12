#!/usr/bin/env python3
"""
Set Output Bus routing for all SFX phrases with OverrideOutput enabled.

IMPORTANT: This script enables OverrideOutput (Override Parent checkbox in Wwise UI)
and sets the OutputBus reference for each Sound object. Without OverrideOutput enabled,
the Sound will inherit its parent's bus routing instead of using its own OutputBus.
"""

from waapi import WaapiClient
import sys

def main():
    try:
        with WaapiClient() as client:
            print("Setting bus routing with OverrideOutput for all phrases...\n")
            
            # Get the BlendContainer
            blend_result = client.call("ak.wwise.core.object.get", {
                "from": {"path": ["\\Containers\\Sfx\\SFX_Parker_Phrases"]}
            })
            
            if not blend_result or not blend_result["return"]:
                print("ERROR: Could not find SFX_Parker_Phrases BlendContainer")
                sys.exit(1)
            
            blend_id = blend_result["return"][0]["id"]
            
            # Get all Sound objects
            sounds_result = client.call("ak.wwise.core.object.get", {
                "from": {"id": [blend_id]},
                "transform": [{"select": ["children"]}],
                "options": {"return": ["name", "id"]}
            })
            
            print(f"Found {len(sounds_result['return'])} sounds")
            
            count = 0
            errors = []
            
            for sound in sounds_result["return"]:
                name = sound["name"]
                if name.startswith("Phrase_"):
                    phrase_num = int(name.replace("Phrase_", ""))
                    
                    try:
                        # CRITICAL: Enable OverrideOutput first
                        client.call("ak.wwise.core.object.setProperty", {
                            "object": sound["id"],
                            "property": "OverrideOutput",
                            "value": True
                        })
                        
                        # Get the corresponding bus
                        bus_path = f"\\Master-Mixer Hierarchy\\Default Work Unit\\Master Audio Bus\\Bird Phrases\\Track_{phrase_num}_Bus"
                        bus_result = client.call("ak.wwise.core.object.get", {
                            "from": {"path": [bus_path]}
                        })
                        
                        if bus_result and bus_result["return"]:
                            bus_id = bus_result["return"][0]["id"]
                            
                            # Set OutputBus reference
                            client.call("ak.wwise.core.object.setReference", {
                                "object": sound["id"],
                                "reference": "OutputBus",
                                "value": bus_id
                            })
                            
                            count += 1
                            if count % 10 == 0:
                                print(f"  Configured {count}/75...")
                        else:
                            errors.append(f"{name}: Bus Track_{phrase_num}_Bus not found")
                            
                    except Exception as e:
                        errors.append(f"{name}: {e}")
            
            print(f"\n✓ Configured {count} phrases")
            
            if errors:
                print(f"\nErrors encountered:")
                for error in errors:
                    print(f"  - {error}")
            
            # Verify a few
            print("\nVerifying first 3 and last 3 phrases:")
            verify_phrases = [1, 2, 3, 73, 74, 75]
            
            for phrase_num in verify_phrases:
                sfx_result = client.call("ak.wwise.core.object.get", {
                    "from": {"path": [f"\\Containers\\Sfx\\SFX_Parker_Phrases\\Phrase_{phrase_num}"]}
                })
                
                if sfx_result and sfx_result["return"]:
                    props = client.call("ak.wwise.core.object.get", {
                        "from": {"id": [sfx_result["return"][0]["id"]]},
                        "options": {"return": ["@OverrideOutput", "@OutputBus"]}
                    })
                    
                    override = props["return"][0].get("@OverrideOutput")
                    output_bus = props["return"][0].get("@OutputBus")
                    
                    if output_bus and override:
                        bus_name = output_bus["name"]
                        expected = f"Track_{phrase_num}_Bus"
                        status = "✓" if bus_name == expected else "✗"
                        print(f"  Phrase_{phrase_num}: {status} OverrideOutput={override}, Bus={bus_name}")
                    else:
                        print(f"  Phrase_{phrase_num}: ✗ Override={override}, Bus={output_bus}")
            
            print(f"\n✓ All phrases should now route to their corresponding Track_X_Bus")
            print(f"  Verify in Wwise: Select any Phrase sound → Routing tab → 'Override Parent' should be checked")
            
    except Exception as e:
        print(f"ERROR: {e}")
        import traceback
        traceback.print_exc()
        sys.exit(1)

if __name__ == "__main__":
    main()

