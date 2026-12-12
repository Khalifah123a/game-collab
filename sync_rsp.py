import os
import glob

rsp_path = os.path.join('packet-courier', 'Library', 'Bee', 'artifacts', '1900b0aE.dag', 'Assembly-CSharp.rsp')
with open(rsp_path, 'r', encoding='utf-8') as f:
    rsp_content = f.read()

lines = rsp_content.splitlines()
existing = set()
for line in lines:
    clean = line.strip().strip('"').replace('\\', '/')
    existing.add(clean)

new_files = [
    'Assets/_Scripts/Animation/SpriteAnimationProfile.cs',
    'Assets/_Scripts/Level/Enemy_Worm.cs',
    'Assets/_Scripts/Level/Boss_MyDoom.cs'
]

added = []
for nf in new_files:
    if nf not in existing:
        lines.append(f'"{nf}"')
        added.append(nf)

if added:
    with open(rsp_path, 'w', encoding='utf-8') as f:
        f.write('\n'.join(lines) + '\n')
    print('Added to Assembly-CSharp.rsp:', added)
else:
    print('Already present.')
