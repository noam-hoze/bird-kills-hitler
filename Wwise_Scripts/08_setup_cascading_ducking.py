#!/usr/bin/env python3
"""
Setup cascading auto-ducking for Parker phrase buses.

This script configures auto-ducking so that each Track_X_Bus ducks all 
lower-numbered Track buses (Track_1_Bus through Track_(X-1)_Bus).

Example:
- Track_1_Bus: ducks nothing
- Track_2_Bus: ducks Track_1_Bus
- Track_3_Bus: ducks Track_1_Bus, Track_2_Bus
- ...
- Track_75_Bus: ducks Track_1_Bus through Track_74_Bus

Usage:
  python3 Wwise_Scripts/08_setup_cascading_ducking.py [--bus-name BUS_NAME]
  
  --bus-name: Name of parent bus containing Track buses (default: "Bird Phrases")
              or "ParkerPhrases" for Phrase_X buses

IMPORTANT: This modifies the XML file directly. Make sure to reload the 
Busses work unit in Wwise after running this script (right-click → Reload).
"""

import xml.etree.ElementTree as ET
import sys
import re
import argparse

def main():
    try:
        # Parse command line arguments
        parser = argparse.ArgumentParser(description='Setup cascading auto-ducking')
        parser.add_argument('--bus-name', default='Bird Phrases', 
                           help='Parent bus name (default: "Bird Phrases")')
        args = parser.parse_args()
        
        bus_name = args.bus_name
        
        print(f"Setting up cascading auto-ducking for buses under '{bus_name}'...\n")
        
        # Parse Busses work unit
        tree = ET.parse('Wwise/Busses/Default Work Unit.wwu')
        root = tree.getroot()
        
        # Find parent bus (search recursively)
        parker_bus = None
        for bus in root.iter():
            if bus.tag.endswith('Bus') and bus.get('Name') == bus_name:
                parker_bus = bus
                break
        
        if parker_bus is None:
            print(f"ERROR: '{bus_name}' bus not found!")
            print(f"Searching for buses in the XML...")
            # Debug: show available buses
            bus_names = [b.get('Name') for b in root.iter() if b.tag.endswith('Bus') and b.get('Name')]
            print(f"Available buses: {', '.join(bus_names[:10])}... (showing first 10)")
            sys.exit(1)
        
        print(f"Found '{bus_name}' bus")
        
        # Get namespace
        tag_prefix = parker_bus.tag.rsplit('}', 1)[0] + '}' if '}' in parker_bus.tag else ''
        
        # Find ChildrenList
        children_list = parker_bus.find(f'{tag_prefix}ChildrenList')
        if children_list is None:
            print(f"ERROR: No ChildrenList found in '{bus_name}' bus!")
            sys.exit(1)
        
        # Find all Track_X_Bus or Phrase_X buses
        phrase_buses = []
        bus_pattern = r'Track_(\d+)_Bus' if bus_name == 'Bird Phrases' else r'Phrase_(\d+)'
        
        for bus in children_list.findall(f'{tag_prefix}Bus'):
            name = bus.get('Name', '')
            match = re.match(bus_pattern, name)
            if match:
                phrase_num = int(match.group(1))
                bus_id = bus.get('ID', '')
                phrase_buses.append({
                    'num': phrase_num,
                    'name': name,
                    'id': bus_id,
                    'element': bus
                })
        
        # Sort by phrase number
        phrase_buses.sort(key=lambda x: x['num'])
        
        bus_type = "Track buses" if bus_name == 'Bird Phrases' else "Phrase buses"
        print(f"Found {len(phrase_buses)} {bus_type}")
        if len(phrase_buses) == 0:
            print(f"ERROR: No buses matching pattern {bus_pattern} found!")
            sys.exit(1)
        
        print(f"Range: {phrase_buses[0]['name']} to {phrase_buses[-1]['name']}\n")
        
        # Ducking parameters
        DUCKING_VOLUME = -25  # dB
        FADE_IN_TIME = 1      # seconds
        FADE_OUT_TIME = 1     # seconds
        FADE_CURVE = "FadeLinear"
        
        total_ducks = 0
        
        # For each phrase bus, add ducking for all lower-numbered phrases
        for i, phrase in enumerate(phrase_buses):
            phrase_num = phrase['num']
            phrase_name = phrase['name']
            phrase_elem = phrase['element']
            
            # Get all lower-numbered phrases to duck
            targets = [p for p in phrase_buses if p['num'] < phrase_num]
            
            if len(targets) == 0:
                print(f"{phrase_name}: No targets (lowest bus)")
                continue
            
            target_names = ', '.join([t['name'] for t in targets])
            print(f"{phrase_name}: Adding {len(targets)} ducking target(s) [{target_names}]")
            
            # Remove existing DuckingList if it exists
            existing_ducking = phrase_elem.find(f'{tag_prefix}DuckingList')
            if existing_ducking is not None:
                phrase_elem.remove(existing_ducking)
            
            # Create new DuckingList
            ducking_list = ET.Element(f'{tag_prefix}DuckingList')
            
            # Add DuckItem for each target
            for target in targets:
                duck_item = ET.SubElement(ducking_list, f'{tag_prefix}DuckItem')
                
                # Add BusRef
                bus_ref = ET.SubElement(duck_item, f'{tag_prefix}BusRef', {
                    'Name': target['name'],
                    'ID': target['id']
                })
                
                # Add DuckingParam
                ducking_param = ET.SubElement(duck_item, f'{tag_prefix}DuckingParam')
                
                volume = ET.SubElement(ducking_param, f'{tag_prefix}Volume')
                volume.text = str(DUCKING_VOLUME)
                
                fade_in = ET.SubElement(ducking_param, f'{tag_prefix}FadeInTime')
                fade_in.text = str(FADE_IN_TIME)
                
                fade_out = ET.SubElement(ducking_param, f'{tag_prefix}FadeOutTime')
                fade_out.text = str(FADE_OUT_TIME)
                
                fade_curve = ET.SubElement(ducking_param, f'{tag_prefix}FadeCurve')
                fade_curve.text = FADE_CURVE
                
                total_ducks += 1
            
            # Insert DuckingList after ChildrenList if it exists, otherwise at the end
            children = phrase_elem.find(f'{tag_prefix}ChildrenList')
            if children is not None:
                index = list(phrase_elem).index(children) + 1
                phrase_elem.insert(index, ducking_list)
            else:
                phrase_elem.append(ducking_list)
        
        print(f"\n✓ Configured {total_ducks} total ducking relationships")
        
        # Save with proper formatting
        ET.indent(tree, space='\t')
        tree.write('Wwise/Busses/Default Work Unit.wwu', encoding='utf-8', xml_declaration=True)
        
        print("✓ Saved to Wwise/Busses/Default Work Unit.wwu")
        print("\n" + "="*60)
        print("NEXT STEPS:")
        print("1. In Wwise: Right-click 'Busses > Default Work Unit' → Reload")
        print(f"2. Verify: Select any bus under '{bus_name}' → AUTO-DUCKING tab")
        print("3. You should see lower-numbered buses in the Target Bus list")
        print("4. Test: Play multiple phrases to verify ducking behavior")
        print("="*60)
        
    except Exception as e:
        print(f"ERROR: {e}")
        import traceback
        traceback.print_exc()
        sys.exit(1)

if __name__ == "__main__":
    main()

