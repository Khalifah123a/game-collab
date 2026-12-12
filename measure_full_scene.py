from PIL import Image
import numpy as np

im = Image.open('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/.user_uploaded/media_1793663936833_3aa81363.png').convert('RGB')
arr = np.array(im)
h, w, c = arr.shape
print('Full image shape:', w, h)

# 1. Overclock Terminal (x around 100):
# Find bright blue base around x=108
for y in range(h):
    r, g, b = arr[y, 108]
    if r < 50 and g > 180 and b > 200:
        base_y = y
print('Overclock Terminal base Y:', base_y)

# 2. Robot (x around 205):
for y in range(h-1, -1, -1):
    r, g, b = arr[y, 205]
    if r < 50 and g > 180 and b > 200: # cyan feet line
        print('Robot feet Y:', y)
        break

# 3. Protocol Terminal (x around 285):
# Small box bottom
for y in range(h-1, -1, -1):
    r, g, b = arr[y, 285]
    if r < 40 and g > 120 and b > 140: # cyan line on protocol terminal
        print('Protocol Terminal cyan line Y:', y)
        break

# 4. Shop Kiosk (x around 320):
for y in range(h-1, -1, -1):
    r, g, b = arr[y, 320]
    if r < 50 and g > 180 and b > 180: # cyan/green bottom stripe of shop counter
        print('Shop counter bottom stripe Y:', y)
        break

# 5. Metal floor of safe chamber (x=150):
for y in range(150, h):
    r, g, b = arr[y, 150]
    if (r > 30 or g > 40 or b > 50) and not (r < 10 and g < 20 and b < 25):
        print('Metal floor top at x=150 Y:', y)
        break

# 6. Green platform top (x=450):
for y in range(150, h):
    r, g, b = arr[y, 450]
    if r < 50 and g > 240 and b > 150: # bright cyan top of platform
        print('Green platform top at x=450 Y:', y)
        break

# 7. Player feet (x around 448):
for y in range(150, 350):
    r, g, b = arr[y, 448]
    # Orange cap
    if r > 200 and 100 < g < 180:
        print('Player cap Y:', y)
        break

for y in range(y, 350):
    r, g, b = arr[y, 448]
    if r < 15 and g < 25 and b < 30: # background below player feet
        print('Player bottom Y:', y - 1)
        break

# 8. Doorway base (x around 370 - post east/west):
for y in range(150, h):
    r, g, b = arr[y, 370]
    if r < 50 and g > 200 and b > 180:
        door_top = y
        break
for y in range(door_top + 10, h):
    r, g, b = arr[y, 370]
    if r < 20 and g < 30 and b < 35:
        print('Doorway post bottom Y:', y - 1)
        break
