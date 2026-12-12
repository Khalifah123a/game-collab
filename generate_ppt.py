import os
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN
from pptx.enum.shapes import MSO_SHAPE

def create_presentation():
    prs = Presentation()
    prs.slide_width = Inches(13.333)
    prs.slide_height = Inches(7.5)
    blank_layout = prs.slide_layouts[6]

    # Palet Warna Cyberpunk / Network
    C_BG = RGBColor(10, 14, 23)          # Dark Slate Navy
    C_CARD = RGBColor(18, 26, 43)        # Card Surface
    C_CARD_BORDER = RGBColor(35, 55, 85) # Subtle Border
    C_CYAN = RGBColor(0, 240, 255)       # Neon Cyan (Accent 1)
    C_GREEN = RGBColor(0, 255, 128)      # Terminal Emerald (Accent 2)
    C_AMBER = RGBColor(255, 180, 0)      # Signal Amber (Warning / Special)
    C_RED = RGBColor(255, 64, 96)        # Neon Crimson (Threat / Virus)
    C_WHITE = RGBColor(255, 255, 255)    # Text Primary
    C_MUTED = RGBColor(148, 163, 184)    # Text Secondary
    C_LIGHT_CYAN = RGBColor(180, 240, 255)

    FONT_MAIN = "Segoe UI"
    FONT_TITLE = "Segoe UI"

    def add_bg(slide):
        bg = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, prs.slide_width, prs.slide_height)
        bg.fill.solid()
        bg.fill.fore_color.rgb = C_BG
        bg.line.fill.background()
        return bg

    def add_header(slide, tag, title, subtitle=None):
        # Tag pill
        tag_box = slide.shapes.add_textbox(Inches(0.8), Inches(0.45), Inches(11.7), Inches(0.4))
        tf_tag = tag_box.text_frame
        tf_tag.word_wrap = True
        tf_tag.margin_left = tf_tag.margin_right = tf_tag.margin_top = tf_tag.margin_bottom = 0
        p_tag = tf_tag.paragraphs[0]
        p_tag.text = tag.upper()
        p_tag.font.name = FONT_MAIN
        p_tag.font.size = Pt(11)
        p_tag.font.bold = True
        p_tag.font.color.rgb = C_CYAN

        # Title
        title_box = slide.shapes.add_textbox(Inches(0.8), Inches(0.8), Inches(11.7), Inches(0.7))
        tf_title = title_box.text_frame
        tf_title.word_wrap = True
        tf_title.margin_left = tf_title.margin_right = tf_title.margin_top = tf_title.margin_bottom = 0
        p_title = tf_title.paragraphs[0]
        p_title.text = title
        p_title.font.name = FONT_TITLE
        p_title.font.size = Pt(26)
        p_title.font.bold = True
        p_title.font.color.rgb = C_WHITE

        if subtitle:
            p_sub = tf_title.add_paragraph()
            p_sub.text = subtitle
            p_sub.font.name = FONT_MAIN
            p_sub.font.size = Pt(13)
            p_sub.font.color.rgb = C_MUTED
            p_sub.space_before = Pt(4)

    def add_footer(slide, slide_num):
        footer_box = slide.shapes.add_textbox(Inches(0.8), Inches(7.05), Inches(11.733), Inches(0.35))
        tf = footer_box.text_frame
        tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0
        p = tf.paragraphs[0]
        p.text = f"PACKET COURIER  |  Game Innovation & Technology Exhibition 2026"
        p.font.name = FONT_MAIN
        p.font.size = Pt(10)
        p.font.color.rgb = RGBColor(90, 110, 140)

        num_box = slide.shapes.add_textbox(Inches(11.5), Inches(7.05), Inches(1.0), Inches(0.35))
        tf_num = num_box.text_frame
        tf_num.margin_left = tf_num.margin_right = tf_num.margin_top = tf_num.margin_bottom = 0
        p_num = tf_num.paragraphs[0]
        p_num.alignment = PP_ALIGN.RIGHT
        p_num.text = f"{slide_num:02d} / 11"
        p_num.font.name = FONT_MAIN
        p_num.font.size = Pt(10)
        p_num.font.bold = True
        p_num.font.color.rgb = C_CYAN

    def add_card(slide, left, top, width, height, border_color=C_CARD_BORDER, bg_color=C_CARD):
        card = slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, left, top, width, height)
        card.fill.solid()
        card.fill.fore_color.rgb = bg_color
        if border_color:
            card.line.color.rgb = border_color
            card.line.width = Pt(1.5)
        else:
            card.line.fill.background()
        return card

    # ==========================================
    # SLIDE 1: COVER SLIDE
    # ==========================================
    s1 = prs.slides.add_slide(blank_layout)
    add_bg(s1)

    # Accent decorative banner
    banner = s1.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.8), Inches(1.4), Inches(0.12), Inches(4.2))
    banner.fill.solid()
    banner.fill.fore_color.rgb = C_CYAN
    banner.line.fill.background()

    # Title box
    tbox = s1.shapes.add_textbox(Inches(1.2), Inches(1.4), Inches(7.2), Inches(4.2))
    tf1 = tbox.text_frame
    tf1.word_wrap = True
    tf1.margin_left = tf1.margin_right = tf1.margin_top = tf1.margin_bottom = 0

    p = tf1.paragraphs[0]
    p.text = "[ EXHIBITION SHOWCASE 2026 ]"
    p.font.name = FONT_MAIN
    p.font.size = Pt(13)
    p.font.bold = True
    p.font.color.rgb = C_GREEN

    p2 = tf1.add_paragraph()
    p2.text = "PACKET COURIER"
    p2.font.name = FONT_TITLE
    p2.font.size = Pt(46)
    p2.font.bold = True
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(8)

    p3 = tf1.add_paragraph()
    p3.text = "High-Speed Cyberpunk Platformer Berbasis Konsep Nyata Jaringan Komputer"
    p3.font.name = FONT_MAIN
    p3.font.size = Pt(18)
    p3.font.color.rgb = C_LIGHT_CYAN
    p3.space_before = Pt(8)

    p4 = tf1.add_paragraph()
    p4.text = "Selamatkan infrastruktur global sebagai paket data terakhir yang membawa System Recovery Patch. Hadapi malware, tembus firewall, dan taklukkan arsitektur jaringan sebelum TTL habis!"
    p4.font.name = FONT_MAIN
    p4.font.size = Pt(13)
    p4.font.color.rgb = C_MUTED
    p4.space_before = Pt(16)

    # Info pills at bottom of cover
    pill_box = s1.shapes.add_textbox(Inches(1.2), Inches(5.8), Inches(11.0), Inches(0.6))
    tf_pill = pill_box.text_frame
    tf_pill.word_wrap = True
    p_pill = tf_pill.paragraphs[0]
    p_pill.text = "Engine: Unity 2D  •  Platform: PC (Keyboard / Controller)  •  Status: Playable Vertical Slice Demo"
    p_pill.font.name = FONT_MAIN
    p_pill.font.size = Pt(12)
    p_pill.font.bold = True
    p_pill.font.color.rgb = C_CYAN

    # Embed Preview Screenshot on Right Side
    img_path = "D:/unity/game-collab/artifacts/preview-1920.png"
    if os.path.exists(img_path):
        card_img = add_card(s1, Inches(8.5), Inches(1.5), Inches(4.1), Inches(4.0), border_color=C_CYAN)
        pic = s1.shapes.add_picture(img_path, Inches(8.55), Inches(1.55), width=Inches(4.0))

    add_footer(s1, 1)

    # ==========================================
    # SLIDE 2: PREMISE & ELEVATOR PITCH
    # ==========================================
    s2 = prs.slides.add_slide(blank_layout)
    add_bg(s2)
    add_header(s2, "Latar Belakang & Premis", "Bagaimana Jika Jaringan Runtuh, dan Kamu Paket Data Terakhir?", "Eksplorasi cerita yang memadukan ketegangan survival fiksi ilmiah dengan realita arsitektur jaringan.")

    # 3 Cards for Story Elements
    # Card 1: Ancaman Zero-Day
    c1 = add_card(s2, Inches(0.8), Inches(1.8), Inches(3.6), Inches(4.8), border_color=C_RED)
    tb1 = s2.shapes.add_textbox(Inches(1.0), Inches(2.0), Inches(3.2), Inches(4.4))
    tf = tb1.text_frame
    tf.word_wrap = True
    p = tf.paragraphs[0]
    p.text = "🚨 KRISIS GLOBAL"
    p.font.bold = True
    p.font.size = Pt(16)
    p.font.color.rgb = C_RED

    p2 = tf.add_paragraph()
    p2.text = "Serangan Zero-Day Exploit"
    p2.font.bold = True
    p2.font.size = Pt(14)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(8)

    p3 = tf.add_paragraph()
    p3.text = "Wabah malware berskala masif melumpuhkan backbone internet dunia. Router ISP terinfeksi, kabel optik bawah laut kacau, dan server-server utama tumbang satu per satu."
    p3.font.size = Pt(12)
    p3.font.color.rgb = C_MUTED
    p3.space_before = Pt(8)

    # Card 2: Protagonis Packet-01
    c2 = add_card(s2, Inches(4.85), Inches(1.8), Inches(3.6), Inches(4.8), border_color=C_CYAN)
    tb2 = s2.shapes.add_textbox(Inches(5.05), Inches(2.0), Inches(3.2), Inches(4.4))
    tf = tb2.text_frame
    tf.word_wrap = True
    p = tf.paragraphs[0]
    p.text = "📦 PERAN PEMAIN"
    p.font.bold = True
    p.font.size = Pt(16)
    p.font.color.rgb = C_CYAN

    p2 = tf.add_paragraph()
    p2.text = "Packet-01 (Recovery Payload)"
    p2.font.bold = True
    p2.font.size = Pt(14)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(8)

    p3 = tf.add_paragraph()
    p3.text = "Bukan pahlawan super, melainkan 'surat data terakhir' yang memuat kode pemulihan sistem (System Recovery Patch). Pemain harus menjaga integritas paket dan melintasi rintangan berbahaya."
    p3.font.size = Pt(12)
    p3.font.color.rgb = C_MUTED
    p3.space_before = Pt(8)

    # Card 3: Misi Menembus Lapisan Jaringan
    c3 = add_card(s2, Inches(8.9), Inches(1.8), Inches(3.6), Inches(4.8), border_color=C_GREEN)
    tb3 = s2.shapes.add_textbox(Inches(9.1), Inches(2.0), Inches(3.2), Inches(4.4))
    tf = tb3.text_frame
    tf.word_wrap = True
    p = tf.paragraphs[0]
    p.text = "⚡ TUJUAN AKHIR"
    p.font.bold = True
    p.font.size = Pt(16)
    p.font.color.rgb = C_GREEN

    p2 = tf.add_paragraph()
    p2.text = "Antarkan Patch ke Core Server"
    p2.font.bold = True
    p2.font.size = Pt(14)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(8)

    p3 = tf.add_paragraph()
    p3.text = "Mulai dari Localhost (PC lokal), menembus LAN, kabel bawah laut, satelit relai, hingga Great Firewall dan Server Pusat sebelum Time-To-Live (TTL) habis."
    p3.font.size = Pt(12)
    p3.font.color.rgb = C_MUTED
    p3.space_before = Pt(8)

    add_footer(s2, 2)

    # ==========================================
    # SLIDE 3: CORE GAMEPLAY LOOP
    # ==========================================
    s3 = prs.slides.add_slide(blank_layout)
    add_bg(s3)
    add_header(s3, "Siklus Permainan", "Core Gameplay Loop: High-Speed Precision & Tactical Decisions", "Pengalaman bermain yang memicu flow state melalui siklus aksi cepat dan pemikiran taktis.")

    steps = [
        ("01. INJEKSI & TRAVERSAL", "Mulai level dengan TTL penuh. Lari, sprint, double-jump, dan 8-directional dash melewati rute vertikal & gap presisi.", C_CYAN),
        ("02. ENCRYPTION MORPH", "Toggle instan antara mode Plaintext (kecepatan tinggi) dan Encrypted (kebal scanner/gate) sesuai situasi.", C_GREEN),
        ("03. NETWORK PUZZLE & COMBAT", "Cocokkan Port (80/22/443), kalahkan malware dengan directional melee, dan aktivasi TCP Handshake.", C_AMBER),
        ("04. REACH GOAL & UPGRADE", "Serahkan paket di Server B, amankan checkpoint, ambil Data Bits, dan perkuat kemampuan di Hub.", C_CYAN)
    ]

    card_w = Inches(2.7)
    card_gap = Inches(0.28)
    for i, (stitle, sdesc, scolor) in enumerate(steps):
        cx = Inches(0.8) + i * (card_w + card_gap)
        cy = Inches(1.8)
        card = add_card(s3, cx, cy, card_w, Inches(4.8), border_color=scolor)
        
        tbox = s3.shapes.add_textbox(cx + Inches(0.15), cy + Inches(0.2), card_w - Inches(0.3), Inches(4.4))
        tf = tbox.text_frame
        tf.word_wrap = True
        
        p = tf.paragraphs[0]
        p.text = stitle
        p.font.bold = True
        p.font.size = Pt(13)
        p.font.color.rgb = scolor

        p2 = tf.add_paragraph()
        p2.text = sdesc
        p2.font.size = Pt(12)
        p2.font.color.rgb = C_MUTED
        p2.space_before = Pt(10)

    add_footer(s3, 3)

    # ==========================================
    # SLIDE 4: UNIQUE SELLING POINTS (USP)
    # ==========================================
    s4 = prs.slides.add_slide(blank_layout)
    add_bg(s4)
    add_header(s4, "Nilai Keunggulan", "Unique Selling Points: Mengapa Packet Courier Menonjol?", "Empat pilar pembeda utama yang menjadikan game ini unik di pasar indie platformer.")

    usps = [
        ("TTL = NYAWA PEMAIN", "Time-To-Live bukan sekadar timer; ia adalah HP pemain. Waktu yang terus berjalan menuntut pergerakan gesit dan tanpa jeda, menciptakan sensasi adrenalin konstan.", C_CYAN),
        ("DUAL-STATE MORPHING", "Satu tombol untuk beralih wujud secara instan: Mode Plaintext (super cepat, lincah, tapi rentan) vs Mode Encrypted (berperisai tebal, stabil, tapi lebih berat).", C_GREEN),
        ("NETWORKING LITERACY", "Konsep asli jaringan komputer (TCP 3-Way Handshake, Port 80/22/443, Firewall, Packet Loss) diintegrasikan langsung sebagai puzzle mekanik tanpa terasa menggurui.", C_AMBER),
        ("RESPONSIVE MELEE COMBAT", "Dilengkapi directional melee attack, knockback terukur, wall-slide, double-jump, coyote time, dan jump buffering untuk kontrol yang luar biasa snappy.", C_RED)
    ]

    for i, (utitle, udesc, ucolor) in enumerate(usps):
        row = i // 2
        col = i % 2
        cx = Inches(0.8) + col * Inches(5.95)
        cy = Inches(1.8) + row * Inches(2.45)
        
        card = add_card(s4, cx, cy, Inches(5.75), Inches(2.25), border_color=ucolor)
        tbox = s4.shapes.add_textbox(cx + Inches(0.25), cy + Inches(0.2), Inches(5.25), Inches(1.85))
        tf = tbox.text_frame
        tf.word_wrap = True
        
        p = tf.paragraphs[0]
        p.text = utitle
        p.font.bold = True
        p.font.size = Pt(15)
        p.font.color.rgb = ucolor

        p2 = tf.add_paragraph()
        p2.text = udesc
        p2.font.size = Pt(12)
        p2.font.color.rgb = C_MUTED
        p2.space_before = Pt(6)

    add_footer(s4, 4)

    # ==========================================
    # SLIDE 5: MEKANIK DETAIL - PLAINTEXT VS ENCRYPTED
    # ==========================================
    s5 = prs.slides.add_slide(blank_layout)
    add_bg(s5)
    add_header(s5, "Dinamika Wujud", "Plaintext Mode vs. Encrypted Mode: Paradoks Kecepatan & Ketahanan", "Pemain harus terus memutuskan secara dinamis kapan harus melaju cepat dan kapan harus bertahan.")

    # Left Card: Plaintext
    c_p = add_card(s5, Inches(0.8), Inches(1.8), Inches(5.75), Inches(4.8), border_color=C_CYAN)
    tb_p = s5.shapes.add_textbox(Inches(1.1), Inches(2.0), Inches(5.15), Inches(4.4))
    tf_p = tb_p.text_frame
    tf_p.word_wrap = True

    p = tf_p.paragraphs[0]
    p.text = "⚡ MODE PLAINTEXT (KECEPATAN MURNI)"
    p.font.bold = True
    p.font.size = Pt(16)
    p.font.color.rgb = C_CYAN

    items_p = [
        "Kecepatan Gerak Tinggi: Bergerak 40% lebih cepat untuk menghemat TTL.",
        "Jangkauan Dash Maksimal: Dash horizontal mencapai 7 unit panjang.",
        "Konsumsi Stamina Efisien: Sprint dan aksi manuver lebih ringan.",
        "Akses Port Terbuka: Otomatis diizinkan melewati Port 80 (HTTP).",
        "Kelemahan Kritis: Sangat rentan! Terkena damage penuh dan hancur seketika jika terpapar Deep Packet Inspection (DPI laser)."
    ]
    for it in items_p:
        p_it = tf_p.add_paragraph()
        p_it.text = f"•  {it}"
        p_it.font.size = Pt(12)
        p_it.font.color.rgb = C_WHITE
        p_it.space_before = Pt(8)

    # Right Card: Encrypted
    c_e = add_card(s5, Inches(6.8), Inches(1.8), Inches(5.75), Inches(4.8), border_color=C_GREEN)
    tb_e = s5.shapes.add_textbox(Inches(7.1), Inches(2.0), Inches(5.15), Inches(4.4))
    tf_e = tb_e.text_frame
    tf_e.word_wrap = True

    p = tf_e.paragraphs[0]
    p.text = "🛡️ MODE ENCRYPTED (PERISAI KRIPTOGRAFI)"
    p.font.bold = True
    p.font.size = Pt(16)
    p.font.color.rgb = C_GREEN

    items_e = [
        "Perisai Data: Menyerap serangan malware dan mengurangi dampak hazard.",
        "Bypass Firewall Terenkripsi: Menembus Port 22 (SSH) dan Port 443 (HTTPS).",
        "Resistensi Scanner: Mengaburkan header paket dari deteksi sensor otomatis.",
        "Inersia Tambahan: Bobot enkripsi membuat gerakan lebih stabil di medan berangin.",
        "Trade-Off Taktis: Kecepatan lari berkurang (-25%), jarak dash menyusut (5 unit), dan pemulihan stamina lebih lambat."
    ]
    for it in items_e:
        p_it = tf_e.add_paragraph()
        p_it.text = f"•  {it}"
        p_it.font.size = Pt(12)
        p_it.font.color.rgb = C_WHITE
        p_it.space_before = Pt(8)

    add_footer(s5, 5)

    # ==========================================
    # SLIDE 6: WORLD PROGRESSION & LEVEL DESIGN
    # ==========================================
    s6 = prs.slides.add_slide(blank_layout)
    add_bg(s6)
    add_header(s6, "Perjalanan Pemain", "Level Design: 7 Lapisan Arsitektur Jaringan Global", "Setiap world menghadirkan bioma visual unik, rintangan bertema, dan mekanik jaringan baru.")

    worlds = [
        ("W1: LOCALHOST", "Desktop PC, Recycle Bin, File Explorer. Pengenalan gerak presisi & sprint timing.", C_CYAN),
        ("W2: LAN PARTY", "Router kantor & switch ethernet. Pengenalan Encrypted Mode & Boss The Censor.", C_GREEN),
        ("W3: FIBER DEEP", "Kabel serat optik bawah laut. Arus data deras & checkpoint TCP 3-Way Handshake.", C_CYAN),
        ("W4: SATELLITE RELAY", "Relai orbit satelit. Gravitasi rendah, prediksi packet loss, Boss Solaris.", C_AMBER),
        ("W5: GREAT FIREWALL", "Tembok sensor skala negara. Inspeksi DPI beam & puzzle port forwarding kompleks.", C_RED),
        ("W6: DARK WEB", "Jaringan anonim TOR. Distorsi glitch, jalur kamuflase, & Boss Phantom.", C_MUTED),
        ("W7: SERVER CORE", "Jantung server blade putih bersih. Boss rush pamungkas melawan Sundown Virus.", C_WHITE)
    ]

    card_w = Inches(1.58)
    card_gap = Inches(0.12)
    for i, (wtitle, wdesc, wcolor) in enumerate(worlds):
        cx = Inches(0.8) + i * (card_w + card_gap)
        cy = Inches(1.8)
        card = add_card(s6, cx, cy, card_w, Inches(4.8), border_color=wcolor)
        
        tbox = s6.shapes.add_textbox(cx + Inches(0.08), cy + Inches(0.15), card_w - Inches(0.16), Inches(4.5))
        tf = tbox.text_frame
        tf.word_wrap = True
        
        p = tf.paragraphs[0]
        p.text = wtitle
        p.font.bold = True
        p.font.size = Pt(11)
        p.font.color.rgb = wcolor

        p2 = tf.add_paragraph()
        p2.text = wdesc
        p2.font.size = Pt(10)
        p2.font.color.rgb = C_MUTED
        p2.space_before = Pt(8)

    add_footer(s6, 6)

    # ==========================================
    # SLIDE 7: ENEMIES & HAZARDS DESIGN
    # ==========================================
    s7 = prs.slides.add_slide(blank_layout)
    add_bg(s7)
    add_header(s7, "Ancaman Cyber", "Malware, Firewall, & Bahaya Lingkungan Jaringan", "Beragam tipe musuh dan rintangan yang menuntut kombinasi refleks dan strategi.")

    threats = [
        ("CURSOR & DATA MINION", "Unit patroli cepat yang mengejar paket data saat berada dalam line-of-sight. Menuntut timing serangan melee atau penghindaran vertikal.", C_CYAN),
        ("FIREWALL TURRET & DPI LASER", "Sensor pertahanan otomatis yang menembakkan laser terarah. Mengharuskan pemain bersembunyi atau beralih ke Mode Encrypted.", C_RED),
        ("PROCESS ZOMBIE & SPIKES", "File korup yang memblokir koridor sempit. Bertindak sebagai rintangan statis yang membatasi pendaratan dash pemain.", C_AMBER),
        ("FAN VORTEX & PACKET LOSS", "Turbulensi pendingin server dan celah data yang mendorong atau menyerap pemain, menguji kendali momentum di udara.", C_GREEN)
    ]

    for i, (ttitle, tdesc, tcolor) in enumerate(threats):
        row = i // 2
        col = i % 2
        cx = Inches(0.8) + col * Inches(5.95)
        cy = Inches(1.8) + row * Inches(2.45)
        
        card = add_card(s7, cx, cy, Inches(5.75), Inches(2.25), border_color=tcolor)
        tbox = s7.shapes.add_textbox(cx + Inches(0.25), cy + Inches(0.2), Inches(5.25), Inches(1.85))
        tf = tbox.text_frame
        tf.word_wrap = True
        
        p = tf.paragraphs[0]
        p.text = ttitle
        p.font.bold = True
        p.font.size = Pt(14)
        p.font.color.rgb = tcolor

        p2 = tf.add_paragraph()
        p2.text = tdesc
        p2.font.size = Pt(12)
        p2.font.color.rgb = C_MUTED
        p2.space_before = Pt(6)

    add_footer(s7, 7)

    # ==========================================
    # SLIDE 8: SCREENSHOTS & GAMEPLAY SHOWCASE
    # ==========================================
    s8 = prs.slides.add_slide(blank_layout)
    add_bg(s8)
    add_header(s8, "Tampilan Langsung", "Visual & Gameplay Showcase: Dunia Cyberpunk Pixel-Art", "Kombinasi estetika neon retro dengan antarmuka HUD bergaya terminal teknis.")

    # Show 2 screenshots side by side
    img1 = "D:/unity/game-collab/artifacts/preview-1920.png"
    img2 = "D:/unity/game-collab/artifacts/floating-platforms-2560.png"

    if os.path.exists(img1):
        add_card(s8, Inches(0.8), Inches(1.8), Inches(5.75), Inches(3.6), border_color=C_CYAN)
        s8.shapes.add_picture(img1, Inches(0.85), Inches(1.85), width=Inches(5.65))
        
        caption_box1 = s8.shapes.add_textbox(Inches(0.8), Inches(5.55), Inches(5.75), Inches(1.2))
        tf_c1 = caption_box1.text_frame
        tf_c1.word_wrap = True
        p = tf_c1.paragraphs[0]
        p.text = "Aksi Melee & Encounter Musuh"
        p.font.bold = True
        p.font.size = Pt(13)
        p.font.color.rgb = C_CYAN
        p2 = tf_c1.add_paragraph()
        p2.text = "Pertarungan jarak dekat dengan tebasan terarah, indikator status TTL, stamina bar, serta responsivitas kontrol yang terkalibrasi."
        p2.font.size = Pt(11)
        p2.font.color.rgb = C_MUTED

    if os.path.exists(img2):
        add_card(s8, Inches(6.8), Inches(1.8), Inches(5.75), Inches(3.6), border_color=C_GREEN)
        s8.shapes.add_picture(img2, Inches(6.85), Inches(1.85), width=Inches(5.65))

        caption_box2 = s8.shapes.add_textbox(Inches(6.8), Inches(5.55), Inches(5.75), Inches(1.2))
        tf_c2 = caption_box2.text_frame
        tf_c2.word_wrap = True
        p = tf_c2.paragraphs[0]
        p.text = "Platforming Vertikal & Floating Terraces"
        p.font.bold = True
        p.font.size = Pt(13)
        p.font.color.rgb = C_GREEN
        p2 = tf_c2.add_paragraph()
        p2.text = "Eksplorasi platform bergerak, rute tersembunyi berisikan Data Bits, dan sistem checkpoint pemulihan progres yang adil."
        p2.font.size = Pt(11)
        p2.font.color.rgb = C_MUTED

    add_footer(s8, 8)

    # ==========================================
    # SLIDE 9: TECHNICAL ARCHITECTURE & TOOLING
    # ==========================================
    s9 = prs.slides.add_slide(blank_layout)
    add_bg(s9)
    add_header(s9, "Arsitektur Teknis", "Teknologi & Workflow Pengembangan Proyek", "Fondasi rekayasa perangkat lunak yang kokoh di balik gameplay yang responsif.")

    techs = [
        ("ENGINE & RUNTIME", "Unity 2022.3 LTS (C#). Penggunaan Rigidbody2D dengan continuous collision dan mode interpolasi untuk pergerakan mulus tanpa jitter.", C_CYAN),
        ("MODULAR LEVEL GENERATOR", "Sistem pembangkit scene berbasis skrip dan matriks layout teks. Memungkinkan prototyping level cepat dan iterasi balancing yang konsisten.", C_GREEN),
        ("PRECISION INPUT SYSTEM", "Dukungan Dual Input (Keyboard & Gamepad). Dilengkapi Input Buffer (0.1s) dan Coyote Time untuk meminimalisir input drop.", C_AMBER),
        ("AUTOMATED QA TEST SUITE", "Suite verifikasi otomatis (CombatSmoke, TraversalSmoke, ProgressionSmoke) untuk memastikan 17 segmen level lulus uji traversabilitas.", C_WHITE)
    ]

    for i, (ttitle, tdesc, tcolor) in enumerate(techs):
        row = i // 2
        col = i % 2
        cx = Inches(0.8) + col * Inches(5.95)
        cy = Inches(1.8) + row * Inches(2.45)
        
        card = add_card(s9, cx, cy, Inches(5.75), Inches(2.25), border_color=tcolor)
        tbox = s9.shapes.add_textbox(cx + Inches(0.25), cy + Inches(0.2), Inches(5.25), Inches(1.85))
        tf = tbox.text_frame
        tf.word_wrap = True
        
        p = tf.paragraphs[0]
        p.text = ttitle
        p.font.bold = True
        p.font.size = Pt(14)
        p.font.color.rgb = tcolor

        p2 = tf.add_paragraph()
        p2.text = tdesc
        p2.font.size = Pt(12)
        p2.font.color.rgb = C_MUTED
        p2.space_before = Pt(6)

    add_footer(s9, 9)

    # ==========================================
    # SLIDE 10: PROJECT STATUS & PLAYABLE DEMO
    # ==========================================
    s10 = prs.slides.add_slide(blank_layout)
    add_bg(s10)
    add_header(s10, "Status & Kesiapan Proyek", "Vertical Slice Playable Demo: Siap Dicoba di Booth!", "Progres pengembangan saat ini dan peta jalan menuju rilis komersial.")

    # Left: What is Playable NOW
    c_now = add_card(s10, Inches(0.8), Inches(1.8), Inches(5.75), Inches(4.8), border_color=C_GREEN)
    tb_now = s10.shapes.add_textbox(Inches(1.1), Inches(2.0), Inches(5.15), Inches(4.4))
    tf_now = tb_now.text_frame
    tf_now.word_wrap = True

    p = tf_now.paragraphs[0]
    p.text = "🎮 TERSEDIA DI PAMERAN HARI INI"
    p.font.bold = True
    p.font.size = Pt(15)
    p.font.color.rgb = C_GREEN

    now_items = [
        "Playable Campaign World 1-4: 17 segmen level utuh dengan kurva tantangan bertahap.",
        "Sistem Kontrol Lengkap: Lari, sprint, double jump, walljump, dan dash 8 arah.",
        "Sistem Tempur Terarah: Directional melee swing dengan deteksi hit & stagger musuh.",
        "Mekanik Enkripsi & Port: Uji coba transisi mode dan pembukaan gerbang firewall.",
        "HUD & Telemetri Real-Time: Visualisasi TTL bar, stamina, dash cooldown, dan Data Bits."
    ]
    for it in now_items:
        p_it = tf_now.add_paragraph()
        p_it.text = f"✔  {it}"
        p_it.font.size = Pt(12)
        p_it.font.color.rgb = C_WHITE
        p_it.space_before = Pt(8)

    # Right: Roadmap
    c_rd = add_card(s10, Inches(6.8), Inches(1.8), Inches(5.75), Inches(4.8), border_color=C_CYAN)
    tb_rd = s10.shapes.add_textbox(Inches(7.1), Inches(2.0), Inches(5.15), Inches(4.4))
    tf_rd = tb_rd.text_frame
    tf_rd.word_wrap = True

    p = tf_rd.paragraphs[0]
    p.text = "🚀 PETA JALAN PENGEMBANGAN (ROADMAP)"
    p.font.bold = True
    p.font.size = Pt(15)
    p.font.color.rgb = C_CYAN

    rd_items = [
        "Boss Encounters Mandiri: Penyelesaian mekanik The Censor, Solaris, dan Sundown.",
        "Audio & OST Cyber-Synth: Soundtrack orisinal bertempo tinggi dan SFX terpoles.",
        "Steam & Itch.io Release: Rilis versi demo publik dan integrasi leaderboard speedrun.",
        "Dukungan Aksesibilitas: Custom keybinding, mode high-contrast, dan difficulty assist."
    ]
    for it in rd_items:
        p_it = tf_rd.add_paragraph()
        p_it.text = f"➔  {it}"
        p_it.font.size = Pt(12)
        p_it.font.color.rgb = C_WHITE
        p_it.space_before = Pt(10)

    add_footer(s10, 10)

    # ==========================================
    # SLIDE 11: CALL TO ACTION / BOOTH INVITATION
    # ==========================================
    s11 = prs.slides.add_slide(blank_layout)
    add_bg(s11)

    c_cta = add_card(s11, Inches(1.5), Inches(1.2), Inches(10.333), Inches(5.2), border_color=C_CYAN)
    tb_cta = s11.shapes.add_textbox(Inches(1.8), Inches(1.5), Inches(9.733), Inches(4.6))
    tf_cta = tb_cta.text_frame
    tf_cta.word_wrap = True

    p = tf_cta.paragraphs[0]
    p.alignment = PP_ALIGN.CENTER
    p.text = "COBA LANGSUNG DI BOOTH KAMI!"
    p.font.name = FONT_TITLE
    p.font.size = Pt(36)
    p.font.bold = True
    p.font.color.rgb = C_CYAN

    p2 = tf_cta.add_paragraph()
    p2.alignment = PP_ALIGN.CENTER
    p2.text = "Rasakan Langsung Sensasi Flow-State dan Kecepatan Packet-01"
    p2.font.size = Pt(18)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(8)

    p3 = tf_cta.add_paragraph()
    p3.alignment = PP_ALIGN.CENTER
    p3.text = "Tantang dirimu dalam Speedrun Challenge: Jadilah pengantar paket tercepat dan catatkan namamu di Leaderboard Pameran!"
    p3.font.size = Pt(13)
    p3.font.color.rgb = C_LIGHT_CYAN
    p3.space_before = Pt(16)

    # Contact & Details
    p4 = tf_cta.add_paragraph()
    p4.alignment = PP_ALIGN.CENTER
    p4.text = "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
    p4.font.size = Pt(11)
    p4.font.color.rgb = C_CARD_BORDER
    p4.space_before = Pt(18)

    p5 = tf_cta.add_paragraph()
    p5.alignment = PP_ALIGN.CENTER
    p5.text = "🎮 Game: Packet Courier  |  🛠️ Engine: Unity 2D  |  📍 Booth: Game Collab Showcase"
    p5.font.size = Pt(13)
    p5.font.bold = True
    p5.font.color.rgb = C_GREEN
    p5.space_before = Pt(10)

    p6 = tf_cta.add_paragraph()
    p6.alignment = PP_ALIGN.CENTER
    p6.text = "Terima kasih atas perhatian Anda. Kami siap menjawab pertanyaan dan menerima masukan!"
    p6.font.size = Pt(12)
    p6.font.color.rgb = C_MUTED
    p6.space_before = Pt(10)

    add_footer(s11, 11)

    output_path = "D:/unity/game-collab/Packet_Courier_Presentasi_Pameran.pptx"
    prs.save(output_path)
    print(f"Presentation saved successfully to {output_path}")

if __name__ == "__main__":
    create_presentation()
