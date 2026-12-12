from PIL import Image

im = Image.open('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/.user_uploaded/media_1793676824405_e92db17a.png')
# Crop the entire vertical slice from x=0 to 1024, y=200 to 500
w, h = im.size
crop = im.crop((0, 200, w, h))
crop.save('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/slice_floor_entities.png')
print('Saved slice_floor_entities.png')
