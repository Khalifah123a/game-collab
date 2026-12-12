from PIL import Image

im = Image.open('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/.user_uploaded/media_1793663936833_3aa81363.png')
# Save full game area
w, h = im.size
crop = im.crop((50, 50, 950, 480))
crop.save('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/full_safe_chamber_sc2.png')
print('Saved full_safe_chamber_sc2.png')
