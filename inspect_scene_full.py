import re

with open('packet-courier/Assets/_Scenes/World1_Segment1.unity', 'r', encoding='utf-8') as f:
    text = f.read()

gos = {}
for m in re.finditer(r'--- !u!1 &(\d+)\nGameObject:.*?\n  m_Name: (.*?)\n', text, re.DOTALL):
    gos[m.group(1)] = {'name': m.group(2)}

for m in re.finditer(r'--- !u!4 &(\d+)\nTransform:.*?\n  m_GameObject: {fileID: (\d+)}.*?\n  m_LocalPosition: {x: ([^,]+), y: ([^,]+), z: ([^}]+)}', text, re.DOTALL):
    gid = m.group(2)
    if gid in gos:
        gos[gid]['pos'] = (m.group(3).strip(), m.group(4).strip(), m.group(5).strip())

for gid, info in gos.items():
    print(f"{info.get('name')}: pos={info.get('pos')}")
