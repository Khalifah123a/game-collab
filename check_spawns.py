import os, re

for root, dirs, files in os.walk('packet-courier/Assets/_Scenes'):
    for f in files:
        if f.endswith('.unity'):
            p = os.path.join(root, f)
            with open(p, 'r', encoding='utf-8', errors='ignore') as file:
                content = file.read()
                # find playerSpawn
                m = re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^\}]+)\}.*?Player', content, re.DOTALL)
                # or find Player_
                p_match = re.search(r'm_Name: Player_([0-9_-]+)', content)
                p_name = p_match.group(1) if p_match else 'none'
                print(f'{f}: {p_name}')
