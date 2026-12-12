with open('packet-courier/Assets/_Scenes/World1_Segment1.unity', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Find m_Children under 1493381081
m = re.search(r'&1493381081\nTransform:.*?m_Children:(.*?)(?=m_Father)', text, re.DOTALL)
if m:
    child_ids = re.findall(r'- {fileID: (\d+)}', m.group(1))
    print(f'Total children: {len(child_ids)}')
    for cid in child_ids:
        # Find Transform cid
        tr_m = re.search(r'--- !u!4 &' + cid + r'\nTransform:.*?\nm_GameObject: {fileID: (\d+)}', text)
        if tr_m:
            gid = tr_m.group(1)
            # Find GameObject name
            go_m = re.search(r'--- !u!1 &' + gid + r'\nGameObject:.*?\nm_Name: (.*?)\n', text)
            name = go_m.group(1) if go_m else 'Unknown'
            # Find position
            pos_m = re.search(r'm_LocalPosition: {x: ([^,]+), y: ([^,]+), z: ([^}]+)}', tr_m.group(0))
            pos = pos_m.groups() if pos_m else 'None'
            print(f'Child {cid} (GO {gid}): {name} at {pos}')
        else:
            # Maybe stripped prefab
            p_m = re.search(r'--- !u!4 &' + cid + r' stripped\nTransform:.*?\nm_CorrespondingSourceObject: {fileID: (\d+)', text)
            print(f'Stripped child {cid}')
