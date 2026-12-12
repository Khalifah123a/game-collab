with open(r'd:/unity/game-collab/packet-courier/Assets/_Scenes/World1_Segment1.unity', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# find LevelContent Transform
m = re.search(r'm_Name: LevelContent.*?(?=--- !u!|\Z)', text, re.DOTALL)
if m:
    print(m.group(0)[:600])

# Find all children of LevelContent or all objects in the scene
m_all = re.findall(r'--- !u!1 &(\d+)\s+GameObject:.*?m_Name: ([^\n]+)', text, re.DOTALL)
for fid, name in m_all:
    print(f'GO {fid}: {name}')
