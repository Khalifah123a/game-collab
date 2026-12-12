import os
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN
from pptx.enum.shapes import MSO_SHAPE

def create_smp_presentation():
    prs = Presentation()
    prs.slide_width = Inches(13.333)
    prs.slide_height = Inches(7.5)
    blank_layout = prs.slide_layouts[6]

    # Palet Warna Energik Gamer / Neon Pop Cyber
    C_BG = RGBColor(13, 17, 28)           # Dark Gamer Slate
    C_CARD = RGBColor(22, 30, 48)         # Card Surface
    C_CARD_BORDER = RGBColor(40, 60, 95)  # Border
    C_CYAN = RGBColor(0, 240, 255)        # Neon Cyan
    C_GREEN = RGBColor(0, 255, 128)       # Neon Lime Green
    C_AMBER = RGBColor(255, 185, 0)       # Bright Gold/Amber
    C_RED = RGBColor(255, 75, 105)        # Neon Coral/Red
    C_PURPLE = RGBColor(185, 95, 255)     # Neon Violet / Gamer
    C_WHITE = RGBColor(255, 255, 255)     # Text Primary
    C_MUTED = RGBColor(165, 185, 210)     # Text Secondary

    FONT_TITLE = "Segoe UI"
    FONT_BODY = "Segoe UI"

    def add_bg(slide):
        bg = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, prs.slide_width, prs.slide_height)
        bg.fill.solid()
        bg.fill.fore_color.rgb = C_BG
        bg.line.fill.background()
        return bg

    def add_header(slide, badge_text, title_text, subtitle_text=None, badge_color=C_CYAN):
        # Badge Pill
        tag_box = slide.shapes.add_textbox(Inches(0.8), Inches(0.4), Inches(11.7), Inches(0.4))
        tf_tag = tag_box.text_frame
        tf_tag.word_wrap = True
        tf_tag.margin_left = tf_tag.margin_right = tf_tag.margin_top = tf_tag.margin_bottom = 0
        p_tag = tf_tag.paragraphs[0]
        p_tag.text = badge_text.upper()
        p_tag.font.name = FONT_TITLE
        p_tag.font.size = Pt(12)
        p_tag.font.bold = True
        p_tag.font.color.rgb = badge_color

        # Title
        title_box = slide.shapes.add_textbox(Inches(0.8), Inches(0.8), Inches(11.7), Inches(0.85))
        tf_title = title_box.text_frame
        tf_title.word_wrap = True
        tf_title.margin_left = tf_title.margin_right = tf_title.margin_top = tf_title.margin_bottom = 0
        p_title = tf_title.paragraphs[0]
        p_title.text = title_text
        p_title.font.name = FONT_TITLE
        p_title.font.size = Pt(28)
        p_title.font.bold = True
        p_title.font.color.rgb = C_WHITE

        if subtitle_text:
            p_sub = tf_title.add_paragraph()
            p_sub.text = subtitle_text
            p_sub.font.name = FONT_BODY
            p_sub.font.size = Pt(14)
            p_sub.font.color.rgb = C_MUTED
            p_sub.space_before = Pt(4)

    def add_footer(slide, slide_num):
        footer_box = slide.shapes.add_textbox(Inches(0.8), Inches(7.05), Inches(11.733), Inches(0.35))
        tf = footer_box.text_frame
        tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0
        p = tf.paragraphs[0]
        p.text = "🎮 PACKET COURIER • Presentasi Game Kreatif untuk Siswa SMP Negeri"
        p.font.name = FONT_BODY
        p.font.size = Pt(11)
        p.font.color.rgb = RGBColor(100, 125, 160)

        num_box = slide.shapes.add_textbox(Inches(11.5), Inches(7.05), Inches(1.0), Inches(0.35))
        tf_num = num_box.text_frame
        tf_num.margin_left = tf_num.margin_right = tf_num.margin_top = tf_num.margin_bottom = 0
        p_num = tf_num.paragraphs[0]
        p_num.alignment = PP_ALIGN.RIGHT
        p_num.text = f"{slide_num:02d} / 11"
        p_num.font.name = FONT_TITLE
        p_num.font.size = Pt(11)
        p_num.font.bold = True
        p_num.font.color.rgb = C_CYAN

    def add_card(slide, left, top, width, height, border_color=C_CARD_BORDER, bg_color=C_CARD):
        card = slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, left, top, width, height)
        card.fill.solid()
        card.fill.fore_color.rgb = bg_color
        if border_color:
            card.line.color.rgb = border_color
            card.line.width = Pt(2.0)
        else:
            card.line.fill.background()
        return card

    # ==========================================
    # SLIDE 1: COVER
    # ==========================================
    s1 = prs.slides.add_slide(blank_layout)
    add_bg(s1)

    # Accent bar
    bar = s1.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.8), Inches(1.3), Inches(0.15), Inches(4.5))
    bar.fill.solid()
    bar.fill.fore_color.rgb = C_CYAN
    bar.line.fill.background()

    tbox1 = s1.shapes.add_textbox(Inches(1.2), Inches(1.3), Inches(7.2), Inches(4.5))
    tf1 = tbox1.text_frame
    tf1.word_wrap = True
    tf1.margin_left = tf1.margin_right = tf1.margin_top = tf1.margin_bottom = 0

    p = tf1.paragraphs[0]
    p.text = "🚀 PRESENTASI SERU KARYA GAME INDIE"
    p.font.bold = True
    p.font.size = Pt(14)
    p.font.color.rgb = C_GREEN

    p2 = tf1.add_paragraph()
    p2.text = "PACKET COURIER"
    p2.font.bold = True
    p2.font.size = Pt(48)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(8)

    p3 = tf1.add_paragraph()
    p3.text = "Misi Penyelamatan Internet Dunia dalam Game 2D Cyberpunk!"
    p3.font.size = Pt(20)
    p3.font.bold = True
    p3.font.color.rgb = C_CYAN
    p3.space_before = Pt(8)

    p4 = tf1.add_paragraph()
    p4.text = "Bayangkan jika kamu jadi 'Paket Data' terakhir yang harus lari secepat kilat menembus kabel internet, tebas monster virus, dan selamatkan server dunia sebelum internet mati total!"
    p4.font.size = Pt(14)
    p4.font.color.rgb = C_MUTED
    p4.space_before = Pt(16)

    # Chips
    p5 = tf1.add_paragraph()
    p5.text = "🎮 Game 2D Aksi Cepat  •  💻 Dibuat Pakai Unity & C#  •  🔥 Siap Dimainkan!"
    p5.font.bold = True
    p5.font.size = Pt(13)
    p5.font.color.rgb = C_AMBER
    p5.space_before = Pt(20)

    # Image
    img1 = "D:/unity/game-collab/artifacts/preview-1920.png"
    if os.path.exists(img1):
        add_card(s1, Inches(8.6), Inches(1.3), Inches(4.0), Inches(4.5), border_color=C_CYAN)
        s1.shapes.add_picture(img1, Inches(8.65), Inches(1.35), width=Inches(3.9))

    add_footer(s1, 1)

    # ==========================================
    # SLIDE 2: PERTANYAAN PEMBUKA & PREMIS
    # ==========================================
    s2 = prs.slides.add_slide(blank_layout)
    add_bg(s2)
    add_header(s2, "🤔 BAYANGKAN INI...", "Gimana Jadinya Kalau INTERNET DUNIA Tiba-tiba MATI TOTAL?", "Bayangkan saat kamu mau nonton YouTube, scroll TikTok, atau push rank game online... tiba-tiba layar 'No Connection'!", C_RED)

    cards_s2 = [
        ("😱 MALAPETAKA DIGITAL", "Monster Virus 'PHANTOM' Menyerang!", "Virus jahat merusak kabel internet bawah laut dan router Wi-Fi. Semua game online, video streaming, dan medsos mati total! Dunia jadi gelap tanpa internet.", C_RED),
        ("📦 HARAPAN TERAKHIR", "Kamu Adalah Si Kurir Paket!", "Di dalam komputer, ada satu paket data ajaib bernama Packet-01. Paket ini membawa 'Obat Penyelamat' (Patch) yang harus diantarkan ke Server Pusat.", C_CYAN),
        ("⏱️ BERPACU DENGAN WAKTU", "Lari Sebelum Kabel Putus!", "Kamu gak punya banyak waktu! Waktu hidup paket ini terus berkurang tiap detik. Kalau terlambat, internet dunia bakal musnah selamanya!", C_AMBER)
    ]

    for i, (tag, title, desc, col) in enumerate(cards_s2):
        cx = Inches(0.8) + i * Inches(3.95)
        cy = Inches(2.0)
        card = add_card(s2, cx, cy, Inches(3.75), Inches(4.6), border_color=col)
        tb = s2.shapes.add_textbox(cx + Inches(0.25), cy + Inches(0.25), Inches(3.25), Inches(4.1))
        tf = tb.text_frame
        tf.word_wrap = True
        
        p = tf.paragraphs[0]
        p.text = tag
        p.font.bold = True
        p.font.size = Pt(13)
        p.font.color.rgb = col

        p2 = tf.add_paragraph()
        p2.text = title
        p2.font.bold = True
        p2.font.size = Pt(16)
        p2.font.color.rgb = C_WHITE
        p2.space_before = Pt(8)

        p3 = tf.add_paragraph()
        p3.text = desc
        p3.font.size = Pt(13)
        p3.font.color.rgb = C_MUTED
        p3.space_before = Pt(12)

    add_footer(s2, 2)

    # ==========================================
    # SLIDE 3: PENJELASAN SEDERHANA PAKET DATA
    # ==========================================
    s3 = prs.slides.add_slide(blank_layout)
    add_bg(s3)
    add_header(s3, "💡 ILMU GAMPANG", "Apa Sih Sebenarnya 'Paket Data' Itu? (Gak Seseram Namanya!)", "Biar paham gamenya, yuk bayangkan internet seperti kantor pos raksasa!", C_GREEN)

    cards_s3 = [
        ("📱 KETIKA KAMU CHAT WA", "Pesanmu Dipotong Jadi Paket Kecil", "Saat kamu kirim chat 'Halo' atau stiker lucu, internet memotong gambarmu jadi kotak-kotak paket kecil bernama DATA PACKET.", C_CYAN),
        ("🚚 JALAN RAYA INTERNET", "Kabel & Wi-Fi Itu Jalannya!", "Kabel serat optik dan sinyal Wi-Fi itu jalan rayanya. Paket data melesat secepat cahaya buat nyampe ke HP temenmu.", C_GREEN),
        ("🏃 DI GAME INI...", "Kamu Sendiri yang Jadi Kurir!", "Kamu mengendalikan si kurir paket ini secara langsung! Kamu harus lompat platform, parkour dinding, dan ngebut sampai garis finish!", C_AMBER)
    ]

    for i, (tag, title, desc, col) in enumerate(cards_s3):
        cx = Inches(0.8) + i * Inches(3.95)
        cy = Inches(2.0)
        card = add_card(s3, cx, cy, Inches(3.75), Inches(4.6), border_color=col)
        tb = s3.shapes.add_textbox(cx + Inches(0.25), cy + Inches(0.25), Inches(3.25), Inches(4.1))
        tf = tb.text_frame
        tf.word_wrap = True
        
        p = tf.paragraphs[0]
        p.text = tag
        p.font.bold = True
        p.font.size = Pt(13)
        p.font.color.rgb = col

        p2 = tf.add_paragraph()
        p2.text = title
        p2.font.bold = True
        p2.font.size = Pt(16)
        p2.font.color.rgb = C_WHITE
        p2.space_before = Pt(8)

        p3 = tf.add_paragraph()
        p3.text = desc
        p3.font.size = Pt(13)
        p3.font.color.rgb = C_MUTED
        p3.space_before = Pt(12)

    add_footer(s3, 3)

    # ==========================================
    # SLIDE 4: ATURAN UNIK: WAKTU = NYAWA
    # ==========================================
    s4 = prs.slides.add_slide(blank_layout)
    add_bg(s4)
    add_header(s4, "⚡ ATURAN PALING SERU", "Di Game Ini, BATERAI WAKTU Adalah NYAWAMU! (Sistem TTL)", "Gak ada darah pasif! Detik yang terus berdetak adalah batas hidupmu.", C_AMBER)

    c_left = add_card(s4, Inches(0.8), Inches(2.0), Inches(5.75), Inches(4.6), border_color=C_AMBER)
    tb_l = s4.shapes.add_textbox(Inches(1.1), Inches(2.2), Inches(5.15), Inches(4.2))
    tf_l = tb_l.text_frame
    tf_l.word_wrap = True
    
    p = tf_l.paragraphs[0]
    p.text = "⏱️ APA ITU TTL (TIME-TO-LIVE)?"
    p.font.bold = True
    p.font.size = Pt(17)
    p.font.color.rgb = C_AMBER

    items_ttl = [
        "Di dunia IT sungguhan, semua paket data punya batas waktu hidup biar gak nyasar selamanya di kabel.",
        "Di game ini, waktu TTL itu jadi DARAH (HP) kamu! Tiap 1 detik, energimu berkurang 1 poin.",
        "Gak bisa diem bengong! Kamu harus terus lari, dash, dan lompat biar gak keburu 'Game Over'.",
        "Ambil 'Baterai Tambahan' (Snippet) di sepanjang jalan buat nambah waktu hidup paketmu!"
    ]
    for it in items_ttl:
        p_it = tf_l.add_paragraph()
        p_it.text = f"•  {it}"
        p_it.font.size = Pt(13)
        p_it.font.color.rgb = C_WHITE
        p_it.space_before = Pt(10)

    c_right = add_card(s4, Inches(6.8), Inches(2.0), Inches(5.75), Inches(4.6), border_color=C_CYAN)
    tb_r = s4.shapes.add_textbox(Inches(7.1), Inches(2.2), Inches(5.15), Inches(4.2))
    tf_r = tb_r.text_frame
    tf_r.word_wrap = True

    p = tf_r.paragraphs[0]
    p.text = "🎯 KENAPA INI BIKIN NAGIH?"
    p.font.bold = True
    p.font.size = Pt(17)
    p.font.color.rgb = C_CYAN

    items_fun = [
        "Sensasi Adrenalin Tinggi: Kamu merasa seperti atlet lari cepat yang lagi balapan melawan jarum jam!",
        "Gak Boleh Lambat: Memaksa kamu menguasai gerakan lincah seperti Dash 8 Arah dan Double Jump.",
        "Kepuasan Maksimal: Saat berhasil finish dengan sisa 2 detik terakhir, rasanya lega dan puas banget!",
        "Sangat Menantang: Cocok buat kamu yang jago game parkour seperti Roblox Obby atau Mario Bros!"
    ]
    for it in items_fun:
        p_it = tf_r.add_paragraph()
        p_it.text = f"✔  {it}"
        p_it.font.size = Pt(13)
        p_it.font.color.rgb = C_WHITE
        p_it.space_before = Pt(10)

    add_footer(s4, 4)

    # ==========================================
    # SLIDE 5: DUA WUJUD: MODE BIASA VS ZIRAH RAHASIA
    # ==========================================
    s5 = prs.slides.add_slide(blank_layout)
    add_bg(s5)
    add_header(s5, "🛡️ JURUS SPESIAL", "Dua Wujud Hebat: Mode Kilat Biasa vs Mode Zirah Rahasia!", "Cukup pencet satu tombol, wujud kurirmu langsung berubah wujud seketika!", C_CYAN)

    c_plain = add_card(s5, Inches(0.8), Inches(2.0), Inches(5.75), Inches(4.6), border_color=C_CYAN)
    tb_pl = s5.shapes.add_textbox(Inches(1.1), Inches(2.2), Inches(5.15), Inches(4.2))
    tf_pl = tb_pl.text_frame
    tf_pl.word_wrap = True

    p = tf_pl.paragraphs[0]
    p.text = "⚡ MODE BIASA (PLAINTEXT)"
    p.font.bold = True
    p.font.size = Pt(17)
    p.font.color.rgb = C_CYAN

    items_pl = [
        "Artinya: Surat terbuka yang gak digembok.",
        "Kelebihan: Lari 40% LEBIH NGEBUT! Dash jauh banget melompati jurang lebar.",
        "Kapan Dipakai: Waktu kamu butuh ngebut di jalan lurus dan ngejar waktu.",
        "Kelemahan: Badannya lembek! Kalau kena senggol monster atau laser pemindai, langsung kena damage sakit!"
    ]
    for it in items_pl:
        p_it = tf_pl.add_paragraph()
        p_it.text = f"•  {it}"
        p_it.font.size = Pt(13)
        p_it.font.color.rgb = C_WHITE
        p_it.space_before = Pt(10)

    c_enc = add_card(s5, Inches(6.8), Inches(2.0), Inches(5.75), Inches(4.6), border_color=C_GREEN)
    tb_en = s5.shapes.add_textbox(Inches(7.1), Inches(2.2), Inches(5.15), Inches(4.2))
    tf_en = tb_en.text_frame
    tf_en.word_wrap = True

    p = tf_en.paragraphs[0]
    p.text = "🔒 MODE ZIRAH RAHASIA (ENCRYPTED)"
    p.font.bold = True
    p.font.size = Pt(17)
    p.font.color.rgb = C_GREEN

    items_en = [
        "Artinya: Surat rahasia yang digembok password kuat.",
        "Kelebihan: Punya PERISAI SAKTI! Tahan pukulan musuh dan bisa nembus pintu gerbang berkunci (Port 443 / 22).",
        "Kapan Dipakai: Saat ada laser sensor berbahaya atau gerbang satpam yang terkunci.",
        "Kelemahan: Karena bawa zirah gembok yang berat, larinya jadi agak santai dan dash-nya gak sejauh mode biasa."
    ]
    for it in items_en:
        p_it = tf_en.add_paragraph()
        p_it.text = f"•  {it}"
        p_it.font.size = Pt(13)
        p_it.font.color.rgb = C_WHITE
        p_it.space_before = Pt(10)

    add_footer(s5, 5)

    # ==========================================
    # SLIDE 6: PINTU SATPAM & MONSTER VIRUS
    # ==========================================
    s6 = prs.slides.add_slide(blank_layout)
    add_bg(s6)
    add_header(s6, "👾 RINTANGAN & MUSUH", "Pintu Gerbang Satpam (Port) & Monster Malware Pembajak", "Rintangan cerdas yang bikin otak mikir cepat dan jari bergerak lincah!", C_RED)

    threats_smp = [
        ("🚪 PINTU GERBANG SATPAM (FIREWALL PORT)", "Di komputer ada 'nomor pintu'. Pintu 80 itu pintu umum kayak gerbang mall (bebas lewat). Tapi Pintu 443 itu gerbang VIP berkunci rahasia: kamu wajib berubah jadi Mode Zirah Gembok baru pintunya mau kebuka!", C_AMBER),
        ("⚔️ TEBASAN PEDANG MELEE (LEFT CLICK)", "Kalau ada monster virus yang menghadang, jangan takut! Kurirmu punya pedang energi cyber. Klik Kiri buat menebas musuh hingga terpental dan hancur!", C_CYAN),
        ("👾 MONSTER VIRUS 'CURSOR' & 'ZOMBIE'", "Ada monster nakal yang berpatroli mengejar kamu begitu kamu kelihatan. Kamu harus tebas mereka atau parkour melompati kepalanya!", C_RED),
        ("💨 KIPAS ANGIN RAKSASA (FAN VORTEX)", "Pendingin server yang meniup kamu terbang ke udara! Kamu harus pintar mengatur timing lompatan biar gak terhempas ke jurang duri.", C_GREEN)
    ]

    for i, (ttitle, tdesc, tcolor) in enumerate(threats_smp):
        row = i // 2
        col = i % 2
        cx = Inches(0.8) + col * Inches(5.95)
        cy = Inches(2.0) + row * Inches(2.4)
        
        card = add_card(s6, cx, cy, Inches(5.75), Inches(2.2), border_color=tcolor)
        tbox = s6.shapes.add_textbox(cx + Inches(0.25), cy + Inches(0.2), Inches(5.25), Inches(1.8))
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

    add_footer(s6, 6)

    # ==========================================
    # SLIDE 7: 7 DUNIA PETUALANGAN JARINGAN
    # ==========================================
    s7 = prs.slides.add_slide(blank_layout)
    add_bg(s7)
    add_header(s7, "🗺️ DUNIA PERMAINAN", "Menjelajah 7 Dunia Digital dari Kamarmu Sampai Luar Angkasa!", "Perjalanan kurir paket melewati rute internet asli di dunia nyata.", C_PURPLE)

    worlds_smp = [
        ("DUNIA 1: LOCALHOST", "Di Dalam Komputer PC", "Mulai dari Desktop, melompati icon folder, melewati Tempat Sampah (Recycle Bin).", C_CYAN),
        ("DUNIA 2: LAN PARTY", "Kotak Router Wi-Fi", "Melintasi kabel LAN kantor, belajar ganti mode zirah, dan melawan Bos Censor!", C_GREEN),
        ("DUNIA 3: FIBER DEEP", "Kabel Bawah Laut", "Kabel serat optik raksasa di dasar samudra dengan arus data super deras!", C_CYAN),
        ("DUNIA 4: SATELLITE", "Relai Satelit Angkasa", "Melayang di orbit luar angkasa dengan gravitasi rendah tanpa bobot!", C_AMBER),
        ("DUNIA 5-7: THE CORE", "Server Pusat Terakhir", "Tembus Firewall raksasa, Dark Web misterius, hingga Bos Terakhir: Virus Sundown!", C_RED)
    ]

    for i, (wtag, wtitle, wdesc, wcolor) in enumerate(worlds_smp):
        cx = Inches(0.8) + i * Inches(2.38)
        cy = Inches(2.0)
        card = add_card(s7, cx, cy, Inches(2.26), Inches(4.6), border_color=wcolor)
        
        tbox = s7.shapes.add_textbox(cx + Inches(0.12), cy + Inches(0.2), Inches(2.02), Inches(4.2))
        tf = tbox.text_frame
        tf.word_wrap = True
        
        p = tf.paragraphs[0]
        p.text = wtag
        p.font.bold = True
        p.font.size = Pt(11)
        p.font.color.rgb = wcolor

        p2 = tf.add_paragraph()
        p2.text = wtitle
        p2.font.bold = True
        p2.font.size = Pt(13)
        p2.font.color.rgb = C_WHITE
        p2.space_before = Pt(6)

        p3 = tf.add_paragraph()
        p3.text = wdesc
        p3.font.size = Pt(11)
        p3.font.color.rgb = C_MUTED
        p3.space_before = Pt(8)

    add_footer(s7, 7)

    # ==========================================
    # SLIDE 8: SCREENSHOT GAMEPLAY AKTUAL
    # ==========================================
    s8 = prs.slides.add_slide(blank_layout)
    add_bg(s8)
    add_header(s8, "📸 INTIP GAMEPLAY-NYA", "Begini Kerennya Tampilan Saat Dimainkan Langsung!", "Visual pixel-art retro dengan efek neon cyberpunk modern.", C_CYAN)

    img1 = "D:/unity/game-collab/artifacts/preview-1920.png"
    img2 = "D:/unity/game-collab/artifacts/floating-platforms-2560.png"

    if os.path.exists(img1):
        add_card(s8, Inches(0.8), Inches(2.0), Inches(5.75), Inches(3.4), border_color=C_CYAN)
        s8.shapes.add_picture(img1, Inches(0.85), Inches(2.05), width=Inches(5.65))
        
        cap1 = s8.shapes.add_textbox(Inches(0.8), Inches(5.5), Inches(5.75), Inches(1.2))
        tf_c1 = cap1.text_frame
        tf_c1.word_wrap = True
        p = tf_c1.paragraphs[0]
        p.text = "⚔️ Aksi Menebas Virus & Status Baterai Waktu"
        p.font.bold = True
        p.font.size = Pt(13)
        p.font.color.rgb = C_CYAN
        p2 = tf_c1.add_paragraph()
        p2.text = "Lihat bar hijau di kiri atas: itu adalah TTL (baterai waktu) dan stamina dash kamu. Jaga jangan sampai habis!"
        p2.font.size = Pt(11)
        p2.font.color.rgb = C_MUTED

    if os.path.exists(img2):
        add_card(s8, Inches(6.8), Inches(2.0), Inches(5.75), Inches(3.4), border_color=C_GREEN)
        s8.shapes.add_picture(img2, Inches(6.85), Inches(2.05), width=Inches(5.65))

        cap2 = s8.shapes.add_textbox(Inches(6.8), Inches(5.5), Inches(5.75), Inches(1.2))
        tf_c2 = cap2.text_frame
        tf_c2.word_wrap = True
        p = tf_c2.paragraphs[0]
        p.text = "🧗 Parkour Platform Melayang & Lompat Dinding"
        p.font.bold = True
        p.font.size = Pt(13)
        p.font.color.rgb = C_GREEN
        p2 = tf_c2.add_paragraph()
        p2.text = "Kamu bisa nempel di tembok, lompat ganda (double jump), dan ambil koin data rahasia yang tersembunyi!"
        p2.font.size = Pt(11)
        p2.font.color.rgb = C_MUTED

    add_footer(s8, 8)

    # ==========================================
    # SLIDE 9: BAGAIMANA CARA BIKINNYA? (MOTIVASI CODING)
    # ==========================================
    s9 = prs.slides.add_slide(blank_layout)
    add_bg(s9)
    add_header(s9, "💡 GIMANA CARA BIKINNYA?", "Kalian Siswa SMP Juga Bisa Bikin Game Sendiri Lho!", "Dari hobi main game, kalian bisa naik kelas jadi pembuat game!", C_GREEN)

    steps_dev = [
        ("🛠️ APLIKASI: UNITY ENGINE", "Game ini dibuat menggunakan mesin game terkenal bernama Unity. Banyak game populer di HP dan PC juga dibuat pakai aplikasi ini!", C_CYAN),
        ("💻 BAHASA CODING: C# (C-SHARP)", "Coding itu gak seseram rumus kimia. Coding itu seperti memberi instruksi: 'JIKA tombol spasi dipencet, MAKA karakter melompat ke atas!'.", C_GREEN),
        ("📐 HUBUNGANNYA SAMA PELAJARAN SMP", "Tahu gak? Pelajaran Matematika SMP seperti Koordinat Kartesius (X dan Y), Kecepatan (V = s/t), dan Logika itu dipakai langsung saat bikin game ini!", C_AMBER),
        ("🌟 PESAN BUAT KALIAN", "Jangan cuma jadi pemain game saja! Suatu saat nanti, kalian juga bisa menciptakan dunia game kalian sendiri dan dimainkan ribuan orang!", C_PURPLE)
    ]

    for i, (stitle, sdesc, scolor) in enumerate(steps_dev):
        row = i // 2
        col = i % 2
        cx = Inches(0.8) + col * Inches(5.95)
        cy = Inches(2.0) + row * Inches(2.4)
        
        card = add_card(s9, cx, cy, Inches(5.75), Inches(2.2), border_color=scolor)
        tbox = s9.shapes.add_textbox(cx + Inches(0.25), cy + Inches(0.2), Inches(5.25), Inches(1.8))
        tf = tbox.text_frame
        tf.word_wrap = True
        
        p = tf.paragraphs[0]
        p.text = stitle
        p.font.bold = True
        p.font.size = Pt(14)
        p.font.color.rgb = scolor

        p2 = tf.add_paragraph()
        p2.text = sdesc
        p2.font.size = Pt(12)
        p2.font.color.rgb = C_MUTED
        p2.space_before = Pt(6)

    add_footer(s9, 9)

    # ==========================================
    # SLIDE 10: TANTANGAN SERU DI BOOTH
    # ==========================================
    s10 = prs.slides.add_slide(blank_layout)
    add_bg(s10)
    add_header(s10, "🏆 TANTANGAN PAMERAN", "Siapa Jagoan Parkour di Sini? Tantangan Main di Booth!", "Uji kelincahan jarimu sekarang juga di stand pameran kami!", C_AMBER)

    c_box = add_card(s10, Inches(1.5), Inches(2.0), Inches(10.333), Inches(4.6), border_color=C_AMBER)
    tb_b = s10.shapes.add_textbox(Inches(1.8), Inches(2.2), Inches(9.733), Inches(4.2))
    tf_b = tb_b.text_frame
    tf_b.word_wrap = True

    p = tf_b.paragraphs[0]
    p.alignment = PP_ALIGN.CENTER
    p.text = "🔥 SPEEDRUN CHALLENGE SMP: LEVEL 1 RECYCLE BIN 🔥"
    p.font.bold = True
    p.font.size = Pt(22)
    p.font.color.rgb = C_AMBER

    p2 = tf_b.add_paragraph()
    p2.alignment = PP_ALIGN.CENTER
    p2.text = "Siapa yang bisa menamatkan Level 1 di bawah 60 Detik tanpa mati?"
    p2.font.bold = True
    p2.font.size = Pt(16)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(8)

    p3 = tf_b.add_paragraph()
    p3.alignment = PP_ALIGN.CENTER
    p3.text = "🎯 Catatkan rekor waktu terbaikmu di Papan Skor Booth Pameran hari ini!\nBuktikan kalau jari kalian lebih cepat dari kedipan mata!"
    p3.font.size = Pt(14)
    p3.font.color.rgb = C_MUTED
    p3.space_before = Pt(14)

    # Keyboard controls recap
    p4 = tf_b.add_paragraph()
    p4.alignment = PP_ALIGN.CENTER
    p4.text = "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
    p4.font.size = Pt(10)
    p4.font.color.rgb = C_CARD_BORDER
    p4.space_before = Pt(14)

    p5 = tf_b.add_paragraph()
    p5.alignment = PP_ALIGN.CENTER
    p5.text = "🎮 CARA MAIN: [A/D] Gerak  •  [Spasi] Lompat / Nempel Tembok  •  [Klik Kiri] Tebas Pedang  •  [Ctrl] Dash  •  [Alt] Ganti Zirah"
    p5.font.bold = True
    p5.font.size = Pt(13)
    p5.font.color.rgb = C_CYAN
    p5.space_before = Pt(12)

    add_footer(s10, 10)

    # ==========================================
    # SLIDE 11: PENUTUP & TANYA JAWAB
    # ==========================================
    s11 = prs.slides.add_slide(blank_layout)
    add_bg(s11)

    c_close = add_card(s11, Inches(1.5), Inches(1.2), Inches(10.333), Inches(5.2), border_color=C_CYAN)
    tb_c = s11.shapes.add_textbox(Inches(1.8), Inches(1.5), Inches(9.733), Inches(4.6))
    tf_c = tb_c.text_frame
    tf_c.word_wrap = True

    p = tf_c.paragraphs[0]
    p.alignment = PP_ALIGN.CENTER
    p.text = "TERIMA KASIH, TEMAN-TEMAN SMP! 🎉"
    p.font.bold = True
    p.font.size = Pt(36)
    p.font.color.rgb = C_CYAN

    p2 = tf_c.add_paragraph()
    p2.alignment = PP_ALIGN.CENTER
    p2.text = "Ada yang Mau Ditanyakan Seputar Game Ini atau Cara Bikin Game?"
    p2.font.bold = True
    p2.font.size = Pt(18)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(10)

    p3 = tf_c.add_paragraph()
    p3.alignment = PP_ALIGN.CENTER
    p3.text = "Jangan malu buat tanya apa saja: gimana cara buat karakternya, gimana bikin monsternya, atau cara mulai belajar coding dari nol!"
    p3.font.size = Pt(14)
    p3.font.color.rgb = C_MUTED
    p3.space_before = Pt(14)

    p4 = tf_c.add_paragraph()
    p4.alignment = PP_ALIGN.CENTER
    p4.text = "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
    p4.font.size = Pt(11)
    p4.font.color.rgb = C_CARD_BORDER
    p4.space_before = Pt(18)

    p5 = tf_c.add_paragraph()
    p5.alignment = PP_ALIGN.CENTER
    p5.text = "📍 Yuk Langsung Mampir ke Booth Kami Buat Mabar & Coba Langsung Gamenya! 🕹️"
    p5.font.bold = True
    p5.font.size = Pt(16)
    p5.font.color.rgb = C_GREEN
    p5.space_before = Pt(12)

    add_footer(s11, 11)

    # Save to both destinations
    dest_unity = "D:/unity/game-collab/Packet_Courier_Presentasi_SMP.pptx"
    dest_desktop = "C:/Users/khaleefa/Desktop/Packet_Courier_Presentasi_SMP.pptx"
    
    prs.save(dest_unity)
    prs.save(dest_desktop)
    print(f"Presentation saved successfully to {dest_unity} and {dest_desktop}")

if __name__ == "__main__":
    create_smp_presentation()
