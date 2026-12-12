from PIL import Image
import numpy as np

for name in ['npc_dispatch', 'shop_kiosk', 'npc_shop', 'puzzle_terminal', 'overclock_terminal']:
    im = Image.open(f'packet-courier/Assets/Resources/GeneratedArt/{name}.png')
    arr = np.array(im)
    # Check bottom rows (y from h-1 down to 0 in image coordinates, where y=h-1 is bottom)
    h, w, c = arr.shape
    alpha = arr[:, :, 3]
    bottom_non_empty = 0
    top_non_empty = 0
    for y in range(h - 1, -1, -1):
        if np.any(alpha[y, :] > 0):
            bottom_non_empty = y
            break
    for y in range(h):
        if np.any(alpha[y, :] > 0):
            top_non_empty = y
            break
    print(f'{name} (h={h}, w={w}): top_opaque_row={top_non_empty}, bottom_opaque_row={bottom_non_empty}, blank_bottom_rows={h - 1 - bottom_non_empty}')
