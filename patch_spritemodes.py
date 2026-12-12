import re

# 1. Patch StageParkourGenerator.cs
sp_path = r"d:\unity\game-collab\packet-courier\Assets\_Scripts\Level\StageParkourGenerator.cs"
with open(sp_path, "r", encoding="utf-8") as f:
    sp_content = f.read()

# Replace ground creation
old_ground = """        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("GeneratedArt/ground_w1");
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(width, thick);
        sr.sortingOrder = 5;"""

new_ground = """        var sr = go.AddComponent<SpriteRenderer>();
        var sGround = Resources.Load<Sprite>("GeneratedArt/ground_w1");
        sr.sprite = sGround;
        sr.drawMode = SpriteDrawMode.Simple;
        if (sGround != null)
        {
            float sw = sGround.rect.width / sGround.pixelsPerUnit;
            float sh = sGround.rect.height / sGround.pixelsPerUnit;
            sr.transform.localScale = new Vector3(width / Mathf.Max(0.01f, sw), thick / Mathf.Max(0.01f, sh), 1f);
        }
        sr.sortingOrder = 5;"""

# Replace oneway creation
old_oneway = """        var sr = go.AddComponent<SpriteRenderer>();
        var s = Resources.Load<Sprite>("GeneratedArt/platform_oneway_w1");
        if (s == null) s = Resources.Load<Sprite>("GeneratedArt/platform_oneway");
        sr.sprite = s;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(width, 0.45f);
        sr.sortingOrder = 6;"""

new_oneway = """        var sr = go.AddComponent<SpriteRenderer>();
        var s = Resources.Load<Sprite>("GeneratedArt/platform_oneway_w1");
        if (s == null) s = Resources.Load<Sprite>("GeneratedArt/platform_oneway");
        sr.sprite = s;
        sr.drawMode = SpriteDrawMode.Simple;
        if (s != null)
        {
            float sw = s.rect.width / s.pixelsPerUnit;
            float sh = s.rect.height / s.pixelsPerUnit;
            sr.transform.localScale = new Vector3(width / Mathf.Max(0.01f, sw), 0.45f / Mathf.Max(0.01f, sh), 1f);
        }
        sr.sortingOrder = 6;"""

# Replace moving platform creation
old_moving = """        var sr = go.AddComponent<SpriteRenderer>();
        var s = Resources.Load<Sprite>("GeneratedArt/platform_moving_w1");
        if (s == null) s = Resources.Load<Sprite>("GeneratedArt/platform_moving");
        sr.sprite = s;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(width, 0.6f);
        sr.sortingOrder = 6;"""

new_moving = """        var sr = go.AddComponent<SpriteRenderer>();
        var s = Resources.Load<Sprite>("GeneratedArt/platform_moving_w1");
        if (s == null) s = Resources.Load<Sprite>("GeneratedArt/platform_moving");
        sr.sprite = s;
        sr.drawMode = SpriteDrawMode.Simple;
        if (s != null)
        {
            float sw = s.rect.width / s.pixelsPerUnit;
            float sh = s.rect.height / s.pixelsPerUnit;
            sr.transform.localScale = new Vector3(width / Mathf.Max(0.01f, sw), 0.6f / Mathf.Max(0.01f, sh), 1f);
        }
        sr.sortingOrder = 6;"""

# Replace spike creation
old_spike = """        var sr = go.AddComponent<SpriteRenderer>();
        var s = Resources.Load<Sprite>("GeneratedArt/hazard_spikes_w1");
        if (s == null) s = Resources.Load<Sprite>("GeneratedArt/hazard_spikes");
        sr.sprite = s;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(width, 0.8f);
        sr.sortingOrder = 7;"""

new_spike = """        var sr = go.AddComponent<SpriteRenderer>();
        var s = Resources.Load<Sprite>("GeneratedArt/hazard_spikes_w1");
        if (s == null) s = Resources.Load<Sprite>("GeneratedArt/hazard_spikes");
        sr.sprite = s;
        sr.drawMode = SpriteDrawMode.Simple;
        if (s != null)
        {
            float sw = s.rect.width / s.pixelsPerUnit;
            float sh = s.rect.height / s.pixelsPerUnit;
            sr.transform.localScale = new Vector3(width / Mathf.Max(0.01f, sw), 0.8f / Mathf.Max(0.01f, sh), 1f);
        }
        sr.sortingOrder = 7;"""

# Normalize CRLF for matching
sp_normalized = sp_content.replace("\r\n", "\n")
sp_normalized = sp_normalized.replace(old_ground.replace("\r\n", "\n"), new_ground.replace("\r\n", "\n"))
sp_normalized = sp_normalized.replace(old_oneway.replace("\r\n", "\n"), new_oneway.replace("\r\n", "\n"))
sp_normalized = sp_normalized.replace(old_moving.replace("\r\n", "\n"), new_moving.replace("\r\n", "\n"))
sp_normalized = sp_normalized.replace(old_spike.replace("\r\n", "\n"), new_spike.replace("\r\n", "\n"))

with open(sp_path, "w", encoding="utf-8", newline="\r\n") as f:
    f.write(sp_normalized)
print("Patched StageParkourGenerator.cs successfully.")

# 2. Patch WorldThemeApplier.cs
wta_path = r"d:\unity\game-collab\packet-courier\Assets\_Scripts\Level\WorldThemeApplier.cs"
with open(wta_path, "r", encoding="utf-8") as f:
    wta_content = f.read()

old_wta_func = """    private static void ApplyTiledSprite(SpriteRenderer sr, Sprite sprite)
    {
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;

        Vector3 scale = sr.transform.localScale;
        if (Mathf.Abs(scale.x - 1f) > 0.05f || Mathf.Abs(scale.y - 1f) > 0.05f)
        {
            float targetW = Mathf.Abs(scale.x * (sr.size.x > 0 ? sr.size.x : 1f));
            float targetH = Mathf.Abs(scale.y * (sr.size.y > 0 ? sr.size.y : 1f));
            sr.size = new Vector2(targetW, targetH);
            sr.transform.localScale = new Vector3(Mathf.Sign(scale.x), Mathf.Sign(scale.y), 1f);

            var col = sr.GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.size = new Vector2(targetW, targetH);
            }
        }
    }"""

new_wta_func = """    private static void ApplyTiledSprite(SpriteRenderer sr, Sprite sprite)
    {
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.drawMode = SpriteDrawMode.Simple;
    }"""

wta_normalized = wta_content.replace("\r\n", "\n")
wta_normalized = wta_normalized.replace(old_wta_func.replace("\r\n", "\n"), new_wta_func.replace("\r\n", "\n"))

with open(wta_path, "w", encoding="utf-8", newline="\r\n") as f:
    f.write(wta_normalized)
print("Patched WorldThemeApplier.cs successfully.")
