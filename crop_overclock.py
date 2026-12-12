from PIL import Image

im = Image.open('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/full_safe_chamber_sc2.png')
# Overclock terminal is around x: 10-80, y: 150-350
crop = im.crop((10, 150, 90, 350))
crop.save('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/crop_overclock_pedestal.png')
print('Saved crop_overclock_pedestal.png')
