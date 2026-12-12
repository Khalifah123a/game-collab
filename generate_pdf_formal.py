import os
from reportlab.lib.colors import HexColor
from reportlab.pdfgen import canvas
from reportlab.lib.utils import ImageReader

# Widescreen 16:9 (960 x 540 pt)
PAGE_WIDTH = 960
PAGE_HEIGHT = 540

# Palet Warna Formal Edukatif / Professional Dark Slate
C_BG = HexColor("#0C121E")
C_CARD = HexColor("#141D30")
C_CARD_BORDER = HexColor("#283A58")
C_CYAN = HexColor("#00D2FF")
C_BLUE = HexColor("#468CFF")
C_GREEN = HexColor("#00D782")
C_AMBER = HexColor("#F5AA19")
C_RED = HexColor("#F0465F")
C_WHITE = HexColor("#FFFFFF")
C_MUTED = HexColor("#A0B2CC")
C_SUBTLE = HexColor("#647896")

def draw_header(c, category_text, title_text, subtitle_text, accent_color=C_CYAN):
    c.setFont("Helvetica-Bold", 10)
    c.setFillColor(accent_color)
    c.drawString(48, PAGE_HEIGHT - 38, category_text.upper())

    c.setFont("Helvetica-Bold", 21)
    c.setFillColor(C_WHITE)
    c.drawString(48, PAGE_HEIGHT - 64, title_text)

    if subtitle_text:
        c.setFont("Helvetica", 10.5)
        c.setFillColor(C_MUTED)
        c.drawString(48, PAGE_HEIGHT - 82, subtitle_text)

def draw_footer(c, current_slide, total_slides=11):
    c.setFont("Helvetica", 9)
    c.setFillColor(C_SUBTLE)
    c.drawString(48, 22, "PACKET COURIER  |  Karya Inovasi Game Edukatif Teknologi Informasi  •  Tingkat SMP")

    c.setFont("Helvetica-Bold", 9)
    c.setFillColor(C_CYAN)
    page_str = f"{current_slide:02d} / {total_slides:02d}"
    c.drawRightString(PAGE_WIDTH - 48, 22, page_str)

def draw_card(c, x, y, w, h, border_color=C_CARD_BORDER, fill_color=C_CARD, top_accent=None):
    c.setFillColor(fill_color)
    c.setStrokeColor(border_color)
    c.setLineWidth(1.5)
    c.roundRect(x, y, w, h, 6, fill=1, stroke=1)

    if top_accent:
        c.setFillColor(top_accent)
        c.roundRect(x, y + h - 3, w, 3, 1, fill=1, stroke=0)

def draw_wrapped_text(c, text, x, y, max_width_chars, line_spacing=16, font_name="Helvetica", font_size=10, font_color=C_MUTED):
    c.setFont(font_name, font_size)
    c.setFillColor(font_color)
    words = text.split(" ")
    lines = []
    cur = ""
    for w in words:
        if len(cur + " " + w) <= max_width_chars:
            cur += (" " if cur else "") + w
        else:
            lines.append(cur)
            cur = w
    if cur:
        lines.append(cur)

    cur_y = y
    for l in lines:
        c.drawString(x, cur_y, l)
        cur_y -= line_spacing
    return cur_y

def build_formal_pdf():
    main_pdf = "D:/unity/game-collab/Packet_Courier_Presentasi_Formal.pdf"
    desktop_pdf = "C:/Users/khaleefa/Desktop/Packet_Courier_Presentasi_Formal.pdf"

    c = canvas.Canvas(main_pdf, pagesize=(PAGE_WIDTH, PAGE_HEIGHT))

    img_preview = "D:/unity/game-collab/artifacts/preview-1920.png"
    img_platforms = "D:/unity/game-collab/artifacts/floating-platforms-2560.png"

    # ==========================================
    # SLIDE 1: COVER
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)

    c.setFillColor(C_CYAN)
    c.rect(48, 110, 8, 320, fill=1, stroke=0)

    c.setFont("Helvetica-Bold", 11)
    c.setFillColor(C_GREEN)
    c.drawString(70, 410, "KARYA INOVASI TEKNOLOGI & MEDIA PEMBELAJARAN INTERAKTIF")

    c.setFont("Helvetica-Bold", 34)
    c.setFillColor(C_WHITE)
    c.drawString(70, 362, "PACKET COURIER")

    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_CYAN)
    c.drawString(70, 330, "Pengembangan Game 2D Platformer Edukatif Berbasis Konsep Arsitektur Jaringan")

    c.setFont("Helvetica", 11)
    c.setFillColor(C_MUTED)
    c.drawString(70, 288, "Sebuah karya game mandiri yang mentransformasikan konsep abstrak jaringan komputer")
    c.drawString(70, 270, "menjadi media pembelajaran interaktif yang menantang dan mendidik bagi siswa.")

    chip_y = 205
    c.setFillColor(HexColor("#1A253C"))
    c.setStrokeColor(HexColor("#00D2FF"))
    c.setLineWidth(1)
    c.roundRect(70, chip_y, 160, 28, 5, fill=1, stroke=1)
    c.roundRect(240, chip_y, 185, 28, 5, fill=1, stroke=1)
    c.roundRect(435, chip_y, 140, 28, 5, fill=1, stroke=1)

    c.setFont("Helvetica-Bold", 9)
    c.setFillColor(C_CYAN)
    c.drawString(82, chip_y + 9, "⚙️ Engine: Unity 2D (C#)")
    c.drawString(250, chip_y + 9, "🎯 Sasaran: Siswa Jenjang SMP")
    c.drawString(445, chip_y + 9, "🎮 Playable Prototype")

    if os.path.exists(img_preview):
        draw_card(c, 600, 110, 312, 320, border_color=C_CYAN)
        c.drawImage(img_preview, 606, 116, width=300, height=308, preserveAspectRatio=True)

    draw_footer(c, 1)
    c.showPage()

    # ==========================================
    # SLIDE 2: LATAR BELAKANG & URGENSI
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "Latar Belakang & Urgensi Masalah", "Pentingnya Memahami Komunikasi Digital di Era Modern", "Mengapa konsep teknologi jaringan komputer penting dikenalkan sejak jenjang pendidikan menengah.", C_BLUE)

    cards_s2 = [
        ("KETERGANTUNGAN DIGITAL", "Peran Krusial Internet Sehari-hari", [
            "Generasi muda saat ini sangat akrab dengan layanan digital seperti media sosial, platform streaming, dan aplikasi belajar online.",
            "Namun, sebagian besar pengguna belum memahami mekanisme dasar bagaimana data digital dapat berpindah antarperangkat."
        ], C_BLUE),
        ("TANTANGAN PEMBELAJARAN", "Konsep Teknis yang Dianggap Rumit", [
            "Materi teknologi jaringan komputer sering dianggap abstrak dan sarat istilah sulit (seperti protokol, IP address, enkripsi, dan firewall).",
            "Dibutuhkan sarana visualisasi yang mampu menjembatani teori teknis menjadi pengalaman belajar yang menyenangkan."
        ], C_AMBER),
        ("SOLUSI INOVASI", "Game sebagai Media Belajar Interaktif", [
            "Video game bergenre precision platformer dimanfaatkan sebagai sarana simulasi edukatif yang melatih nalar dan ketangkasan.",
            "Pemain memahami logika komunikasi data secara alami melalui aturan main dan rintangan di dalam permainan."
        ], C_GREEN)
    ]

    card_w = 272
    card_gap = 24
    for i, (cat, title, paragraphs, col) in enumerate(cards_s2):
        cx = 48 + i * (card_w + card_gap)
        cy = 55
        draw_card(c, cx, cy, card_w, 385, border_color=col, top_accent=col)

        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(col)
        c.drawString(cx + 16, cy + 355, cat)

        c.setFont("Helvetica-Bold", 12.5)
        c.setFillColor(C_WHITE)
        c.drawString(cx + 16, cy + 332, title)

        cur_y = cy + 295
        for p_text in paragraphs:
            cur_y = draw_wrapped_text(c, p_text, cx + 16, cur_y, max_width_chars=36, line_spacing=15, font_size=9.5)
            cur_y -= 8

    draw_footer(c, 2)
    c.showPage()

    # ==========================================
    # SLIDE 3: KONSEP DASAR PAKET DATA
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "Konsep Dasar & Premis Cerita", "Mengenal 'Paket Data' Melalui Analogi Pengiriman Surat Kilat", "Memahami cara kerja lalu lintas data internet dengan bahasa yang mudah dicerna oleh masyarakat awam.", C_CYAN)

    cards_s3 = [
        ("ANALOGI SISTEM PENGIRIMAN", "Internet Bekerja Seperti Sistem Pos Digital", [
            "Ketika seseorang mengirim pesan atau foto melalui ponsel, file tersebut dipecah menjadi unit-unit kecil yang disebut Paket Data (Data Packet).",
            "Paket-paket ini dikirimkan melalui kabel jaringan dan gelombang nirkabel secara berurutan hingga tiba di perangkat penerima."
        ], C_CYAN),
        ("PERAN DALAM PERMAINAN", "Karakter Utama: Packet-01", [
            "Pemain mengambil peran sebagai Packet-01, paket data pembawa kode pemulihan sistem (System Recovery Patch).",
            "Misi utama pemain adalah mengantarkan paket pemulihan ini ke Server Pusat guna menanggulangi kerusakan akibat infeksi siber."
        ], C_GREEN),
        ("TUJUAN PERMAINAN", "Menyelesaikan Jalur Transmisi Tepat Waktu", [
            "Pemain harus menavigasikan karakter melintasi berbagai segmen infrastruktur digital, menghindari hambatan, dan memastikan keutuhan data.",
            "Tantangan dirancang untuk menguji kecepatan bernalar serta koordinasi motorik pemain secara seimbang."
        ], C_AMBER)
    ]

    for i, (cat, title, paragraphs, col) in enumerate(cards_s3):
        cx = 48 + i * (card_w + card_gap)
        cy = 55
        draw_card(c, cx, cy, card_w, 385, border_color=col, top_accent=col)

        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(col)
        c.drawString(cx + 16, cy + 355, cat)

        c.setFont("Helvetica-Bold", 12.5)
        c.setFillColor(C_WHITE)
        c.drawString(cx + 16, cy + 332, title)

        cur_y = cy + 295
        for p_text in paragraphs:
            cur_y = draw_wrapped_text(c, p_text, cx + 16, cur_y, max_width_chars=36, line_spacing=15, font_size=9.5)
            cur_y -= 8

    draw_footer(c, 3)
    c.showPage()

    # ==========================================
    # SLIDE 4: MEKANIK TTL
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "Mekanik Utama Permainan", "Sistem Time-To-Live (TTL): Waktu Operasional Sebagai Ketahanan Hidup", "Penggabungan aturan teknis jaringan komputer ke dalam formula inti permainan.", C_AMBER)

    draw_card(c, 48, 55, 415, 385, border_color=C_AMBER, top_accent=C_AMBER)
    c.setFont("Helvetica-Bold", 11)
    c.setFillColor(C_AMBER)
    c.drawString(68, 408, "PRINSIP TEKNIS TTL PADA JARINGAN")
    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_WHITE)
    c.drawString(68, 386, "Pengertian Konseptual Time-To-Live")

    ttl_points = [
        ("• Definisi Nyata:", "Dalam protokol internet, Time-To-Live (TTL) adalah mekanisme pembatasan waktu agar paket tidak berputar tanpa akhir di jaringan."),
        ("• Implementasi Game:", "Nilai TTL difungsikan langsung sebagai indikator ketahanan (Health Bar). Setiap detik aktif, nilai TTL berkurang 1 unit."),
        ("• Komponen Pemulihan:", "Pemain dapat mengumpulkan serpihan data (Packet Snippet) di lintasan untuk menambah cadangan waktu hidup paket."),
        ("• Konsekuensi:", "Kegagalan mencapai tujuan sebelum waktu TTL habis menyebabkan paket kedaluwarsa dan pemain harus mengulang dari checkpoint.")
    ]
    cur_y = 350
    for header, desc in ttl_points:
        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(C_WHITE)
        c.drawString(68, cur_y, header)
        cur_y -= 14
        cur_y = draw_wrapped_text(c, desc, 80, cur_y, max_width_chars=54, line_spacing=14, font_size=9.5)
        cur_y -= 8

    draw_card(c, 497, 55, 415, 385, border_color=C_CYAN, top_accent=C_CYAN)
    c.setFont("Helvetica-Bold", 11)
    c.setFillColor(C_CYAN)
    c.drawString(517, 408, "NILAI EDUKATIF & PENGALAMAN BERMAIN")
    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_WHITE)
    c.drawString(517, 386, "Menumbuhkan Sikap Cepat & Terencana")

    benefits = [
        ("✔ Stimulasi Konsentrasi:", "Batas waktu dinamis melatih daya fokus pemain dalam membaca rute dan memperhitungkan langkah berikutnya secara efisien."),
        ("✔ Penguasaan Kontrol Presisi:", "Pemain didorong mengoptimalkan kombinasi gerak dasar seperti akselerasi lari, lompatan ganda, dan luncuran terarah (dash)."),
        ("✔ Pengenalan Konsep Efisiensi:", "Mengajarkan bahwa rute tercepat sering kali menuntut keterampilan manajemen risiko yang lebih matang."),
        ("✔ Kepuasan Emosional Positif:", "Menyelesaikan level pada batas waktu kritis memberikan apresiasi nyata terhadap keandalan infrastruktur komunikasi digital.")
    ]
    cur_y = 350
    for header, desc in benefits:
        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(C_CYAN)
        c.drawString(517, cur_y, header)
        cur_y -= 14
        cur_y = draw_wrapped_text(c, desc, 529, cur_y, max_width_chars=54, line_spacing=14, font_size=9.5)
        cur_y -= 8

    draw_footer(c, 4)
    c.showPage()

    # ==========================================
    # SLIDE 5: ENKRIPSI PLAINTEXT VS ENCRYPTED
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "Dinamika Keamanan Data", "Transmisi Terbuka (Plaintext) vs Transmisi Terenkripsi (Encrypted)", "Pengenalan prinsip dasar keamanan siber melalui keputusan taktis pergantian mode karakter.", C_GREEN)

    draw_card(c, 48, 55, 415, 385, border_color=C_CYAN, top_accent=C_CYAN)
    c.setFont("Helvetica-Bold", 11)
    c.setFillColor(C_CYAN)
    c.drawString(68, 408, "MODE TRANSMISI TERBUKA (PLAINTEXT)")
    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_WHITE)
    c.drawString(68, 386, "Karakteristik Kecepatan Maksimal")

    pl_points = [
        ("• Konsep Teknis:", "Mengirim data dalam bentuk teks asli tanpa enkripsi tambahan, meminimalkan beban komputasi perangkat."),
        ("• Kecepatan Navigasi:", "Kecepatan gerak meningkat sekitar 40% dan jangkauan luncuran (dash) mencapai jarak terjauh (7 unit)."),
        ("• Efisiensi Energi:", "Konsumsi stamina per detik lebih rendah, memungkinkan manuver lari jarak jauh secara konstan."),
        ("• Keterbatasan:", "Tidak memiliki perisai pelindung; rentan terhadap pemindai sensor berbahaya dan menerima damage penuh jika terkena musuh.")
    ]
    cur_y = 350
    for h, d in pl_points:
        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(C_WHITE)
        c.drawString(68, cur_y, h)
        cur_y -= 14
        cur_y = draw_wrapped_text(c, d, 80, cur_y, max_width_chars=54, line_spacing=14, font_size=9.5)
        cur_y -= 8

    draw_card(c, 497, 55, 415, 385, border_color=C_GREEN, top_accent=C_GREEN)
    c.setFont("Helvetica-Bold", 11)
    c.setFillColor(C_GREEN)
    c.drawString(517, 408, "MODE TRANSMISI TERENKRIPSI (ENCRYPTED)")
    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_WHITE)
    c.drawString(517, 386, "Karakteristik Proteksi Kriptografi")

    en_points = [
        ("• Konsep Teknis:", "Melindungi muatan data dengan penyandian kriptografi, menjaga integritas dan kerahasiaan saat melintasi jalur umum."),
        ("• Perisai Pengaman:", "Mampu menyerap sebagian serangan program jahat dan meredam dampak benturan bahaya lingkungan."),
        ("• Otorisasi Akses:", "Menjadi syarat mutlak untuk membuka dan melintasi gerbang transmisi aman (seperti Port 443 HTTPS / Port 22 SSH)."),
        ("• Kompensasi Gerak:", "Massa karakter terasa lebih berat, kecepatan lari berkurang, dan jarak luncuran dash menjadi lebih pendek (5 unit).")
    ]
    cur_y = 350
    for h, d in en_points:
        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(C_GREEN)
        c.drawString(517, cur_y, h)
        cur_y -= 14
        cur_y = draw_wrapped_text(c, d, 529, cur_y, max_width_chars=54, line_spacing=14, font_size=9.5)
        cur_y -= 8

    draw_footer(c, 5)
    c.showPage()

    # ==========================================
    # SLIDE 6: RINTANGAN & FIREWALL
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "Interaksi Sistem & Pertahanan", "Gerbang Keamanan (Firewall Port) dan Penanganan Program Berbahaya", "Penyelarasan logika pertahanan jaringan komputer menjadi tantangan gameplay yang terstruktur.", C_RED)

    threats_formal = [
        ("GERBANG KEAMANAN (FIREWALL PORT)", "Penyaringan Akses Berdasarkan Otorisasi", [
            "Representasi port komunikasi: Port 80 (gerbang umum HTTP) dan Port 443 (gerbang aman terenkripsi HTTPS).",
            "Pemain harus mengaktifkan mode enkripsi sebelum mencapai gerbang agar dapat melewatinya dengan selamat."
        ], C_AMBER),
        ("SISTEM PERTAHANAN (MELEE SWING)", "Menetralisir Hambatan Menggunakan Tebasan Terarah", [
            "Karakter dibekali kemampuan tebasan energi terarah (Directional Attack) yang diaktifkan melalui klik mouse.",
            "Fitur ini memungkinkan pemain membersihkan serpihan program jahat yang memblokir akses jalur utama."
        ], C_CYAN),
        ("ENTITAS MALWARE PATROLI (CURSOR & ZOMBIE)", "Representasi Visual dari Infeksi Siber", [
            "Program berbahaya berpatroli di area transmisi tertentu dan mengejar karakter saat memasuki jarak deteksi.",
            "Pemain dapat memilih antara menetralisir entitas tersebut atau menghindarinya dengan manuver lompatan vertikal."
        ], C_RED),
        ("TURBULENSI LINGKUNGAN (FAN VORTEX)", "Faktor Fisik Pendingin Perangkat Keras", [
            "Simulasi hembusan kipas pendingin server yang menghasilkan arus dorong vertikal maupun horizontal.",
            "Melatih pemahaman pemain terhadap momentum fisik karakter saat bermanuver di udara."
        ], C_GREEN)
    ]

    for i, (cat, title, lines, col) in enumerate(threats_formal):
        row = i // 2
        col_idx = i % 2
        cx = 48 + col_idx * 449
        cy = 250 - row * 185
        draw_card(c, cx, cy, 415, 165, border_color=col, top_accent=col)

        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(col)
        c.drawString(cx + 16, cy + 138, cat)

        c.setFont("Helvetica-Bold", 12)
        c.setFillColor(C_WHITE)
        c.drawString(cx + 16, cy + 120, title)

        cur_y = cy + 96
        for l in lines:
            cur_y = draw_wrapped_text(c, l, cx + 16, cur_y, max_width_chars=55, line_spacing=14, font_size=9)
            cur_y -= 4

    draw_footer(c, 6)
    c.showPage()

    # ==========================================
    # SLIDE 7: 7 DUNIA JARINGAN
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "Struktur Desain Level", "Peta Progresi: 7 Lapisan Infrastruktur Jaringan Global", "Setiap babak merefleksikan tingkatan arsitektur teknologi informasi di dunia nyata.", C_BLUE)

    worlds_formal = [
        ("BABAK 1", "Localhost (PC Lokal)", "Mengenalkan dasar navigasi di lingkungan desktop komputer, direktori file, dan Recycle Bin."),
        ("BABAK 2", "LAN & Switch Hub", "Memasuki perangkat router kantor, kabel ethernet, dan mekanik pembuka gerbang port enkripsi."),
        ("BABAK 3", "Fiber Optic Deep", "Infrastruktur kabel optik bawah laut dengan aliran data cepat dan checkpoint TCP Handshake."),
        ("BABAK 4", "Satellite Relay", "Stasiun transmisi satelit orbit bumi dengan karakteristik gravitasi rendah dan mitigasi packet loss."),
        ("BABAK 5-7", "Server Core & Security", "Menembus firewall skala besar, enkripsi anonimitas, hingga pusat pemrosesan server utama.")
    ]

    w_card = 160
    w_gap = 16
    for i, (b_tag, b_title, b_desc) in enumerate(worlds_formal):
        cx = 48 + i * (w_card + w_gap)
        cy = 55
        col = C_CYAN if i % 2 == 0 else C_BLUE
        draw_card(c, cx, cy, w_card, 385, border_color=col, top_accent=col)

        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(col)
        c.drawString(cx + 12, cy + 355, b_tag)

        c.setFont("Helvetica-Bold", 12)
        c.setFillColor(C_WHITE)
        c.drawString(cx + 12, cy + 332, b_title)

        draw_wrapped_text(c, b_desc, cx + 12, cy + 295, max_width_chars=22, line_spacing=15, font_size=9)

    draw_footer(c, 7)
    c.showPage()

    # ==========================================
    # SLIDE 8: DOKUMENTASI VISUAL GAMEPLAY
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "Dokumentasi Visual", "Tampilan Antarmuka dan Gameplay Aktual pada Unity Engine", "Visualisasi hasil implementasi rancangan antarmuka dan respons sistem secara langsung.", C_CYAN)

    if os.path.exists(img_preview):
        draw_card(c, 48, 55, 415, 385, border_color=C_CYAN)
        c.drawImage(img_preview, 54, 150, width=403, height=225, preserveAspectRatio=True)
        c.setFont("Helvetica-Bold", 12)
        c.setFillColor(C_CYAN)
        c.drawString(64, 120, "Antarmuka Telemetri (HUD) dan Aksi Pertahanan")
        c.setFont("Helvetica", 9.5)
        c.setFillColor(C_MUTED)
        c.drawString(64, 100, "Menampilkan indikator batas waktu (TTL bar), stamina luncuran,")
        c.drawString(64, 84, "dan mekanisme pertahanan karakter saat menghadapi entitas musuh.")

    if os.path.exists(img_platforms):
        draw_card(c, 497, 55, 415, 385, border_color=C_GREEN)
        c.drawImage(img_platforms, 503, 150, width=403, height=225, preserveAspectRatio=True)
        c.setFont("Helvetica-Bold", 12)
        c.setFillColor(C_GREEN)
        c.drawString(513, 120, "Navigasi Platform Vertikal & Titik Pemeriksaan")
        c.setFont("Helvetica", 9.5)
        c.setFillColor(C_MUTED)
        c.drawString(513, 100, "Lintasan platform bertingkat dengan variasi ketinggian terkalibrasi,")
        c.drawString(513, 84, "dilengkapi sistem penyimpanan progres (TCP Handshake Checkpoint).")

    draw_footer(c, 8)
    c.showPage()

    # ==========================================
    # SLIDE 9: RELEVANSI KURIKULUM SMP
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "Relevansi Kurikulum Sekolah", "Integrasi Mata Pelajaran SMP dalam Pengembangan Game", "Bagaimana teori akademik sains dan matematika diterapkan secara konkret dalam pembuatan perangkat lunak.", C_AMBER)

    curriculum_points = [
        ("MATEMATIKA: KOORDINAT KARTESIUS", "Penentuan Posisi Objek dalam Ruang 2D", [
            "Penerapan sumbu absis (X) dan ordinat (Y) digunakan untuk mengatur posisi platform, lintasan gerak musuh, dan deteksi benturan.",
            "Konsep vektor digunakan untuk menghitung arah pantulan lompatan dan dorongan gaya angin."
        ], C_CYAN),
        ("IPA FISIKA: KINEMATIKA GERAK", "Kecepatan, Percepatan, dan Gravitasi", [
            "Prinsip Gerak Lurus Berubah Beraturan (GLBB) diaplikasikan pada kurva gravitasi karakter saat melompat dan mendarat.",
            "Simulasi inersia dan massa membedakan sensasi pengendalian antara mode transmisi terbuka dan terenkripsi."
        ], C_GREEN),
        ("INFORMATIKA: LOGIKA PEMROGRAMAN", "Struktur Algoritma & Percabangan Kondisi", [
            "Implementasi bahasa pemrograman C# berbasis logika IF-ELSE (misal: 'Jika mode terenkripsi, izinkan melintasi gerbang 443').",
            "Mengenalkan siswa pada konsep pemecahan masalah komputasional (computational thinking)."
        ], C_AMBER),
        ("SENI BUDAYA & LITERASI DIGITAL", "Desain Visual & Penyampaian Pesan", [
            "Pengolahan grafis berbasis pixel art mengasah keterampilan komposisi warna dan kepekaan tata panggung.",
            "Penyusunan alur cerita membangun literasi naratif yang memperkaya pemahaman teknologi informasi."
        ], C_BLUE)
    ]

    for i, (cat, title, lines, col) in enumerate(curriculum_points):
        row = i // 2
        col_idx = i % 2
        cx = 48 + col_idx * 449
        cy = 250 - row * 185
        draw_card(c, cx, cy, 415, 165, border_color=col, top_accent=col)

        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(col)
        c.drawString(cx + 16, cy + 138, cat)

        c.setFont("Helvetica-Bold", 12)
        c.setFillColor(C_WHITE)
        c.drawString(cx + 16, cy + 120, title)

        cur_y = cy + 96
        for l in lines:
            cur_y = draw_wrapped_text(c, l, cx + 16, cur_y, max_width_chars=55, line_spacing=14, font_size=9)
            cur_y -= 4

    draw_footer(c, 9)
    c.showPage()

    # ==========================================
    # SLIDE 10: STATUS & UJI COBA DI BOOTH
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)
    draw_header(c, "Status Kesiapan & Demonstrasi", "Uji Coba Langsung di Stan Pameran: Playable Vertical Slice", "Memberikan kesempatan bagi siswa dan dewan guru untuk mengevaluasi responsivitas game secara langsung.", C_GREEN)

    draw_card(c, 48, 55, 415, 385, border_color=C_GREEN, top_accent=C_GREEN)
    c.setFont("Helvetica-Bold", 11)
    c.setFillColor(C_GREEN)
    c.drawString(68, 408, "SPESIFIKASI PROTOTIPE YANG TERSEDIA")
    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_WHITE)
    c.drawString(68, 386, "Fitur Permainan yang Siap Diuji")

    features_list = [
        ("✔ Cakupan Konten:", "17 segmen level lengkap pada Babak 1 hingga Babak 4 telah teruji dan dapat dimainkan."),
        ("✔ Navigasi Lengkap:", "Berjalan, berlari (sprint), lompatan dinding (wall-jump), lompatan ganda, dan luncuran (dash)."),
        ("✔ Respon Input Terkalibrasi:", "Dilengkapi input buffering dan toleransi lompatan (coyote time) untuk kelancaran kendali."),
        ("✔ Kompatibilitas Antarmuka:", "Mendukung pengoperasian menggunakan keyboard komputer maupun gamepad controller.")
    ]
    cur_y = 350
    for h, d in features_list:
        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(C_WHITE)
        c.drawString(68, cur_y, h)
        cur_y -= 14
        cur_y = draw_wrapped_text(c, d, 80, cur_y, max_width_chars=54, line_spacing=14, font_size=9.5)
        cur_y -= 8

    draw_card(c, 497, 55, 415, 385, border_color=C_CYAN, top_accent=C_CYAN)
    c.setFont("Helvetica-Bold", 11)
    c.setFillColor(C_CYAN)
    c.drawString(517, 408, "PANDUAN KONTROL PENGGUNA")
    c.setFont("Helvetica-Bold", 14)
    c.setFillColor(C_WHITE)
    c.drawString(517, 386, "Skema Tombol Keyboard Standar")

    controls_list = [
        ("• Tombol A / D (atau Tombol Panah):", "Menggerakkan karakter ke kiri dan ke kanan secara proporsional."),
        ("• Tombol Spasi:", "Melakukan lompatan dasar, lompatan ganda di udara, atau memanjat dinding."),
        ("• Tombol Left Ctrl:", "Melakukan luncuran cepat (dash) 8 arah melintasi rintangan dan jurang."),
        ("• Tombol Klik Kiri Mouse:", "Mengayunkan tebasan energi untuk menyingkirkan entitas berbahaya."),
        ("• Tombol Left Alt:", "Mengganti mode transmisi antara Plaintext dan Encrypted secara instan.")
    ]
    cur_y = 350
    for h, d in controls_list:
        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(C_CYAN)
        c.drawString(517, cur_y, h)
        cur_y -= 14
        cur_y = draw_wrapped_text(c, d, 529, cur_y, max_width_chars=54, line_spacing=14, font_size=9.5)
        cur_y -= 8

    draw_footer(c, 10)
    c.showPage()

    # ==========================================
    # SLIDE 11: KESIMPULAN & PENUTUP
    # ==========================================
    c.setFillColor(C_BG)
    c.rect(0, 0, PAGE_WIDTH, PAGE_HEIGHT, fill=1, stroke=0)

    draw_card(c, 48, 55, 864, 430, border_color=C_CYAN, top_accent=C_CYAN)

    c.setFont("Helvetica-Bold", 12)
    c.setFillColor(C_GREEN)
    c.drawCentredString(PAGE_WIDTH / 2, 440, "KESIMPULAN DAN SESI DISKUSI")

    c.setFont("Helvetica-Bold", 24)
    c.setFillColor(C_WHITE)
    c.drawCentredString(PAGE_WIDTH / 2, 395, "Mendorong Generasi Muda Menjadi Kreator Teknologi")

    c.setFont("Helvetica", 11)
    c.setFillColor(C_MUTED)
    c.drawCentredString(PAGE_WIDTH / 2, 355, "Game Packet Courier membuktikan bahwa media interaktif dapat menjadi sarana edukatif yang efektif")
    c.drawCentredString(PAGE_WIDTH / 2, 337, "untuk memperkenalkan arsitektur teknologi informasi secara intuitif dan kontekstual.")

    c.drawCentredString(PAGE_WIDTH / 2, 290, "Kami mengundang Bapak/Ibu Dewan Guru serta rekan-rekan siswa SMP Negeri untuk menyampaikan pertanyaan,")
    c.drawCentredString(PAGE_WIDTH / 2, 272, "memberikan saran, dan mencoba langsung demonstrasi permainan di stan pameran kami.")

    c.setStrokeColor(C_CARD_BORDER)
    c.setLineWidth(1)
    c.line(150, 230, PAGE_WIDTH - 150, 230)

    c.setFont("Helvetica-Bold", 13)
    c.setFillColor(C_CYAN)
    c.drawCentredString(PAGE_WIDTH / 2, 175, "Terima Kasih Atas Perhatian Bapak/Ibu Guru dan Rekan-Rekan Siswa")
    c.setFont("Helvetica", 11)
    c.setFillColor(C_WHITE)
    c.drawCentredString(PAGE_WIDTH / 2, 150, "Sesi Tanya Jawab dan Demonstrasi Permainan Resmi Dibuka")

    draw_footer(c, 11)
    c.showPage()

    c.save()
    print(f"Generated {main_pdf}")

    with open(main_pdf, "rb") as f_in:
        with open(desktop_pdf, "wb") as f_out:
            f_out.write(f_in.read())
    print(f"Copied to {desktop_pdf}")

if __name__ == "__main__":
    build_formal_pdf()
