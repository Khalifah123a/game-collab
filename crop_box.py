from PIL import Image

im = Image.open('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/slice_floor_entities.png')
# small box is around x: 260-310, y: 150-220
crop = im.crop((260, 150, 310, 220))
crop.save('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/crop_box.png')
print('Saved crop_box.png')
