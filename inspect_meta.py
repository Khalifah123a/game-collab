import re

names = ['npc_dispatch', 'shop_kiosk', 'npc_shop', 'puzzle_terminal', 'overclock_terminal', 'safepad', 'ground_w1']
for name in names:
    meta_path = f'packet-courier/Assets/Resources/GeneratedArt/{name}.png.meta'
    with open(meta_path, 'r', encoding='utf-8') as f:
        text = f.read()
    ppu = re.search(r'spritePixelsToUnits: (\d+)', text)
    pivot = re.search(r'alignment: (\d+)', text)
    pivot_pt = re.search(r'spritePivot: {x: ([^,]+), y: ([^}]+)}', text)
    mesh_type = re.search(r'spriteMeshType: (\d+)', text)
    ppu_val = ppu.group(1) if ppu else '?'
    mt_val = mesh_type.group(1) if mesh_type else '?'
    al_val = pivot.group(1) if pivot else '?'
    p_val = pivot_pt.groups() if pivot_pt else '?'
    print(f'{name}: PPU={ppu_val}, meshType={mt_val}, alignment={al_val}, pivot={p_val}')
