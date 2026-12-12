with open('packet-courier/Assets/_Scenes/World1_Segment1.unity', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Find all PrefabInstance blocks
prefabs = re.findall(r'--- !u!1001 &(\d+)\nPrefabInstance:.*?\n(.*?)(?=--- !u!)', text, re.DOTALL)
print(f'Total PrefabInstances: {len(prefabs)}')

for pid, pbody in prefabs:
    # Find source prefab guid
    guid_m = re.search(r'guid: ([a-f0-9]+)', pbody)
    guid = guid_m.group(1) if guid_m else 'NoGuid'
    
    # Find modifications like m_Name or positions
    names = re.findall(r'propertyPath: m_Name\s+value: (.*)', pbody)
    positions_x = re.findall(r'propertyPath: m_LocalPosition.x\s+value: (.*)', pbody)
    positions_y = re.findall(r'propertyPath: m_LocalPosition.y\s+value: (.*)', pbody)
    print(f'PrefabInstance {pid} (guid {guid}): names={names}, x={positions_x[:2]}, y={positions_y[:2]}')
