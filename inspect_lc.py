with open('packet-courier/Assets/_Scenes/World1_Segment1.unity', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Find LevelContent GameObject ID
lc_match = re.search(r'm_Name: LevelContent.*?(?=--- !u!)', text, re.DOTALL)
print('LevelContent match:', lc_match.group(0) if lc_match else 'None')

# Find all GameObjects in scene with their components
for m in re.finditer(r'--- !u!1 &(\d+)\nGameObject:.*?\nm_Name: (.*?)\n(.*?)(?=--- !u!)', text, re.DOTALL):
    gid = m.group(1)
    name = m.group(2)
    body = m.group(3)
    # Check if has collider
    has_col = 'Collider' in body
    print(f'GO {gid}: {name}, hasCollider={has_col}')
