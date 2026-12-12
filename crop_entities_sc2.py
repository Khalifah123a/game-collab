from PIL import Image

im = Image.open('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/full_safe_chamber_sc2.png')
w, h = im.size

# Let's crop:
# 1. Overclock: x 0..120, y 100..320
im.crop((0, 100, 120, 320)).save('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/sc2_overclock.png')
# 2. Robot: x 120..220, y 100..320
im.crop((120, 100, 220, 320)).save('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/sc2_robot.png')
# 3. Shop: x 220..320, y 100..320
im.crop((220, 100, 320, 320)).save('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/sc2_shop.png')
# 4. Door and Player: x 320..500, y 100..320
im.crop((320, 100, 500, 320)).save('C:/Users/khaleefa/.gemini/antigravity/brain/75d4bc48-ce3f-4b6d-ad43-c9cfe6cd9fa0/sc2_door_player.png')

print('All 4 cropped successfully!')
