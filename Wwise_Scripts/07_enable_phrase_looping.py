#!/usr/bin/env python3
"""
Enable infinite looping on all phrase AudioFileSource objects.

This script adds the necessary properties to make all phrases loop infinitely:
- OverrideWavLoop (bool) = True - Enables the Loop checkbox
- LoopEnd (Real64) = 0 - Sets loop point to end of file (infinite loop)
- TrimEnd (Real64) = 0 - No trim at end

IMPORTANT: This modifies the XML file directly. Make sure to reload the Sfx 
work unit in Wwise after running this script (right-click → Reload).
"""

import xml.etree.ElementTree as ET
import sys

def main():
    try:
        print("Enabling infinite looping on all phrase AudioFileSource objects...\n")
        
        # Parse Sfx.wwu
        tree = ET.parse('Wwise/Containers/Sfx.wwu')
        root = tree.getroot()
        
        # Find SFX_Parker_Phrases BlendContainer
        blend = root.find('.//{*}BlendContainer[@Name="SFX_Parker_Phrases"]')
        
        if blend is None:
            print("ERROR: SFX_Parker_Phrases BlendContainer not found!")
            sys.exit(1)
        
        print("Found SFX_Parker_Phrases BlendContainer")
        
        # Find all AudioFileSources
        audio_sources = blend.findall('.//{*}AudioFileSource')
        print(f"Found {len(audio_sources)} AudioFileSource objects\n")
        
        modified = 0
        
        for audio_source in audio_sources:
            as_name = audio_source.get('Name', '')
            
            # Get the namespace from the tag
            tag_prefix = audio_source.tag.rsplit('}', 1)[0] + '}' if '}' in audio_source.tag else ''
            
            # Check if PropertyList exists
            prop_list = audio_source.find(f'{tag_prefix}PropertyList')
            
            if prop_list is None:
                # Create PropertyList
                prop_list = ET.Element(f'{tag_prefix}PropertyList')
                
                # Insert before ReferenceList if it exists
                ref_list = audio_source.find(f'{tag_prefix}ReferenceList')
                if ref_list is not None:
                    index = list(audio_source).index(ref_list)
                    audio_source.insert(index, prop_list)
                else:
                    audio_source.insert(0, prop_list)
            
            # Define required properties for infinite looping
            required_props = {
                'LoopEnd': {'Type': 'Real64', 'Value': '0'},
                'OverrideWavLoop': {'Type': 'bool', 'Value': 'True'},
                'TrimEnd': {'Type': 'Real64', 'Value': '0'}
            }
            
            # Add or update each property
            for prop_name, prop_attrs in required_props.items():
                existing_prop = None
                for prop in prop_list.findall(f'{tag_prefix}Property'):
                    if prop.get('Name') == prop_name:
                        existing_prop = prop
                        break
                
                if existing_prop is None:
                    # Create new property
                    attrs = {'Name': prop_name}
                    attrs.update(prop_attrs)
                    ET.SubElement(prop_list, f'{tag_prefix}Property', attrs)
                else:
                    # Update existing
                    for key, value in prop_attrs.items():
                        existing_prop.set(key, value)
            
            modified += 1
            if modified % 10 == 0:
                print(f"  Modified {modified}/75...")
        
        print(f"\n✓ Modified {modified} AudioFileSource objects")
        
        # Save with proper formatting
        ET.indent(tree, space='\t')
        tree.write('Wwise/Containers/Sfx.wwu', encoding='utf-8', xml_declaration=True)
        
        print("✓ Saved to Wwise/Containers/Sfx.wwu")
        print("\n" + "="*60)
        print("NEXT STEPS:")
        print("1. In Wwise: Right-click 'Sfx' work unit → Reload")
        print("2. Verify: Select any phrase → Sources tab → Loop should be enabled")
        print("3. Regenerate SoundBanks (F7)")
        print("="*60)
        
    except Exception as e:
        print(f"ERROR: {e}")
        import traceback
        traceback.print_exc()
        sys.exit(1)

if __name__ == "__main__":
    main()

