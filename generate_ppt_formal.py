import os
from pptx import Presentation
from pptx.util import Inches, Pt
from pptx.dml.color import RGBColor
from pptx.enum.text import PP_ALIGN
from pptx.enum.shapes import MSO_SHAPE

def create_formal_presentation():
    prs = Presentation()
    prs.slide_width = Inches(13.333)
    prs.slide_height = Inches(7.5)
    blank_layout = prs.slide_layouts[6]

    # Palet Warna Formal Edukatif / Professional Dark Slate
    C_BG = RGBColor(12, 18, 30)           # Deep Professional Navy
    C_CARD = RGBColor(20, 29, 48)         # Card Surface
    C_CARD_BORDER = RGBColor(40, 58, 88)  # Subtle Slate Border
    C_CYAN = RGBColor(0, 210, 255)        # Tech Cyan Accent
    C_BLUE = RGBColor(70, 140, 255)       # Royal Blue Accent
    C_GREEN = RGBColor(0, 215, 130)       # Success / Emerald Accent
    C_AMBER = RGBColor(245, 170, 25)      # Warning / Amber Accent
    C_RED = RGBColor(240, 70, 95)         # Danger / Threat Accent
    C_WHITE = RGBColor(255, 255, 255)     # Primary Text
    C_MUTED = RGBColor(160, 178, 204)     # Secondary Text
    C_SUBTLE = RGBColor(100, 120, 150)    # Footer / Subdued Text

    FONT_TITLE = "Segoe UI"
    FONT_BODY = "Segoe UI"

    def add_bg(slide):
        bg = slide.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, prs.slide_width, prs.slide_height)
        bg.fill.solid()
        bg.fill.fore_color.rgb = C_BG
        bg.line.fill.background()
        return bg

    def add_header(slide, category_text, title_text, subtitle_text=None, accent_color=C_CYAN):
        # Kategori / Rubrik
        cat_box = slide.shapes.add_textbox(Inches(0.8), Inches(0.42), Inches(11.7), Inches(0.35))
        tf_cat = cat_box.text_frame
        tf_cat.word_wrap = True
        tf_cat.margin_left = tf_cat.margin_right = tf_cat.margin_top = tf_cat.margin_bottom = 0
        p_cat = tf_cat.paragraphs[0]
        p_cat.text = category_text.upper()
        p_cat.font.name = FONT_TITLE
        p_cat.font.size = Pt(11)
        p_cat.font.bold = True
        p_cat.font.color.rgb = accent_color

        # Judul Utama
        title_box = slide.shapes.add_textbox(Inches(0.8), Inches(0.78), Inches(11.7), Inches(0.85))
        tf_title = title_box.text_frame
        tf_title.word_wrap = True
        tf_title.margin_left = tf_title.margin_right = tf_title.margin_top = tf_title.margin_bottom = 0
        p_title = tf_title.paragraphs[0]
        p_title.text = title_text
        p_title.font.name = FONT_TITLE
        p_title.font.size = Pt(25)
        p_title.font.bold = True
        p_title.font.color.rgb = C_WHITE

        if subtitle_text:
            p_sub = tf_title.add_paragraph()
            p_sub.text = subtitle_text
            p_sub.font.name = FONT_BODY
            p_sub.font.size = Pt(13)
            p_sub.font.color.rgb = C_MUTED
            p_sub.space_before = Pt(4)

    def add_footer(slide, slide_num):
        footer_box = slide.shapes.add_textbox(Inches(0.8), Inches(7.05), Inches(11.733), Inches(0.35))
        tf = footer_box.text_frame
        tf.margin_left = tf.margin_right = tf.margin_top = tf.margin_bottom = 0
        p = tf.paragraphs[0]
        p.text = "PACKET COURIER  |  Karya Inovasi Game Edukatif Teknologi Informasi  •  Tingkat SMP"
        p.font.name = FONT_BODY
        p.font.size = Pt(10)
        p.font.color.rgb = C_SUBTLE

        num_box = slide.shapes.add_textbox(Inches(11.5), Inches(7.05), Inches(1.0), Inches(0.35))
        tf_num = num_box.text_frame
        tf_num.margin_left = tf_num.margin_right = tf_num.margin_top = tf_num.margin_bottom = 0
        p_num = tf_num.paragraphs[0]
        p_num.alignment = PP_ALIGN.RIGHT
        p_num.text = f"{slide_num:02d} / 11"
        p_num.font.name = FONT_TITLE
        p_num.font.size = Pt(10)
        p_num.font.bold = True
        p_num.font.color.rgb = C_CYAN

    def draw_card(slide, left, top, width, height, border_color=C_CARD_BORDER, bg_color=C_CARD):
        card = slide.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, left, top, width, height)
        card.fill.solid()
        card.fill.fore_color.rgb = bg_color
        if border_color:
            card.line.color.rgb = border_color
            card.line.width = Pt(1.5)
        else:
            card.line.fill.background()
        return card

    add_card = draw_card

    # ==========================================
    # SLIDE 1: COVER
    # ==========================================
    s1 = prs.slides.add_slide(blank_layout)
    add_bg(s1)

    # Decorative accent bar
    bar = s1.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.8), Inches(1.3), Inches(0.12), Inches(4.5))
    bar.fill.solid()
    bar.fill.fore_color.rgb = C_CYAN
    bar.line.fill.background()

    tbox1 = s1.shapes.add_textbox(Inches(1.2), Inches(1.3), Inches(7.0), Inches(4.5))
    tf1 = tbox1.text_frame
    tf1.word_wrap = True
    tf1.margin_left = tf1.margin_right = tf1.margin_top = tf1.margin_bottom = 0

    p = tf1.paragraphs[0]
    p.text = "KARYA INOVASI TEKNOLOGI & MEDIA PEMBELAJARAN INTERAKTIF"
    p.font.bold = True
    p.font.size = Pt(12)
    p.font.color.rgb = C_GREEN

    p2 = tf1.add_paragraph()
    p2.text = "PACKET COURIER"
    p2.font.bold = True
    p2.font.size = Pt(44)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(8)

    p3 = tf1.add_paragraph()
    p3.text = "Pengembangan Game 2D Platformer Edukatif Berbasis Konsep Arsitektur Jaringan Komputer"
    p3.font.size = Pt(18)
    p3.font.bold = True
    p3.font.color.rgb = C_CYAN
    p3.space_before = Pt(8)

    p4 = tf1.add_paragraph()
    p4.text = "Sebuah karya game mandiri yang mentransformasikan konsep abstrak jaringan internet menjadi pengalaman bermain yang interaktif, menantang, dan mendidik bagi generasi muda."
    p4.font.size = Pt(13)
    p4.font.color.rgb = C_MUTED
    p4.space_before = Pt(16)

    p5 = tf1.add_paragraph()
    p5.text = "Engine: Unity 2D (C#)  •  Sasaran: Siswa Sekolah Menengah Pertama (SMP)  •  Status: Playable Prototype"
    p5.font.bold = True
    p5.font.size = Pt(11)
    p5.font.color.rgb = C_AMBER
    p5.space_before = Pt(22)

    # Hero Image Card
    img1 = "D:/unity/game-collab/artifacts/preview-1920.png"
    if os.path.exists(img1):
        add_card(s1, Inches(8.5), Inches(1.3), Inches(4.0), Inches(4.5), border_color=C_CYAN)
        s1.shapes.add_picture(img1, Inches(8.55), Inches(1.35), width=Inches(3.9))

    add_footer(s1, 1)

    # ==========================================
    # SLIDE 2: LATAR BELAKANG & TUJUAN
    # ==========================================
    s2 = prs.slides.add_slide(blank_layout)
    add_bg(s2)
    add_header(s2, "Latar Belakang & Urgensi", "Pentingnya Memahami Komunikasi Digital di Era Modern", "Mengapa konsep teknologi jaringan komputer penting dikenalkan sejak jenjang pendidikan menengah.", C_BLUE)

    cards_s2 = [
        ("KETERGANTUNGAN DIGITAL", "Peran Krusial Internet Sehari-hari", [
            "Generasi muda saat ini sangat akrab dengan layanan digital seperti media sosial, platform video, dan aplikasi edukasi online.",
            "Namun, sebagian besar pengguna belum memahami mekanisme dasar bagaimana data digital dapat terkirim dari satu perangkat ke perangkat lain."
        ], C_BLUE),
        ("TANTANGAN PEMBELAJARAN", "Konsep Teknis yang Kerap Dianggap Abstrak", [
            "Materi teknologi jaringan komputer sering kali dianggap sulit, sarat dengan istilah rumit (seperti protokol, IP address, enkripsi, dan firewall).",
            "Diperlukan jembatan pembelajaran yang mampu memvisualisasikan cara kerja jaringan dengan menyenangkan dan mudah dipahami."
        ], C_AMBER),
        ("SOLUSI MELALUI GAME", "Game sebagai Media Edukasi Interaktif", [
            "Video game bergenre precision platformer dimanfaatkan sebagai sarana belajar aktif berbasis simulasi (game-based learning).",
            "Pemain belajar secara natural melalui aturan main, rintangan, dan mekanisme yang terintegrasi secara proporsional."
        ], C_GREEN)
    ]

    card_w = Inches(3.64)
    card_gap = Inches(0.39)
    for i, (cat, title, paragraphs, col) in enumerate(cards_s2):
        cx = Inches(0.8) + i * (card_w + card_gap)
        cy = Inches(1.9)
        draw_card(s2, cx, cy, card_w, Inches(4.7), border_color=col)
        tb = s2.shapes.add_textbox(cx + Inches(0.2), cy + Inches(0.2), card_w - Inches(0.4), Inches(4.3))
        tf = tb.text_frame
        tf.word_wrap = True

        p = tf.paragraphs[0]
        p.text = cat
        p.font.bold = True
        p.font.size = Pt(11)
        p.font.color.rgb = col

        p2 = tf.add_paragraph()
        p2.text = title
        p2.font.bold = True
        p2.font.size = Pt(15)
        p2.font.color.rgb = C_WHITE
        p2.space_before = Pt(8)

        for text in paragraphs:
            p_p = tf.add_paragraph()
            p_p.text = text
            p_p.font.size = Pt(12)
            p_p.font.color.rgb = C_MUTED
            p_p.space_before = Pt(10)

    add_footer(s2, 2)

    # ==========================================
    # SLIDE 3: KONSEP DASAR & ANALOGI
    # ==========================================
    s3 = prs.slides.add_slide(blank_layout)
    add_bg(s3)
    add_header(s3, "Konsep Dasar & Premis Cerita", "Mengenal 'Paket Data' Melalui Analogi Pengiriman Surat Kilat", "Memahami cara kerja lalu lintas data internet dengan bahasa yang mudah dicerna oleh masyarakat awam.", C_CYAN)

    cards_s3 = [
        ("ANALOGI SISTEM PENGIRIMAN", "Internet Bekerja Seperti Sistem Pos Digital", [
            "Ketika seseorang mengirim pesan atau foto melalui ponsel, file tersebut dipecah menjadi unit-unit kecil yang disebut Paket Data (Data Packet).",
            "Paket-paket ini dikirimkan melalui kabel jaringan dan gelombang nirkabel secara berurutan hingga tiba di perangkat penerima."
        ], C_CYAN),
        ("PERAN DALAM PERMAINAN", "Karakter Utama: Packet-01", [
            "Pemain mengambil peran sebagai Packet-01, paket data pembawa kode pemulihan sistem (System Recovery Patch).",
            "Misi utama pemain adalah mengantarkan paket pemulihan ini ke Server Pusat guna menanggulangi kerusakan sistem akibat serangan siber."
        ], C_GREEN),
        ("TUJUAN PERMAINAN", "Menyelesaikan Jalur Transmisi Tepat Waktu", [
            "Pemain harus menavigasikan karakter melintasi berbagai segmen infrastruktur digital, menghindari hambatan, dan memastikan keutuhan data.",
            "Tantangan dirancang untuk menguji kecepatan bernalar serta koordinasi motorik pemain secara seimbang."
        ], C_AMBER)
    ]

    for i, (cat, title, paragraphs, col) in enumerate(cards_s3):
        cx = Inches(0.8) + i * (card_w + card_gap)
        cy = Inches(1.9)
        draw_card(s3, cx, cy, card_w, Inches(4.7), border_color=col)
        tb = s3.shapes.add_textbox(cx + Inches(0.2), cy + Inches(0.2), card_w - Inches(0.4), Inches(4.3))
        tf = tb.text_frame
        tf.word_wrap = True

        p = tf.paragraphs[0]
        p.text = cat
        p.font.bold = True
        p.font.size = Pt(11)
        p.font.color.rgb = col

        p2 = tf.add_paragraph()
        p2.text = title
        p2.font.bold = True
        p2.font.size = Pt(15)
        p2.font.color.rgb = C_WHITE
        p2.space_before = Pt(8)

        for text in paragraphs:
            p_p = tf.add_paragraph()
            p_p.text = text
            p_p.font.size = Pt(12)
            p_p.font.color.rgb = C_MUTED
            p_p.space_before = Pt(10)

    add_footer(s3, 3)

    # ==========================================
    # SLIDE 4: MEKANIK TTL
    # ==========================================
    s4 = prs.slides.add_slide(blank_layout)
    add_bg(s4)
    add_header(s4, "Mekanik Utama", "Sistem Time-To-Live (TTL): Waktu Operasional Sebagai Ketahanan Hidup", "Penggabungan aturan teknis jaringan komputer ke dalam formula inti permainan.", C_AMBER)

    draw_card(s4, Inches(0.8), Inches(1.9), Inches(5.66), Inches(4.7), border_color=C_AMBER)
    tb_l = s4.shapes.add_textbox(Inches(1.05), Inches(2.1), Inches(5.16), Inches(4.3))
    tf_l = tb_l.text_frame
    tf_l.word_wrap = True

    p = tf_l.paragraphs[0]
    p.text = "PRINSIP TEKNIS TTL PADA JARINGAN"
    p.font.bold = True
    p.font.size = Pt(12)
    p.font.color.rgb = C_AMBER

    p2 = tf_l.add_paragraph()
    p2.text = "Pengertian Konseptual Time-To-Live"
    p2.font.bold = True
    p2.font.size = Pt(16)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(6)

    items_ttl_formal = [
        "Definisi Nyata: Dalam protokol internet, Time-To-Live (TTL) adalah mekanisme pembatasan waktu atau jumlah lompatan (hop) agar paket data tidak berputar tanpa akhir di jaringan.",
        "Implementasi Game: Nilai TTL difungsikan langsung sebagai indikator stamina/ketahanan (Health Bar) karakter pemain. Tiap detik aktif, nilai TTL berkurang satu unit.",
        "Komponen Pemulihan: Di sepanjang lintasan, terdapat serpihan data (Packet Snippet) yang dapat diambil untuk memulihkan sebagian nilai TTL pemain.",
        "Konsekuensi: Kegagalan mencapai tujuan sebelum nilai TTL habis menyebabkan paket kedaluwarsa dan pemain harus mengulang dari titik pemeriksaan terdekat."
    ]
    for it in items_ttl_formal:
        p_it = tf_l.add_paragraph()
        p_it.text = f"•  {it}"
        p_it.font.size = Pt(11.5)
        p_it.font.color.rgb = C_MUTED
        p_it.space_before = Pt(10)

    draw_card(s4, Inches(6.86), Inches(1.9), Inches(5.66), Inches(4.7), border_color=C_CYAN)
    tb_r = s4.shapes.add_textbox(Inches(7.11), Inches(2.1), Inches(5.16), Inches(4.3))
    tf_r = tb_r.text_frame
    tf_r.word_wrap = True

    p = tf_r.paragraphs[0]
    p.text = "NILAI EDUKATIF & PENGALAMAN BERMAIN"
    p.font.bold = True
    p.font.size = Pt(12)
    p.font.color.rgb = C_CYAN

    p2 = tf_r.add_paragraph()
    p2.text = "Menumbuhkan Sikap Cepat & Terencana"
    p2.font.bold = True
    p2.font.size = Pt(16)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(6)

    items_benefit = [
        "Stimulasi Konsentrasi: Batas waktu dinamis melatih daya fokus pemain dalam membaca rute dan memperhitungkan langkah berikutnya secara efisien.",
        "Penguasaan Kontrol Presisi: Pemain didorong untuk mengoptimalkan kombinasi gerak dasar seperti akselerasi, lompatan ganda, dan luncuran terarah (dash).",
        "Pengenalan Konsep Efisiensi Jalur: Mengajarkan bahwa rute tercepat sering kali membutuhkan keterampilan mitigasi risiko yang lebih matang.",
        "Rasa Pencapaian Positif: Menyelesaikan level dengan batas waktu kritis memberikan kepuasan emosional dan apresiasi terhadap keandalan sistem digital."
    ]
    for it in items_benefit:
        p_it = tf_r.add_paragraph()
        p_it.text = f"✔  {it}"
        p_it.font.size = Pt(11.5)
        p_it.font.color.rgb = C_MUTED
        p_it.space_before = Pt(10)

    add_footer(s4, 4)

    # ==========================================
    # SLIDE 5: DUA MODE ENKRIPSI
    # ==========================================
    s5 = prs.slides.add_slide(blank_layout)
    add_bg(s5)
    add_header(s5, "Dinamika Keamanan Data", "Transmisi Terbuka (Plaintext) vs Transmisi Terenkripsi (Encrypted)", "Pengenalan prinsip dasar keamanan siber melalui keputusan taktis pergantian mode karakter.", C_GREEN)

    # Left: Plaintext
    draw_card(s5, Inches(0.8), Inches(1.9), Inches(5.66), Inches(4.7), border_color=C_CYAN)
    tb_pl = s5.shapes.add_textbox(Inches(1.05), Inches(2.1), Inches(5.16), Inches(4.3))
    tf_pl = tb_pl.text_frame
    tf_pl.word_wrap = True

    p = tf_pl.paragraphs[0]
    p.text = "MODE TRANSMISI TERBUKA (PLAINTEXT)"
    p.font.bold = True
    p.font.size = Pt(12)
    p.font.color.rgb = C_CYAN

    p2 = tf_pl.add_paragraph()
    p2.text = "Karakteristik Efisiensi & Kecepatan Maksimal"
    p2.font.bold = True
    p2.font.size = Pt(16)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(6)

    items_pl_formal = [
        "Konsep Teknis: Mengirim data dalam bentuk teks asli tanpa proses enkripsi tambahan, meminimalkan beban komputasi.",
        "Kecepatan Navigasi: Kecepatan bergerak meningkat sekitar 40% dan jangkauan luncuran (dash) mencapai jarak terjauh (7 unit).",
        "Efisiensi Energi: Penggunaan stamina per detik lebih rendah, memungkinkan manuver lari jarak jauh.",
        "Keterbatasan: Tidak memiliki proteksi terhadap pemindai berbahaya (laser sensor) dan menerima dampak penuh saat bersentuhan dengan musuh."
    ]
    for it in items_pl_formal:
        p_it = tf_pl.add_paragraph()
        p_it.text = f"•  {it}"
        p_it.font.size = Pt(11.5)
        p_it.font.color.rgb = C_MUTED
        p_it.space_before = Pt(10)

    # Right: Encrypted
    draw_card(s5, Inches(6.86), Inches(1.9), Inches(5.66), Inches(4.7), border_color=C_GREEN)
    tb_en = s5.shapes.add_textbox(Inches(7.11), Inches(2.1), Inches(5.16), Inches(4.3))
    tf_en = tb_en.text_frame
    tf_en.word_wrap = True

    p = tf_en.paragraphs[0]
    p.text = "MODE TRANSMISI TERENKRIPSI (ENCRYPTED)"
    p.font.bold = True
    p.font.size = Pt(12)
    p.font.color.rgb = C_GREEN

    p2 = tf_en.add_paragraph()
    p2.text = "Karakteristik Proteksi & Ketahanan Kriptografi"
    p2.font.bold = True
    p2.font.size = Pt(16)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(6)

    items_en_formal = [
        "Konsep Teknis: Melindungi muatan data melalui penyandian sandi (kriptografi), menjaga kerahasiaan saat melintasi jalur terbuka.",
        "Perisai Pengaman: Mengurangi dampak benturan dari rintangan dan menyerap sebagian serangan program jahat (malware).",
        "Otorisasi Akses: Menjadi syarat wajib untuk membuka dan melintasi gerbang transmisi khusus (seperti Port 443 / Port 22).",
        "Kompensasi: Massa karakter terasa lebih berat, kecepatan lari sedikit berkurang, dan jarak luncuran dash lebih pendek (5 unit)."
    ]
    for it in items_en_formal:
        p_it = tf_en.add_paragraph()
        p_it.text = f"•  {it}"
        p_it.font.size = Pt(11.5)
        p_it.font.color.rgb = C_MUTED
        p_it.space_before = Pt(10)

    add_footer(s5, 5)

    # ==========================================
    # SLIDE 6: RINTANGAN & FIREWALL
    # ==========================================
    s6 = prs.slides.add_slide(blank_layout)
    add_bg(s6)
    add_header(s6, "Interaksi Sistem & Pertahanan", "Gerbang Keamanan (Firewall Port) dan Penanganan Program Berbahaya", "Penyelarasan logika pertahanan jaringan komputer menjadi tantangan gameplay yang terstruktur.", C_RED)

    threats_formal = [
        ("GERBANG KEAMANAN (FIREWALL PORT)", "Penyaringan Akses Berdasarkan Otorisasi", [
            "Representasi dari port komunikasi jaringan: Port 80 (gerbang umum HTTP yang dapat diakses langsung) dan Port 443 (gerbang aman HTTPS).",
            "Pemain harus menyesuaikan mode enkripsi karakter sebelum mencapai gerbang agar dapat melewatinya dengan selamat."
        ], C_AMBER),
        ("SISTEM PERTAHANAN MANDIRI (MELEE SWING)", "Menetralisir Hambatan Menggunakan Tebasan Terarah", [
            "Karakter dibekali kemampuan tebasan energi terarah (Directional Attack) yang dapat diaktifkan melalui klik mouse.",
            "Fitur ini memungkinkan pemain membersihkan serpihan program jahat yang memblokir akses rute utama."
        ], C_CYAN),
        ("ENTITAS MALWARE PATROLI (CURSOR & ZOMBIE)", "Representasi Visual dari Infeksi Siber", [
            "Program berbahaya berpatroli di area transmisi tertentu dan mengejar karakter ketika memasuki jarak deteksi.",
            "Pemain dapat memilih antara menetralisir entitas tersebut atau menghindarinya dengan teknik manuver lompatan vertikal."
        ], C_RED),
        ("TURBULENSI LINGKUNGAN (FAN VORTEX)", "Faktor Fisik Pendingin Perangkat Keras", [
            "Simulasi hembusan kipas pendingin server yang menghasilkan arus dorong vertikal maupun horizontal.",
            "Melatih pemahaman pemain terhadap momentum fisik karakter saat berada di udara."
        ], C_GREEN)
    ]

    for i, (cat, title, lines, col) in enumerate(threats_formal):
        row = i // 2
        col_idx = i % 2
        cx = Inches(0.8) + col_idx * Inches(5.95)
        cy = Inches(1.9) + row * Inches(2.4)
        draw_card(s6, cx, cy, Inches(5.75), Inches(2.2), border_color=col)
        tb = s6.shapes.add_textbox(cx + Inches(0.2), cy + Inches(0.15), Inches(5.35), Inches(1.9))
        tf = tb.text_frame
        tf.word_wrap = True

        p = tf.paragraphs[0]
        p.text = cat
        p.font.bold = True
        p.font.size = Pt(10.5)
        p.font.color.rgb = col

        p2 = tf.add_paragraph()
        p2.text = title
        p2.font.bold = True
        p2.font.size = Pt(13)
        p2.font.color.rgb = C_WHITE
        p2.space_before = Pt(4)

        for l in lines:
            p_l = tf.add_paragraph()
            p_l.text = l
            p_l.font.size = Pt(11)
            p_l.font.color.rgb = C_MUTED
            p_l.space_before = Pt(6)

    add_footer(s6, 6)

    # ==========================================
    # SLIDE 7: 7 DUNIA JARINGAN
    # ==========================================
    s7 = prs.slides.add_slide(blank_layout)
    add_bg(s7)
    add_header(s7, "Struktur Desain Level", "Peta Progresi: 7 Lapisan Infrastruktur Jaringan Global", "Setiap babak merefleksikan tingkatan arsitektur teknologi informasi di dunia nyata.", C_BLUE)

    worlds_formal = [
        ("BABAK 1", "Localhost (PC Lokal)", "Mengenalkan dasar navigasi di lingkungan desktop komputer, direktori folder, dan Recycle Bin."),
        ("BABAK 2", "LAN & Switch Hub", "Memasuki perangkat router kantor, kabel ethernet, dan mekanik pembuka gerbang port enkripsi."),
        ("BABAK 3", "Fiber Optic Deep", "Infrastruktur kabel serat optik bawah laut dengan aliran data cepat dan checkpoint TCP Handshake."),
        ("BABAK 4", "Satellite Relay", "Stasiun transmisi satelit orbit bumi dengan karakteristik gravitasi rendah dan mitigasi packet loss."),
        ("BABAK 5-7", "Server Core & Security", "Menembus firewall skala enterprise, enkripsi anonimitas, hingga pusat pemrosesan server utama.")
    ]

    card_w7 = Inches(2.26)
    card_gap7 = Inches(0.1)
    for i, (b_tag, b_title, b_desc) in enumerate(worlds_formal):
        cx = Inches(0.8) + i * (card_w7 + Inches(0.12))
        cy = Inches(1.9)
        col = C_CYAN if i % 2 == 0 else C_BLUE
        draw_card(s7, cx, cy, card_w7, Inches(4.7), border_color=col)
        tb = s7.shapes.add_textbox(cx + Inches(0.15), cy + Inches(0.2), card_w7 - Inches(0.3), Inches(4.3))
        tf = tb.text_frame
        tf.word_wrap = True

        p = tf.paragraphs[0]
        p.text = b_tag
        p.font.bold = True
        p.font.size = Pt(11)
        p.font.color.rgb = col

        p2 = tf.add_paragraph()
        p2.text = b_title
        p2.font.bold = True
        p2.font.size = Pt(13)
        p2.font.color.rgb = C_WHITE
        p2.space_before = Pt(6)

        p3 = tf.add_paragraph()
        p3.text = b_desc
        p3.font.size = Pt(11)
        p3.font.color.rgb = C_MUTED
        p3.space_before = Pt(10)

    add_footer(s7, 7)

    # ==========================================
    # SLIDE 8: DOKUMENTASI SCREENSHOT
    # ==========================================
    s8 = prs.slides.add_slide(blank_layout)
    add_bg(s8)
    add_header(s8, "Dokumentasi Visual", "Tampilan Antarmuka dan Gameplay Aktual pada Unity Engine", "Visualisasi hasil implementasi rancangan antarmuka dan respons sistem secara langsung.", C_CYAN)

    img1 = "D:/unity/game-collab/artifacts/preview-1920.png"
    img2 = "D:/unity/game-collab/artifacts/floating-platforms-2560.png"

    if os.path.exists(img1):
        draw_card(s8, Inches(0.8), Inches(1.9), Inches(5.66), Inches(4.7), border_color=C_CYAN)
        s8.shapes.add_picture(img1, Inches(0.88), Inches(1.98), width=Inches(5.5), height=Inches(3.0))

        tb_c1 = s8.shapes.add_textbox(Inches(0.88), Inches(5.1), Inches(5.5), Inches(1.4))
        tf_c1 = tb_c1.text_frame
        tf_c1.word_wrap = True
        p = tf_c1.paragraphs[0]
        p.text = "Antarmuka Telemetri (HUD) dan Aksi Pertahanan"
        p.font.bold = True
        p.font.size = Pt(13)
        p.font.color.rgb = C_CYAN
        p2 = tf_c1.add_paragraph()
        p2.text = "Menampilkan indikator batas waktu (TTL bar), stamina luncuran, dan mekanisme pertahanan karakter saat menghadapi entitas musuh di lintasan transmisi."
        p2.font.size = Pt(11)
        p2.font.color.rgb = C_MUTED
        p2.space_before = Pt(4)

    if os.path.exists(img2):
        draw_card(s8, Inches(6.86), Inches(1.9), Inches(5.66), Inches(4.7), border_color=C_GREEN)
        s8.shapes.add_picture(img2, Inches(6.94), Inches(1.98), width=Inches(5.5), height=Inches(3.0))

        tb_c2 = s8.shapes.add_textbox(Inches(6.94), Inches(5.1), Inches(5.5), Inches(1.4))
        tf_c2 = tb_c2.text_frame
        tf_c2.word_wrap = True
        p = tf_c2.paragraphs[0]
        p.text = "Navigasi Platform Vertikal & Titik Pemeriksaan"
        p.font.bold = True
        p.font.size = Pt(13)
        p.font.color.rgb = C_GREEN
        p2 = tf_c2.add_paragraph()
        p2.text = "Lintasan platform bertingkat dengan variasi ketinggian elevasi terkalibrasi, dilengkapi sistem penyimpanan progres (TCP Handshake Checkpoint)."
        p2.font.size = Pt(11)
        p2.font.color.rgb = C_MUTED
        p2.space_before = Pt(4)

    add_footer(s8, 8)

    # ==========================================
    # SLIDE 9: HUBUNGAN DENGAN KURIKULUM SMP
    # ==========================================
    s9 = prs.slides.add_slide(blank_layout)
    add_bg(s9)
    add_header(s9, "Relevansi Kurikulum Sekolah", "Integrasi Mata Pelajaran SMP dalam Pengembangan Game", "Bagaimana teori akademik sains dan matematika diterapkan secara konkret dalam pembuatan perangkat lunak.", C_AMBER)

    curriculum_points = [
        ("MATEMATIKA: KOORDINAT KARTESIUS", "Penentuan Posisi Objek dalam Ruang 2D", [
            "Penerapan sumbu absis (X) dan ordinat (Y) digunakan untuk mengatur posisi platform, lintasan gerak musuh, dan deteksi benturan (collision bounding box).",
            "Konsep vektor digunakan untuk menghitung arah pantulan lompatan dan dorongan gaya angin."
        ], C_CYAN),
        ("ILMU PENGETAHUAN ALAM: FISIKA GERAK", "Kecepatan, Percepatan, dan Gravitasi", [
            "Karakteristik gerak lurus berubah beraturan (GLBB) diaplikasikan pada kurva gravitasi karakter saat melompat dan mendarat.",
            "Simulasi inersia dan massa membedakan sensasi pengendalian antara mode transmisi terbuka dan terenkripsi."
        ], C_GREEN),
        ("INFORMATIKA: LOGIKA PEMROGRAMAN", "Struktur Algoritma & Percabangan Kondisi", [
            "Implementasi bahasa pemrograman C# berbasis logika IF-ELSE (misal: 'Jika karakter dalam mode terenkripsi, maka izinkan melewati gerbang 443').",
            "Mengenalkan siswa pada konsep pemecahan masalah komputasional (computational thinking)."
        ], C_AMBER),
        ("SENI BUDAYA & LITERASI DIGITAL", "Desain Visual & Penyampaian Pesan", [
            "Pengolahan grafis berbasis pixel art dan estetika cyberpunk mengasah keterampilan komposisi warna dan kepekaan tata panggung.",
            "Penyusunan alur cerita membangun literasi naratif yang memperkaya pengalaman berteknologi."
        ], C_BLUE)
    ]

    for i, (cat, title, lines, col) in enumerate(curriculum_points):
        row = i // 2
        col_idx = i % 2
        cx = Inches(0.8) + col_idx * Inches(5.95)
        cy = Inches(1.9) + row * Inches(2.4)
        draw_card(s9, cx, cy, Inches(5.75), Inches(2.2), border_color=col)
        tb = s9.shapes.add_textbox(cx + Inches(0.2), cy + Inches(0.15), Inches(5.35), Inches(1.9))
        tf = tb.text_frame
        tf.word_wrap = True

        p = tf.paragraphs[0]
        p.text = cat
        p.font.bold = True
        p.font.size = Pt(10.5)
        p.font.color.rgb = col

        p2 = tf.add_paragraph()
        p2.text = title
        p2.font.bold = True
        p2.font.size = Pt(13)
        p2.font.color.rgb = C_WHITE
        p2.space_before = Pt(4)

        for l in lines:
            p_l = tf.add_paragraph()
            p_l.text = l
            p_l.font.size = Pt(11)
            p_l.font.color.rgb = C_MUTED
            p_l.space_before = Pt(6)

    add_footer(s9, 9)

    # ==========================================
    # SLIDE 10: STATUS & UJI COBA DI BOOTH
    # ==========================================
    s10 = prs.slides.add_slide(blank_layout)
    add_bg(s10)
    add_header(s10, "Status Kesiapan & Demonstrasi", "Uji Coba Langsung di Stan Pameran: Playable Vertical Slice", "Memberikan kesempatan bagi siswa dan dewan guru untuk mengevaluasi responsivitas game secara langsung.", C_GREEN)

    # Left: Kesiapan Teknis
    draw_card(s10, Inches(0.8), Inches(1.9), Inches(5.66), Inches(4.7), border_color=C_GREEN)
    tb_t = s10.shapes.add_textbox(Inches(1.05), Inches(2.1), Inches(5.16), Inches(4.3))
    tf_t = tb_t.text_frame
    tf_t.word_wrap = True

    p = tf_t.paragraphs[0]
    p.text = "SPESIFIKASI PROTOTIPE YANG TERSEDIA"
    p.font.bold = True
    p.font.size = Pt(12)
    p.font.color.rgb = C_GREEN

    p2 = tf_t.add_paragraph()
    p2.text = "Fitur Permainan yang Siap Diuji"
    p2.font.bold = True
    p2.font.size = Pt(16)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(6)

    items_ready = [
        "Cakupan Konten: 17 segmen level lengkap pada Babak 1 hingga Babak 4 telah teruji dan dapat dimainkan.",
        "Mekanisme Navigasi Lengkap: Berjalan, berlari (sprint), lompatan dinding (wall-jump), lompatan ganda, dan luncuran (dash).",
        "Sistem Respon Input: Dilengkapi input buffering dan toleransi lompatan (coyote time) untuk menjamin kelancaran pengendalian.",
        "Kompatibilitas Antarmuka: Mendukung pengoperasian menggunakan keyboard komputer maupun gamepad controller eksternal."
    ]
    for it in items_ready:
        p_it = tf_t.add_paragraph()
        p_it.text = f"✔  {it}"
        p_it.font.size = Pt(11.5)
        p_it.font.color.rgb = C_MUTED
        p_it.space_before = Pt(10)

    # Right: Skema Pengendalian & Undangan
    draw_card(s10, Inches(6.86), Inches(1.9), Inches(5.66), Inches(4.7), border_color=C_CYAN)
    tb_c = s10.shapes.add_textbox(Inches(7.11), Inches(2.1), Inches(5.16), Inches(4.3))
    tf_c = tb_c.text_frame
    tf_c.word_wrap = True

    p = tf_c.paragraphs[0]
    p.text = "PANDUAN KONTROL PENGGUNA"
    p.font.bold = True
    p.font.size = Pt(12)
    p.font.color.rgb = C_CYAN

    p2 = tf_c.add_paragraph()
    p2.text = "Skema Tombol Keyboard Standar"
    p2.font.bold = True
    p2.font.size = Pt(16)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(6)

    controls_formal = [
        "Tombol A / D (atau Tombol Panah): Menggerakkan karakter ke kiri dan ke kanan.",
        "Tombol Spasi: Melakukan lompatan dasar, lompatan ganda di udara, atau memanjat dinding.",
        "Tombol Left Ctrl: Melakukan luncuran cepat (dash) 8 arah melintasi rintangan dan jurang.",
        "Tombol Klik Kiri Mouse: Mengayunkan tebasan energi untuk menyingkirkan program jahat.",
        "Tombol Left Alt: Mengganti mode transmisi antara Plaintext dan Encrypted secara instan."
    ]
    for c_item in controls_formal:
        p_c = tf_c.add_paragraph()
        p_c.text = f"•  {c_item}"
        p_c.font.size = Pt(11)
        p_c.font.color.rgb = C_MUTED
        p_c.space_before = Pt(8)

    add_footer(s10, 10)

    # ==========================================
    # SLIDE 11: KESIMPULAN & PENUTUP
    # ==========================================
    s11 = prs.slides.add_slide(blank_layout)
    add_bg(s11)

    c_box = add_card(s11, Inches(1.2), Inches(1.2), Inches(10.933), Inches(5.2), border_color=C_CYAN)
    tb_close = s11.shapes.add_textbox(Inches(1.5), Inches(1.5), Inches(10.333), Inches(4.6))
    tf_close = tb_close.text_frame
    tf_close.word_wrap = True

    p = tf_close.paragraphs[0]
    p.alignment = PP_ALIGN.CENTER
    p.text = "KESIMPULAN DAN SESI DISKUSI"
    p.font.bold = True
    p.font.size = Pt(13)
    p.font.color.rgb = C_GREEN

    p2 = tf_close.add_paragraph()
    p2.alignment = PP_ALIGN.CENTER
    p2.text = "Mendorong Generasi Muda Menjadi Kreator Teknologi"
    p2.font.bold = True
    p2.font.size = Pt(28)
    p2.font.color.rgb = C_WHITE
    p2.space_before = Pt(8)

    p3 = tf_close.add_paragraph()
    p3.alignment = PP_ALIGN.CENTER
    p3.text = "Game Packet Courier membuktikan bahwa media interaktif dapat menjadi sarana edukatif yang efektif untuk memperkenalkan arsitektur teknologi informasi secara intuitif dan kontekstual."
    p3.font.size = Pt(14)
    p3.font.color.rgb = C_MUTED
    p3.space_before = Pt(14)

    p4 = tf_close.add_paragraph()
    p4.alignment = PP_ALIGN.CENTER
    p4.text = "Kami mengundang Bapak/Ibu Dewan Guru serta rekan-rekan siswa SMP Negeri untuk menyampaikan pertanyaan, memberikan saran, dan mencoba langsung demonstrasi permainan di stan pameran kami."
    p4.font.size = Pt(13)
    p4.font.color.rgb = C_MUTED
    p4.space_before = Pt(10)

    p5 = tf_close.add_paragraph()
    p5.alignment = PP_ALIGN.CENTER
    p5.text = "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
    p5.font.size = Pt(11)
    p5.font.color.rgb = C_CARD_BORDER
    p5.space_before = Pt(18)

    p6 = tf_close.add_paragraph()
    p6.alignment = PP_ALIGN.CENTER
    p6.text = "Terima Kasih Atas Perhatian Bapak/Ibu Guru dan Rekan-Rekan Siswa  •  Sesi Tanya Jawab Dibuka"
    p6.font.bold = True
    p6.font.size = Pt(14)
    p6.font.color.rgb = C_CYAN
    p6.space_before = Pt(12)

    add_footer(s11, 11)

    dest_unity = "D:/unity/game-collab/Packet_Courier_Presentasi_Formal.pptx"
    dest_desktop = "C:/Users/khaleefa/Desktop/Packet_Courier_Presentasi_Formal.pptx"

    prs.save(dest_unity)
    prs.save(dest_desktop)
    print(f"Formal PPTX saved to {dest_unity} and {dest_desktop}")

if __name__ == "__main__":
    create_formal_presentation()
