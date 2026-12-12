import re

with open('packet-courier/Assets/_Scripts/Level/StageParkourGenerator.cs', 'r', encoding='utf-8') as f:
    code = f.read()

for m in re.finditer(r'CreateSolidGround\([^,]+,\s*"([^"]+)",\s*new Vector3\(([^)]+)\),\s*([0-9.]+f?),\s*([0-9.]+f?)', code):
    print(f'{m.group(1)}: pos=({m.group(2)}), w={m.group(3)}, h={m.group(4)}')
