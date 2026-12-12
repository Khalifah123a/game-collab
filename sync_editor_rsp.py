import os

rsp_path = os.path.join('packet-courier', 'Library', 'Bee', 'artifacts', '1900b0aE.dag', 'Assembly-CSharp-Editor.rsp')
with open(rsp_path, 'r', encoding='utf-8') as f:
    content = f.read()

lines = content.splitlines()
target = 'Assets/_Scripts/Editor/SpriteAnimationProfileEditor.cs'
if target not in [l.strip().strip('"').replace('\\', '/') for l in lines]:
    lines.append(f'"{target}"')
    with open(rsp_path, 'w', encoding='utf-8') as f:
        f.write('\n'.join(lines) + '\n')
    print('Added SpriteAnimationProfileEditor.cs to Assembly-CSharp-Editor.rsp')
else:
    print('Already present')
