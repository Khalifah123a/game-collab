from PIL import Image
import numpy as np

im = Image.open('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/.user_uploaded/media_1793663936833_3aa81363.png').convert('RGB')
arr = np.array(im)
h, w, c = arr.shape

# Let's inspect column x=150 from y=100 to y=430:
for y in range(100, h):
    r, g, b = arr[y, 150]
    # Check if this pixel belongs to ceiling, background, or floor:
    if y % 15 == 0:
        print(f'y={y}: ({r}, {g}, {b})')
