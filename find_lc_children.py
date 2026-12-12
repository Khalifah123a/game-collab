with open('packet-courier/Assets/_Scenes/World1_Segment1.unity', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Find LevelContent GameObject
lc_go = re.search(r'--- !u!1 &(\d+)\nGameObject:.*?\nm_Name: LevelContent', text)
if lc_go:
    lc_id = lc_go.group(1)
    print('LevelContent GO ID:', lc_id)
    # Find its transform
    lc_tr = re.search(r'--- !u!4 &(\d+)\nTransform:.*?\nm_GameObject: {fileID: ' + lc_id + '}', text)
    if lc_tr:
        tr_id = lc_tr.group(1)
        print('LevelContent Transform ID:', tr_id)
        # Find children
        m = re.search(r'--- !u!4 &' + tr_id + r'\nTransform:(.*?)(?=--- !u!)', text, re.DOTALL)
        if m:
            print(m.group(1))
