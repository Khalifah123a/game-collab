import os
from reportlab.lib.colors import HexColor
from reportlab.pdfgen import canvas
from reportlab.lib.utils import ImageReader

# Widescreen 16:9 (13.333 x 7.5 inches in points)
PAGE_WIDTH = 960
PAGE_HEIGHT = 540

# Color Palette (Cyberpunk Gamer / Pop Neon)
C_BG = HexColor("#0D111C")
C_CARD = HexColor("#161E30")
C_CARD_BORDER = HexColor("#283C5F")
C_CYAN = HexColor("#00F0FF")
C_GREEN = HexColor("#00FF80")
C_AMBER = HexColor("#FFB900")
C_RED = HexColor("#FF4B69")
C_PURPLE = HexColor("#B95FFF")
C_WHITE = HexColor("#FFFFFF")
C_MUTED = HexColor("#A5B9D2")
C_LIGHT_CYAN = HexColor("#C2F5FF")

def draw_header(c, badge_text, title_text, subtitle_text, badge_color=C_CYAN):
    # Badge Pill
    c.setFont("Helvetica-Bold", 10)
    c.setFillColor(badge_color)
    c.drawString(48, PAGE_HEIGHT - 38, badge_text.upper())

    # Title
    c.setFont("Helvetica-Bold", 22)
    c.setFillColor(C_WHITE)
    c.drawString(48, PAGE_HEIGHT - 65, title_text)

    # Subtitle
    if subtitle_text:
        c.setFont("Helvetica", 11)
        c.setFillColor(C_MUTED)
        c.drawString(48, PAGE_HEIGHT - 83, subtitle_text)

def draw_footer(c, current_slide, total_slides=11):
    c.setFont("Helvetica", 9)
    c.setFillColor(HexColor("#5D7290"))
    c.drawString(48, 22, "PACKET COURIER  |  Presentasi Game Edukatif & Kreatif untuk Siswa SMP Negeri")

    c.setFont("Helvetica-Bold", 9)
    c.setFillColor(C_CYAN)
    page_str = f"{current_slide:02d} / {total_slides:02d}"
    c.drawRightString(PAGE_WIDTH - 48, 22, page_str)

def draw_card(c, x, y, w, h, border_color=C_CARD_BORDER, fill_color=C_CARD, top_accent=None):
    c.setFillColor(fill_color)
    c.setStrokeColor(border_color)
    c.setLineWidth(1.5)
    c.roundRect(x, y, w, h, 8, fill=1, stroke=1)

    if top_accent:
        c.setFillColor(top_accent)
        # Top colored accent strip
        c.roundRect(x, y + h - 4, w, 4, 2, fill=1, stroke=0)

def draw_bullet(c, x, y, text, font_size=10, bullet_color=C_CYAN, max_width=None):
    c.setFillColor(bullet_color)
    c.setFont("Helvetica-Bold", font_size)
    c.drawString(x, y, "•")

    c.setFillColor(C_WHITE)
    c.setFont("Helvetica", font_size)
    c.drawString(x + 12, y, text)

def build_pdf():
    pdf_paths = [
        "D:/unity/game-collab/Packet_Courier_Presentasi_SMP.pdf",
        "C:/Users/khaleefa/Desktop/Packet_Courier_Presentasi_SMP.pdf"
    ]
    
    # We will write to the first path, then copy to desktop
    main_pdf = pdf_paths[0]
    c = canvas.Canvas(main_pdf, pagesize=(PAGE_WIDTH, PAGE_HEIGHT))

    img_preview = "D:/unity/game-collab/artifacts/preview-1920.png"
    img_platforms = "D:/unity/game-collab/artifacts/floating-platforms-2560.png"

    # ==========================================
    # SLIDE 1: COVER SLIDE
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)

    # Accent vertical bar
    c.setFillColor(C_CYAN)
    c.rect(48, 110, 8, 320, fill=1, stroke=0)

    # Text
    c.setFont("Helvetica-Bold", 12)
    c.setFillColor(C_GREEN)
    c.drawString(70, 410, "🚀 PRESENTASI KARYA GAME KREATIF")

    c.setFont("Helvetica-Bold", 36)
    c.setFillColor(C_WHITE)
    c.drawString(70, 360, "PACKET COURIER")

    c.setFont("Helvetica-Bold", 15)
    c.setFillColor(C_CYAN)
    c.drawString(70, 328, "Misi Penyelamatan Internet Dunia dalam Game 2D Cyberpunk!")

    c.setFont("Helvetica", 11)
    c.setFillColor(C_MUTED)
    c.drawString(70, 285, "Bayangkan jika kamu jadi 'Paket Data Terakhir' yang harus lari secepat kilat")
    c.drawString(70, 267, "menembus kabel internet, tebas monster virus, dan selamatkan server dunia!")

    # Chips
    chip_y = 205
    c.setFillColor(HexColor("#1A253C"))
    c.setStrokeColor(HexColor("#00F0FF"))
    c.setLineWidth(1)
    c.roundRect(70, chip_y, 160, 28, 6, fill=1, stroke=1)
    c.roundRect(240, chip_y, 175, 28, 6, fill=1, stroke=1)
    c.roundRect(425, chip_y, 150, 28, 6, fill=1, stroke=1)

    c.setFont("Helvetica-Bold", 9)
    c.setFillColor(C_CYAN)
    c.drawString(82, chip_y + 9, "🎮 Game 2D Aksi Cepat")
    c.drawString(250, chip_y + 9, "🛠️ Dibuat Pakai Unity & C#")
    c.drawString(435, chip_y + 9, "🔥 Siap Dicoba di Booth!")

    # Hero Image Card
    if os.path.exists(img_preview):
        draw_card(c, 600, 110, 312, 320, border_color=C_CYAN)
        c.drawImage(img_preview, 606, 116, width=300, height=308, preserveAspectRatio=True)

    draw_footer(c, 1)
    c.showPage()

    # ==========================================
    # SLIDE 2: PERTANYAAN PEMBUKA & PREMIS
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "🤔 BAYANGKAN INI...", "Gimana Jadinya Kalau INTERNET DUNIA Tiba-tiba MATI TOTAL?", "Bayangkan saat kamu lagi asyik mabar, nonton YouTube, atau scroll TikTok... tiba-tiba layar 'No Connection'!", C_RED)

    cards_s2 = [
        ("😱 MALAPETAKA BESAR", "Monster Virus Menyerang!", [
            "Virus jahat merusak kabel internet bawah",
            "laut dan kotak router Wi-Fi dunia.",
            "Semua game online, video streaming, dan",
            "chatting langsung mati seketika!",
            "Dunia menjadi gelap tanpa internet."
        ], C_RED),
        ("📦 HARAPAN TERAKHIR", "Kamu Si Kurir Penyelamat!", [
            "Di dalam komputer, ada satu paket data",
            "ajaib bernama Packet-01.",
            "Paket ini membawa 'Obat Penyelamat'",
            "(Patch) yang harus sampai ke Server Pusat.",
            "Kamulah yang mengendalikan kurir ini!"
        ], C_CYAN),
        ("⏱️ BERPACU DENGAN WAKTU", "Lari Sebelum Kabel Putus!", [
            "Waktu hidup paket ini terus berkurang",
            "setiap satu detik!",
            "Kalau kamu terlalu lambat, paketnya bakal",
            "rusak dan internet dunia musnah selamanya.",
            "Kamu harus ngebut tanpa henti!"
        ], C_AMBER)
    ]

    card_w = 272
    card_gap = 24
    for i, (tag, title, lines, col) in enumerate(cards_s2):
        cx = 48 + i * (card_w + card_gap)
        cy = 55
        draw_card(c, cx, cy, card_w, 385, border_color=col, top_accent=col)

        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(col)
        c.drawString(cx + 16, cy + 355, tag)

        c.setFont("Helvetica-Bold", 13)
        c.setFillColor(C_WHITE)
        c.drawString(cx + 16, cy + 332, title)

        c.setFont("Helvetica", 10)
        c.setFillColor(C_MUTED)
        line_y = cy + 295
        for l in lines:
            c.drawString(cx + 16, line_y, l)
            line_y -= 18

    draw_footer(c, 2)
    c.showPage()

    # ==========================================
    # SLIDE 3: PENJELASAN SEDERHANA PAKET DATA
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "💡 ILMU GAMPANG", "Apa Sih Sebenarnya 'Paket Data' Itu? (Gak Seseram Namanya!)", "Biar paham serunya game ini, yuk bayangkan internet seperti kantor pos kurir raksasa!", C_GREEN)

    cards_s3 = [
        ("📱 KETIKA KAMU CHAT WA", "Pesanmu Dipotong Jadi Paket", [
            "Waktu kamu kirim chat, stiker lucu, atau",
            "foto selfie ke teman lewat WhatsApp,",
            "internet memotong gambarmu jadi ribuan",
            "kotak kecil bernama DATA PACKET.",
            "Kotak-kotak inilah yang meluncur cepat!"
        ], C_CYAN),
        ("🚚 JALAN RAYA INTERNET", "Kabel & Wi-Fi Itu Jalannya!", [
            "Kabel fiber optik di bawah tanah dan",
            "sinyal Wi-Fi adalah jalan rayanya.",
            "Paket data melesat secepat cahaya buat",
            "nyampe ke HP temanmu dalam sekejap.",
            "Semua data melewati jalan tol ini!"
        ], C_GREEN),
        ("🏃 DI GAME INI...", "Kamu Sendiri yang Jadi Kurir!", [
            "Di game ini, kamu yang mengendalikan si",
            "kurir paket ini secara langsung!",
            "Kamu harus lompat platform, parkour dinding,",
            "tebas monster, dan ngebut sampai finish!",
            "Sensasinya lincah dan memacu adrenalin."
        ], C_AMBER)
    ]

    for i, (tag, title, lines, col) in enumerate(cards_s3):
        cx = 48 + i * (card_w + card_gap)
        cy = 55
        draw_card(c, cx, cy, card_w, 385, border_color=col, top_accent=col)

        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(col)
        c.drawString(cx + 16, cy + 355, tag)

        c.setFont("Helvetica-Bold", 13)
        c.setFillColor(C_WHITE)
        c.drawString(cx + 16, cy + 332, title)

        c.setFont("Helvetica", 10)
        c.setFillColor(C_MUTED)
        line_y = cy + 295
        for l in lines:
            c.drawString(cx + 16, line_y, l)
            line_y -= 18

    draw_footer(c, 3)
    c.showPage()

    # ==========================================
    # SLIDE 4: ATURAN UNIK: WAKTU = NYAWA
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "⚡ ATURAN PALING SERU", "Di Game Ini, BATERAI WAKTU Adalah NYAWAMU! (Sistem TTL)", "Gak ada darah pasif! Detik yang terus berdetak adalah batas hidupmu di setiap level.", C_AMBER)

    # Left Card
    draw_card(c, 48, 55, 415, 385, border_color=C_AMBER, top_accent=C_AMBER)
    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_AMBER)
    c.drawString(68, 405, "⏱️ APA ITU TTL (TIME-TO-LIVE)?")

    items_ttl_lines = [
        ("• Di dunia IT sungguhan, semua paket data punya batas waktu", 370),
        ("  hidup agar tidak tersesat selamanya di dalam kabel.", 354),
        ("• Di game ini, waktu TTL itu jadi DARAH (HP) kamu!", 324),
        ("  Tiap 1 detik berjalan, energimu berkurang 1 poin.", 308),
        ("• Gak bisa diam bengong! Kamu harus terus lari, dash,", 278),
        ("  dan lompat agar tidak keburu Game Over.", 262),
        ("• Ambil Baterai Ekstra (Snippet) di sepanjang jalan", 232),
        ("  untuk menambah waktu hidup paketmu sebelum habis!", 216),
    ]
    c.setFont("Helvetica", 10)
    c.setFillColor(C_WHITE)
    for text, y in items_ttl_lines:
        c.drawString(68, y, text)

    # Right Card
    draw_card(c, 497, 55, 415, 385, border_color=C_CYAN, top_accent=C_CYAN)
    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_CYAN)
    c.drawString(517, 405, "🎯 KENAPA INI BIKIN NAGIH BANGET?")

    items_fun_lines = [
        ("✔ Sensasi Adrenalin Tinggi: Kamu merasa seperti atlet", 370),
        ("  lari cepat yang lagi balapan melawan jarum jam!", 354),
        ("✔ Gerakan Sangat Lincah: Dilengkapi Dash 8 Arah, Double", 324),
        ("  Jump di udara, dan Wall-Climb (panjat tembok).", 308),
        ("✔ Kepuasan Maksimal: Saat berhasil finish dengan sisa", 278),
        ("  2 detik terakhir, rasanya lega dan puas banget!", 262),
        ("✔ Sangat Menantang: Cocok buat kamu yang jago game", 232),
        ("  rintangan obby Roblox atau Mario Bros!", 216),
    ]
    for text, y in items_fun_lines:
        c.drawString(517, y, text)

    draw_footer(c, 4)
    c.showPage()

    # ==========================================
    # SLIDE 5: DUA WUJUD SPESIAL
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "🛡️ JURUS SPESIAL KURIR", "Dua Wujud Hebat: Mode Kilat Biasa vs Mode Zirah Rahasia!", "Cukup pencet satu tombol, wujud kurirmu langsung berubah seketika untuk beradaptasi!", C_CYAN)

    # Left: Plaintext
    draw_card(c, 48, 55, 415, 385, border_color=C_CYAN, top_accent=C_CYAN)
    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_CYAN)
    c.drawString(68, 405, "⚡ MODE KILAT BIASA (PLAINTEXT)")

    lines_pl = [
        ("• Artinya: Surat terbuka yang tidak digembok sandi.", 370),
        ("• Kecepatan Maksimal: Lari 40% LEBIH CEPAT! Dash-nya", 340),
        ("  meluncur jauh banget melompati jurang lebar.", 324),
        ("• Kapan Dipakai: Waktu kamu butuh ngebut di jalan lurus", 294),
        ("  dan harus balapan mengejar jarum jam.", 278),
        ("• Kelemahan Fatal: Badannya sangat rapuh! Kalau kena", 248),
        ("  tembak laser sensor atau senggol monster, sakit banget!", 232)
    ]
    c.setFont("Helvetica", 10)
    c.setFillColor(C_WHITE)
    for text, y in lines_pl:
        c.drawString(68, y, text)

    # Right: Encrypted
    draw_card(c, 497, 55, 415, 385, border_color=C_GREEN, top_accent=C_GREEN)
    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_GREEN)
    c.drawString(517, 405, "🔒 MODE ZIRAH RAHASIA (ENCRYPTED)")

    lines_en = [
        ("• Artinya: Surat rahasia yang digembok password kuat.", 370),
        ("• Perisai Pelindung: Menyerap pukulan monster virus dan", 340),
        ("  bisa menembus Pintu Gerbang Berkunci (Port 443 / 22)!", 324),
        ("• Kapan Dipakai: Saat ada laser pemindai berbahaya atau", 294),
        ("  gerbang satpam yang menolak paket biasa.", 278),
        ("• Kelemahan: Karena membawa baju zirah yang berat, lari", 248),
        ("  dan dash-nya jadi sedikit lebih santai.", 232)
    ]
    for text, y in lines_en:
        c.drawString(517, y, text)

    draw_footer(c, 5)
    c.showPage()

    # ==========================================
    # SLIDE 6: PINTU SATPAM & MONSTER VIRUS
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "👾 RINTANGAN & MUSUH", "Pintu Gerbang Satpam (Port) & Monster Malware Pembajak", "Rintangan cerdas yang bikin otak berpikir cepat dan jari bergerak lincah!", C_RED)

    threats_data = [
        ("🚪 PINTU SATPAM (PORT GERBANG)", "Di komputer ada 'nomor pintu'. Pintu 80 itu gerbang umum bebas lewat. Tapi Pintu 443 adalah gerbang VIP berkunci: kamu wajib ubah ke Mode Zirah Gembok baru pintunya mau membuka!", C_AMBER),
        ("⚔️ TEBASAN PEDANG MELEE (LEFT CLICK)", "Kalau ada monster virus menghadang di jalan, jangan takut! Kurirmu punya pedang energi cyber. Klik Kiri mouse buat menebas musuh hingga terpental dan hancur!", C_CYAN),
        ("👾 MONSTER PATROLI 'CURSOR'", "Monster virus nakal yang berpatroli mengejar kamu begitu kamu kelihatan. Kamu harus tebas mereka dengan pedang atau parkour melompati kepalanya!", C_RED),
        ("💨 KIPAS ANGIN RAKSASA (FAN VORTEX)", "Pendingin server raksasa yang meniup kamu terbang ke udara! Kamu harus pintar mengatur timing lompatan biar gak terhempas ke jurang duri.", C_GREEN)
    ]

    for i, (t_title, t_desc, t_col) in enumerate(threats_data):
        row = i // 2
        col = i % 2
        cx = 48 + col * 449
        cy = 250 - row * 185
        draw_card(c, cx, cy, 415, 165, border_color=t_col, top_accent=t_col)

        c.setFont("Helvetica-Bold", 12)
        c.setFillColor(t_col)
        c.drawString(cx + 16, cy + 135, t_title)

        c.setFont("Helvetica", 9.5)
        c.setFillColor(C_MUTED)
        
        # Simple word wrap
        words = t_desc.split(" ")
        lines = []
        cur = ""
        for w in words:
            if len(cur + " " + w) < 55:
                cur += (" " if cur else "") + w
            else:
                lines.append(cur)
                cur = w
        if cur:
            lines.append(cur)

        y_pos = cy + 108
        for l in lines:
            c.drawString(cx + 16, y_pos, l)
            y_pos -= 16

    draw_footer(c, 6)
    c.showPage()

    # ==========================================
    # SLIDE 7: 7 DUNIA PETUALANGAN
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "🗺️ DUNIA PERMAINAN", "Menjelajah 7 Dunia Digital dari Kamarmu Sampai Luar Angkasa!", "Perjalanan kurir paket melewati rute internet asli di dunia nyata.", C_PURPLE)

    worlds_data = [
        ("DUNIA 1", "Desktop PC", "Mulai dari icon folder, taskbar, hingga melompati jurang Tempat Sampah (Recycle Bin).", C_CYAN),
        ("DUNIA 2", "Router Wi-Fi", "Kotak pemancar sinyal penuh kabel ethernet dan duel lawan Bos Pemblokir (The Censor)!", C_GREEN),
        ("DUNIA 3", "Kabel Bawah Laut", "Kabel serat optik raksasa di dasar samudra dengan arus aliran data super kencang.", C_CYAN),
        ("DUNIA 4", "Satelit Angkasa", "Relai satelit di luar angkasa dengan gravitasi rendah melayang-layang tanpa bobot!", C_AMBER),
        ("DUNIA 5-7", "Server Pusat", "Tembus Firewall raksasa, lorong Dark Web, hingga lawan Bos Terakhir: Virus Sundown!", C_RED),
    ]

    w_card = 160
    w_gap = 16
    for i, (w_tag, w_name, w_desc, w_col) in enumerate(worlds_data):
        cx = 48 + i * (w_card + w_gap)
        cy = 55
        draw_card(c, cx, cy, w_card, 385, border_color=w_col, top_accent=w_col)

        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(w_col)
        c.drawString(cx + 12, cy + 355, w_tag)

        c.setFont("Helvetica-Bold", 12)
        c.setFillColor(C_WHITE)
        c.drawString(cx + 12, cy + 332, w_name)

        c.setFont("Helvetica", 9)
        c.setFillColor(C_MUTED)
        
        words = w_desc.split(" ")
        lines = []
        cur = ""
        for w in words:
            if len(cur + " " + w) < 22:
                cur += (" " if cur else "") + w
            else:
                lines.append(cur)
                cur = w
        if cur:
            lines.append(cur)

        y_pos = cy + 295
        for l in lines:
            c.drawString(cx + 12, y_pos, l)
            y_pos -= 15

    draw_footer(c, 7)
    c.showPage()

    # ==========================================
    # SLIDE 8: SCREENSHOT GAMEPLAY AKTUAL
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "📸 INTIP GAMEPLAY-NYA", "Begini Kerennya Tampilan Saat Dimainkan Langsung!", "Visual pixel-art retro dipadukan dengan efek neon cyberpunk modern.", C_CYAN)

    if os.path.exists(img_preview):
        draw_card(c, 48, 55, 415, 385, border_color=C_CYAN)
        c.drawImage(img_preview, 54, 145, width=403, height=230, preserveAspectRatio=True)
        c.setFont("Helvetica-Bold", 12)
        c.setFillColor(C_CYAN)
        c.drawString(64, 115, "⚔️ Aksi Menebas Virus & Bar Baterai Waktu")
        c.setFont("Helvetica", 9.5)
        c.setFillColor(C_MUTED)
        c.drawString(64, 95, "Lihat bar hijau di kiri atas: itu adalah TTL (baterai waktu)")
        c.drawString(64, 78, "dan stamina dash. Jaga jangan sampai habis sebelum finish!")

    if os.path.exists(img_platforms):
        draw_card(c, 497, 55, 415, 385, border_color=C_GREEN)
        c.drawImage(img_platforms, 503, 145, width=403, height=230, preserveAspectRatio=True)
        c.setFont("Helvetica-Bold", 12)
        c.setFillColor(C_GREEN)
        c.drawString(513, 115, "🧗 Parkour Platform Melayang & Lompat Dinding")
        c.setFont("Helvetica", 9.5)
        c.setFillColor(C_MUTED)
        c.drawString(513, 95, "Kamu bisa menempel di dinding, lompat ganda di udara,")
        c.drawString(513, 78, "dan mencari koin data rahasia yang tersembunyi!")

    draw_footer(c, 8)
    c.showPage()

    # ==========================================
    # SLIDE 9: BAGAIMANA CARA BIKINNYA? (MOTIVASI CODING)
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "💡 GIMANA CARA BIKINNYA?", "Kalian Siswa SMP Juga Bisa Bikin Game Sendiri Lho!", "Dari hobi main game, kalian bisa naik kelas jadi pencipta game karya anak bangsa!", C_GREEN)

    steps_dev_data = [
        ("🛠️ APLIKASI: UNITY ENGINE", "Game ini dibuat menggunakan aplikasi pembuat game bernama Unity. Banyak game terkenal di HP dan komputer juga dibuat pakai aplikasi ini lho!", C_CYAN),
        ("💻 BAHASA CODING: C# (C-SHARP)", "Coding itu gak seseram rumus kimia. Coding itu seperti memberi instruksi: 'JIKA tombol spasi ditekan, MAKA karakter melompat ke atas!'", C_GREEN),
        ("📐 MATEMATIKA SMP TERPAKAI DI SINI!", "Pelajaran sekolah seperti Koordinat Kartesius X dan Y, Kecepatan, dan Logika dipakai langsung saat bikin karakter bergerak dan melompat!", C_AMBER),
        ("🌟 PESAN INSPIRATIF BUAT KALIAN", "Jangan cuma puas jadi pemain game! Mulai sekarang, kalian juga bisa menciptakan dunia game kalian sendiri dan dimainkan jutaan orang!", C_PURPLE)
    ]

    for i, (s_title, s_desc, s_col) in enumerate(steps_dev_data):
        row = i // 2
        col = i % 2
        cx = 48 + col * 449
        cy = 250 - row * 185
        draw_card(c, cx, cy, 415, 165, border_color=s_col, top_accent=s_col)

        c.setFont("Helvetica-Bold", 12)
        c.setFillColor(s_col)
        c.drawString(cx + 16, cy + 135, s_title)

        c.setFont("Helvetica", 9.5)
        c.setFillColor(C_MUTED)
        
        words = s_desc.split(" ")
        lines = []
        cur = ""
        for w in words:
            if len(cur + " " + w) < 55:
                cur += (" " if cur else "") + w
            else:
                lines.append(cur)
                cur = w
        if cur:
            lines.append(cur)

        y_pos = cy + 108
        for l in lines:
            c.drawString(cx + 16, y_pos, l)
            y_pos -= 16

    draw_footer(c, 9)
    c.showPage()

    # ==========================================
    # SLIDE 10: TANTANGAN BOOTH
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)

    draw_card(c, 48, 55, 864, 430, border_color=C_AMBER, top_accent=C_AMBER)

    c.setFont("Helvetica-Bold", 13)
    c.setFillColor(C_AMBER)
    c.drawCentredString(PAGE_WIDTH / 2, 440, "🏆 TANTANGAN PAMERAN UNTUK SISWA SMP 🏆")

    c.setFont("Helvetica-Bold", 24)
    c.setFillColor(C_WHITE)
    c.drawCentredString(PAGE_WIDTH / 2, 395, "SPEEDRUN CHALLENGE: LEVEL 1 RECYCLE BIN!")

    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_CYAN)
    c.drawCentredString(PAGE_WIDTH / 2, 360, "Siapa yang bisa menamatkan Level 1 di bawah 60 Detik tanpa mati?")

    c.setFont("Helvetica", 11)
    c.setFillColor(C_MUTED)
    c.drawCentredString(PAGE_WIDTH / 2, 320, "Buktikan kehebatan jarimu di depan teman-teman sekelas!")
    c.drawCentredString(PAGE_WIDTH / 2, 302, "Catatkan rekor waktu terbaikmu di Papan Skor Booth Pameran hari ini!")

    # Controls box
    c.setFillColor(HexColor("#1A253C"))
    c.setStrokeColor(C_CYAN)
    c.roundRect(100, 160, 760, 100, 8, fill=1, stroke=1)

    c.setFont("Helvetica-Bold", 12)
    c.setFillColor(C_CYAN)
    c.drawCentredString(PAGE_WIDTH / 2, 235, "🎮 KONTROL TOMBOLNYA GAMPANG BANGET:")

    c.setFont("Helvetica-Bold", 10.5)
    c.setFillColor(C_WHITE)
    c.drawCentredString(PAGE_WIDTH / 2, 205, "[A / D] Lari Kiri Kanan   •   [Spasi] Lompat / Panjat Dinding   •   [Klik Kiri] Tebas Pedang")
    c.drawCentredString(PAGE_WIDTH / 2, 185, "[Ctrl] Dash Meluncur Cepat   •   [Alt] Ganti Baju Zirah Gembok")

    c.setFont("Helvetica-Bold", 12)
    c.setFillColor(C_GREEN)
    c.drawCentredString(PAGE_WIDTH / 2, 110, "📍 Yuk Langsung Berbaris ke Booth Kami Buat Mabar & Unjuk Gigi! 🕹️")

    draw_footer(c, 10)
    c.showPage()

    # ==========================================
    # SLIDE 11: PENUTUP & TANYA JAWAB
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)

    draw_card(c, 48, 55, 864, 430, border_color=C_CYAN, top_accent=C_CYAN)

    c.setFont("Helvetica-Bold", 13)
    c.setFillColor(C_GREEN)
    c.drawCentredString(PAGE_WIDTH / 2, 440, "🎉 TERIMA KASIH ADIK-ADIK SMP NEGERI! 🎉")

    c.setFont("Helvetica-Bold", 26)
    c.setFillColor(C_CYAN)
    c.drawCentredString(PAGE_WIDTH / 2, 390, "ADA YANG MAU DITANYAKAN?")

    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_WHITE)
    c.drawCentredString(PAGE_WIDTH / 2, 345, "Boleh Tanya Apa Saja Seputar Game & Cara Bikinnya!")

    c.setFont("Helvetica", 11)
    c.setFillColor(C_MUTED)
    c.drawCentredString(PAGE_WIDTH / 2, 300, "Jangan malu-malu ya! Boleh tanya gimana cara bikin karakternya gerak,")
    c.drawCentredString(PAGE_WIDTH / 2, 282, "gimana cara pasang suaranya, atau cara mulai belajar coding dari nol di rumah.")

    c.setFont("Helvetica", 18)
    c.setFillColor(C_AMBER)
    c.drawCentredString(PAGE_WIDTH / 2, 220, "🙋‍♂️   🙋‍♀️   🎮   💻   🏆")

    c.setFont("Helvetica-Bold", 13)
    c.setFillColor(C_GREEN)
    c.drawCentredString(PAGE_WIDTH / 2, 150, "Sampai jumpa di Booth Game Collab! Mari kita main bareng! 🚀")

    draw_footer(c, 11)
    c.showPage()

    # Save PDF
    c.save()
    print(f"Generated {main_pdf}")

    # Copy to Desktop
    desktop_pdf = "C:/Users/khaleefa/Desktop/Packet_Courier_Presentasi_SMP.pdf"
    with open(main_pdf, "rb") as f_in:
        with open(desktop_pdf, "wb") as f_out:
            f_out.write(f_in.read())
    print(f"Copied to {desktop_pdf}")

if __name__ == "__main__":
    build_pdf()
