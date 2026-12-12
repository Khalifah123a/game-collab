import base64
import os

def img_to_base64(path):
    if os.path.exists(path):
        with open(path, "rb") as f:
            return f"data:image/png;base64,{base64.b64encode(f.read()).decode('utf-8')}"
    return ""

img1_b64 = img_to_base64("D:/unity/game-collab/artifacts/preview-1920.png")
img2_b64 = img_to_base64("D:/unity/game-collab/artifacts/floating-platforms-2560.png")
img_world1_b64 = img_to_base64("D:/unity/game-collab/artifacts/world1-preview.png")

html_content = f"""<!DOCTYPE html>
<html lang="id">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <title>PACKET COURIER — Exhibition Showcase Deck</title>
  <link rel="preconnect" href="https://fonts.googleapis.com">
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
  <link href="https://fonts.googleapis.com/css2?family=Fira+Code:wght@400;600;700&family=Plus+Jakarta+Sans:wght@400;600;700;800&display=swap" rel="stylesheet">
  <style>
    :root {{
      --bg: #0a0e17;
      --card: #121a2b;
      --card-border: #1e2c45;
      --cyan: #00f0ff;
      --green: #00ff80;
      --amber: #ffb400;
      --red: #ff4060;
      --white: #ffffff;
      --muted: #94a3b8;
    }}
    * {{
      box-sizing: border-box;
      margin: 0;
      padding: 0;
    }}
    body {{
      background: var(--bg);
      color: var(--white);
      font-family: 'Plus Jakarta Sans', sans-serif;
      overflow: hidden;
      height: 100vh;
      display: flex;
      flex-direction: column;
      user-select: none;
    }}
    /* Top Progress Bar */
    #progress-container {{
      width: 100%;
      height: 4px;
      background: rgba(255,255,255,0.1);
      position: fixed;
      top: 0;
      left: 0;
      z-index: 100;
    }}
    #progress-bar {{
      height: 100%;
      width: 9%;
      background: linear-gradient(90deg, var(--cyan), var(--green));
      transition: width 0.3s ease;
    }}
    /* Top Navigation Header */
    header {{
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 16px 36px;
      background: rgba(10, 14, 23, 0.85);
      backdrop-filter: blur(8px);
      border-bottom: 1px solid rgba(0, 240, 255, 0.15);
      z-index: 10;
    }}
    .brand {{
      display: flex;
      align-items: center;
      gap: 12px;
      font-family: 'Fira Code', monospace;
      font-weight: 700;
      font-size: 15px;
      letter-spacing: 1px;
      color: var(--cyan);
    }}
    .brand-badge {{
      background: rgba(0, 240, 255, 0.12);
      border: 1px solid var(--cyan);
      color: var(--cyan);
      padding: 3px 8px;
      border-radius: 4px;
      font-size: 11px;
    }}
    .nav-controls {{
      display: flex;
      gap: 12px;
      align-items: center;
      font-family: 'Fira Code', monospace;
      font-size: 13px;
    }}
    .btn {{
      background: var(--card);
      border: 1px solid var(--card-border);
      color: var(--white);
      padding: 6px 14px;
      border-radius: 6px;
      cursor: pointer;
      transition: all 0.2s;
      font-size: 12px;
      font-weight: 600;
      display: inline-flex;
      align-items: center;
      gap: 6px;
    }}
    .btn:hover {{
      border-color: var(--cyan);
      color: var(--cyan);
      box-shadow: 0 0 10px rgba(0,240,255,0.2);
    }}

    /* Slide Deck Container */
    #deck {{
      flex: 1;
      position: relative;
      overflow: hidden;
      display: flex;
      justify-content: center;
      align-items: center;
      padding: 24px 48px;
    }}
    .slide {{
      position: absolute;
      width: calc(100% - 96px);
      max-width: 1400px;
      height: calc(100% - 48px);
      opacity: 0;
      visibility: hidden;
      transform: translateY(20px);
      transition: all 0.4s cubic-bezier(0.16, 1, 0.3, 1);
      display: flex;
      flex-direction: column;
      justify-content: center;
    }}
    .slide.active {{
      opacity: 1;
      visibility: visible;
      transform: translateY(0);
    }}

    /* Typography & Slide Components */
    .tag {{
      font-family: 'Fira Code', monospace;
      font-size: 12px;
      font-weight: 700;
      color: var(--cyan);
      letter-spacing: 2px;
      text-transform: uppercase;
      margin-bottom: 8px;
      display: inline-block;
    }}
    .tag.green {{ color: var(--green); }}
    .tag.amber {{ color: var(--amber); }}
    .tag.red {{ color: var(--red); }}
    
    .title {{
      font-size: 38px;
      font-weight: 800;
      letter-spacing: -0.5px;
      margin-bottom: 8px;
      line-height: 1.2;
    }}
    .subtitle {{
      font-size: 16px;
      color: var(--muted);
      margin-bottom: 28px;
      max-width: 900px;
      line-height: 1.5;
    }}

    /* Grid Layouts */
    .grid-3 {{
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 20px;
    }}
    .grid-4 {{
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 16px;
    }}
    .grid-2 {{
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 24px;
    }}
    .grid-7 {{
      display: grid;
      grid-template-columns: repeat(7, 1fr);
      gap: 12px;
    }}

    /* Card Box */
    .card {{
      background: var(--card);
      border: 1px solid var(--card-border);
      border-radius: 12px;
      padding: 24px;
      display: flex;
      flex-direction: column;
      position: relative;
      overflow: hidden;
      transition: transform 0.2s, border-color 0.2s, box-shadow 0.2s;
    }}
    .card:hover {{
      transform: translateY(-3px);
      box-shadow: 0 8px 24px rgba(0,0,0,0.4);
    }}
    .card.cyan {{ border-top: 3px solid var(--cyan); }}
    .card.green {{ border-top: 3px solid var(--green); }}
    .card.amber {{ border-top: 3px solid var(--amber); }}
    .card.red {{ border-top: 3px solid var(--red); }}

    .card h3 {{
      font-size: 18px;
      font-weight: 700;
      margin-bottom: 10px;
      display: flex;
      align-items: center;
      gap: 8px;
    }}
    .card p {{
      font-size: 13px;
      color: var(--muted);
      line-height: 1.6;
    }}
    .card ul {{
      list-style: none;
      margin-top: 8px;
    }}
    .card li {{
      font-size: 13px;
      color: #e2e8f0;
      margin-bottom: 8px;
      line-height: 1.5;
      display: flex;
      align-items: flex-start;
      gap: 8px;
    }}
    .card li span.bullet {{
      color: var(--cyan);
      font-weight: bold;
    }}

    /* Hero / Cover Slide */
    .hero-container {{
      display: grid;
      grid-template-columns: 1.2fr 0.8fr;
      gap: 36px;
      align-items: center;
    }}
    .hero-title {{
      font-size: 56px;
      font-weight: 800;
      letter-spacing: -1px;
      line-height: 1.1;
      margin: 12px 0;
      background: linear-gradient(135deg, #ffffff 40%, var(--cyan) 100%);
      -webkit-background-clip: text;
      -webkit-text-fill-color: transparent;
    }}
    .hero-sub {{
      font-size: 20px;
      color: var(--cyan);
      font-weight: 600;
      margin-bottom: 16px;
    }}
    .hero-desc {{
      font-size: 15px;
      color: var(--muted);
      line-height: 1.6;
      margin-bottom: 24px;
    }}
    .hero-meta {{
      display: flex;
      gap: 16px;
      flex-wrap: wrap;
    }}
    .meta-chip {{
      background: rgba(0, 240, 255, 0.08);
      border: 1px solid rgba(0, 240, 255, 0.25);
      border-radius: 6px;
      padding: 6px 14px;
      font-size: 12px;
      font-family: 'Fira Code', monospace;
      color: var(--cyan);
    }}
    .hero-img-box {{
      position: relative;
      border-radius: 12px;
      overflow: hidden;
      border: 2px solid var(--cyan);
      box-shadow: 0 0 30px rgba(0, 240, 255, 0.25);
    }}
    .hero-img-box img {{
      width: 100%;
      height: auto;
      display: block;
    }}

    /* Image Showcase Frame */
    .showcase-frame {{
      background: var(--card);
      border: 1px solid var(--card-border);
      border-radius: 12px;
      overflow: hidden;
    }}
    .showcase-frame img {{
      width: 100%;
      height: 280px;
      object-fit: cover;
      display: block;
    }}
    .showcase-caption {{
      padding: 16px 20px;
    }}
    .showcase-caption h4 {{
      font-size: 16px;
      font-weight: 700;
      color: var(--cyan);
      margin-bottom: 6px;
    }}
    .showcase-caption p {{
      font-size: 12px;
      color: var(--muted);
      line-height: 1.5;
    }}

    /* CTA Slide */
    .cta-box {{
      background: linear-gradient(135deg, rgba(0,240,255,0.06), rgba(0,255,128,0.04));
      border: 2px solid var(--cyan);
      box-shadow: 0 0 40px rgba(0,240,255,0.15);
      border-radius: 16px;
      padding: 48px;
      text-align: center;
      max-width: 900px;
      margin: 0 auto;
    }}
    .cta-box h2 {{
      font-size: 42px;
      font-weight: 800;
      color: var(--cyan);
      margin-bottom: 12px;
    }}
    .cta-box h3 {{
      font-size: 22px;
      font-weight: 600;
      color: var(--white);
      margin-bottom: 16px;
    }}
    .cta-box p {{
      font-size: 15px;
      color: var(--muted);
      line-height: 1.6;
      margin-bottom: 28px;
    }}
    .cta-badges {{
      display: flex;
      justify-content: center;
      gap: 16px;
      flex-wrap: wrap;
    }}

    /* Footer Navigation */
    footer {{
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 14px 36px;
      background: rgba(10, 14, 23, 0.9);
      border-top: 1px solid var(--card-border);
      font-family: 'Fira Code', monospace;
      font-size: 12px;
      color: var(--muted);
      z-index: 10;
    }}
    .footer-dots {{
      display: flex;
      gap: 8px;
    }}
    .dot {{
      width: 10px;
      height: 10px;
      border-radius: 50%;
      background: rgba(255,255,255,0.2);
      cursor: pointer;
      transition: all 0.2s;
    }}
    .dot.active {{
      background: var(--cyan);
      transform: scale(1.3);
      box-shadow: 0 0 8px var(--cyan);
    }}

    /* Speaker Notes Drawer */
    #speaker-notes-drawer {{
      position: fixed;
      bottom: 60px;
      left: 36px;
      right: 36px;
      background: rgba(15, 23, 42, 0.95);
      backdrop-filter: blur(12px);
      border: 1px solid var(--cyan);
      border-radius: 12px;
      padding: 20px 28px;
      color: #e2e8f0;
      font-size: 13px;
      line-height: 1.6;
      box-shadow: 0 10px 40px rgba(0,0,0,0.6);
      display: none;
      z-index: 200;
    }}
    #speaker-notes-drawer.open {{
      display: block;
      animation: slideUp 0.3s ease;
    }}
    @keyframes slideUp {{
      from {{ transform: translateY(30px); opacity: 0; }}
      to {{ transform: translateY(0); opacity: 1; }}
    }}
    .notes-header {{
      display: flex;
      justify-content: space-between;
      margin-bottom: 8px;
      font-weight: 700;
      color: var(--cyan);
      font-family: 'Fira Code', monospace;
    }}
  </style>
</head>
<body>

  <div id="progress-container">
    <div id="progress-bar"></div>
  </div>

  <header>
    <div class="brand">
      <span class="brand-badge">GAME EXHIBITION 2026</span>
      <span>PACKET COURIER</span>
    </div>
    <div class="nav-controls">
      <button class="btn" onclick="toggleNotes()">🎤 Catatan Presenter (S)</button>
      <button class="btn" onclick="toggleFullscreen()">⛶ Fullscreen (F)</button>
      <button class="btn" onclick="prevSlide()">◀ Prev (←)</button>
      <button class="btn" onclick="nextSlide()">Next (→) ▶</button>
    </div>
  </header>

  <main id="deck">

    <!-- SLIDE 1: COVER -->
    <div class="slide active" data-notes="Halo semuanya! Selamat datang di presentasi game 'Packet Courier'. Hari ini saya memamerkan game 2D High-Speed Precision Platformer bertema cyberpunk yang kami kembangkan menggunakan Unity 2D. Premis unik game ini adalah menggabungkan tensi platforming sekelas Celeste/Katana Zero dengan konsep nyata arsitektur jaringan komputer. Mari kita lihat lebih dalam!">
      <div class="hero-container">
        <div>
          <span class="tag green">[ EXHIBITION SHOWCASE 2026 ]</span>
          <h1 class="hero-title">PACKET COURIER</h1>
          <div class="hero-sub">High-Speed Cyberpunk Platformer Berbasis Konsep Nyata Jaringan</div>
          <p class="hero-desc">
            Kamu adalah paket data terakhir (Packet-01) yang membawa System Recovery Patch. Berlomba melawan waktu (TTL) yang menipis, tembus firewall, hadapi malware, dan antarkan data ke Server Pusat sebelum jaringan runtuh total!
          </p>
          <div class="hero-meta">
            <span class="meta-chip">🛠️ Engine: Unity 2D</span>
            <span class="meta-chip">🎮 Input: Keyboard & Gamepad</span>
            <span class="meta-chip">⚡ Status: Playable Vertical Slice</span>
            <span class="meta-chip">📍 Stand: Game Collab Showcase</span>
          </div>
        </div>
        <div class="hero-img-box">
          <img src="{img1_b64}" alt="Packet Courier Preview">
        </div>
      </div>
    </div>

    <!-- SLIDE 2: PREMISE -->
    <div class="slide" data-notes="Slide 2 menjelaskan premis dan latar belakang cerita. Zero-day exploit bernama 'PHANTOM' menginfeksi infrastruktur global. Pemain bukan robot atau superhero tempur biasa, melainkan paket data terakhir yang membawa patch pemulihan. Poin penting yang perlu ditekankan kepada pengunjung adalah nuansa urgensi: paket data memiliki waktu hidup terbatas (Time-To-Live).">
      <span class="tag">[ LATAR BELAKANG & PREMIS ]</span>
      <h2 class="title">Bagaimana Jika Jaringan Runtuh, dan Kamu Paket Data Terakhir?</h2>
      <div class="subtitle">Memadukan ketegangan fiksi ilmiah apokaliptik dengan representasi arsitektur jaringan komputer modern.</div>
      <div class="grid-3">
        <div class="card red">
          <span class="tag red">KRISIS GLOBAL</span>
          <h3>🚨 Zero-Day Exploit</h3>
          <p>Wabah malware berskala masif melumpuhkan backbone internet dunia. Router ISP terinfeksi BGP hijacking, kabel optik bawah laut kacau, dan server-server utama tumbang satu per satu.</p>
        </div>
        <div class="card cyan">
          <span class="tag">PERAN PEMAIN</span>
          <h3>📦 Packet-01</h3>
          <p>Bukan pahlawan bersenjata berat, melainkan 'surat data terakhir' yang memuat kode pemulihan sistem (System Recovery Patch). Menjaga integritas paket melintasi rute-rute berbahaya.</p>
        </div>
        <div class="card green">
          <span class="tag green">MISI PENYELAMATAN</span>
          <h3>⚡ Core Server Delivery</h3>
          <p>Mengarungi 7 lapisan jaringan: mulai dari Localhost PC, router LAN, kabel laut, satelit relai, Great Firewall, hingga tiba di Server Pusat sebelum Time-To-Live (TTL) habis total.</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 3: CORE LOOP -->
    <div class="slide" data-notes="Slide 3 menjelaskan Core Gameplay Loop. Alur utama permainan terdiri dari 4 langkah berulang yang sangat cepat dan adiktif: Pemain mulai level dengan TTL penuh, bergerak lincah melewati rintangan, mengubah mode enkripsi sesuai tantangan gerbang/sensor, dan menyelesaikan segmen di Server B untuk melakukan upgrade kemampuan.">
      <span class="tag">[ SIKLUS PERMAINAN ]</span>
      <h2 class="title">Core Gameplay Loop: High-Speed Precision & Tactical Decisions</h2>
      <div class="subtitle">Membangun flow state yang adiktif melalui perpaduan manuver platforming presisi dan keputusan taktis instan.</div>
      <div class="grid-4">
        <div class="card cyan">
          <span class="tag">FASE 01</span>
          <h3>🚀 Injeksi & Traversal</h3>
          <p>Mulai level dengan TTL penuh. Lari, sprint, double jump, dan 8-directional dash melewati rintangan vertikal dan celah presisi tinggi.</p>
        </div>
        <div class="card green">
          <span class="tag green">FASE 02</span>
          <h3>🛡️ Mode Morphing</h3>
          <p>Toggle instan antara mode Plaintext (kecepatan maksimal) dan Encrypted (kebal scanner & gate) hanya dengan satu ketukan tombol.</p>
        </div>
        <div class="card amber">
          <span class="tag amber">FASE 03</span>
          <h3>⚔️ Network Puzzle & Combat</h3>
          <p>Sesuaikan Port (80, 22, 443), kalahkan malware dengan directional melee swing, dan amankan checkpoint TCP Handshake.</p>
        </div>
        <div class="card red">
          <span class="tag red">FASE 04</span>
          <h3>💾 Goal & Upgrade</h3>
          <p>Serahkan patch di Server Tujuan, peroleh Data Bits koleksi, dan tingkatkan performa di Router Hub untuk babak berikutnya.</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 4: USP -->
    <div class="slide" data-notes="Slide 4 menyoroti Unique Selling Points (USP). Mengapa Packet Courier menonjol di antara game indie lainnya? 1. Sistem TTL = Nyawa (waktu adalah HP). 2. Mekanik Dua Wujud Plaintext vs Encrypted. 3. Gamifikasi konsep jaringan asli tanpa terasa menggurui. 4. Kontrol dan combat yang sangat snappy dan terkalibrasi.">
      <span class="tag">[ NILAI KEUNGGULAN ]</span>
      <h2 class="title">Unique Selling Points: Mengapa Packet Courier Menonjol?</h2>
      <div class="subtitle">Empat pilar pembeda yang memberikan identitas kuat dan daya tarik kompetitif di ranah game indie.</div>
      <div class="grid-2">
        <div class="card cyan">
          <span class="tag">USP 01 • INOVASI HEALTH</span>
          <h3>⏱️ TTL (Time-To-Live) Sebagai Nyawa</h3>
          <p>Tidak ada bar HP pasif konvensional. Waktu yang terus berkurang secara real-time adalah health bar pemain. Hal ini menciptakan tensi adrenalin tinggi tanpa henti dan mendorong pemain mencapai flow state optimal.</p>
        </div>
        <div class="card green">
          <span class="tag green">USP 02 • PARADOKS TAKTIS</span>
          <h3>🔄 Mekanik Dua Wujud (Plaintext vs Encrypted)</h3>
          <p>Pemain harus memilih secara instan antara kelincahan ekstrem (Plaintext) atau perlindungan solid (Encrypted). Setiap rintangan dan scanner menuntut adaptasi bentuk seketika.</p>
        </div>
        <div class="card amber">
          <span class="tag amber">USP 03 • EDUKASI ORGANIK</span>
          <h3>🌐 Gamifikasi Konsep Nyata Jaringan IT</h3>
          <p>TCP 3-Way Handshake dijadikan pos checkpoint, Port 80/22/443 dijadikan puzzle gerbang, DPI Beam dijadikan laser sensor. Edukatif tanpa terasa seperti kuis sekolah.</p>
        </div>
        <div class="card red">
          <span class="tag red">USP 04 • KONTROL PRESISI</span>
          <h3>⚔️ Tight Movement & Directional Combat</h3>
          <p>Dilengkapi Directional Melee Swing (Left Mouse), Dash 8 Arah (Ctrl), Double Jump, Wall Jump, serta Jump Buffering & Coyote Time untuk kenyamanan responsif maksimal.</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 5: MEKANIK DETAIL -->
    <div class="slide" data-notes="Slide 5 membandingkan Plaintext Mode vs Encrypted Mode. Plaintext memberi kecepatan 40% lebih cepat dan dash 7 unit, namun rapuh terhadap serangan dan DPI laser. Sebaliknya, Encrypted Mode memiliki perisai pelindung dan mampu menembus port 22/443, namun pergerakan lebih lambat dan dash hanya 5 unit.">
      <span class="tag">[ DINAMIKA MEKANIK ]</span>
      <h2 class="title">Plaintext vs Encrypted: Paradoks Kecepatan dan Ketahanan</h2>
      <div class="subtitle">Keputusan dinamis yang harus diambil pemain setiap beberapa detik di sepanjang lintasan.</div>
      <div class="grid-2">
        <div class="card cyan">
          <span class="tag">MODE KECEPATAN MURNI</span>
          <h3>⚡ Mode Plaintext</h3>
          <ul>
            <li><span class="bullet">✔</span> <strong>Kecepatan Maksimal:</strong> Bergerak 40% lebih cepat untuk menghemat pengurasan TTL.</li>
            <li><span class="bullet">✔</span> <strong>Jangkauan Dash Maksimal:</strong> Dash horizontal mencapai 7 unit panjang.</li>
            <li><span class="bullet">✔</span> <strong>Konsumsi Stamina Ringan:</strong> Manuver sprint dan lompatan bertubi-tubi lebih efisien.</li>
            <li><span class="bullet">✔</span> <strong>Akses Port Terbuka:</strong> Diizinkan melintasi Firewall Port 80 (HTTP) secara otomatis.</li>
            <li><span class="bullet">❌</span> <strong>Kelemahan Fatal:</strong> Menerima damage penuh dan langsung hancur jika tersorot laser DPI scanner.</li>
          </ul>
        </div>
        <div class="card green">
          <span class="tag green">MODE PERISAI KRIPTOGRAFI</span>
          <h3>🛡️ Mode Encrypted</h3>
          <ul>
            <li><span class="bullet">✔</span> <strong>Perisai Data Kriptografi:</strong> Menyerap serangan malware dan mengurangi dampak hazard lingkungan.</li>
            <li><span class="bullet">✔</span> <strong>Bypass Gerbang Tertutup:</strong> Syarat wajib menembus Port 22 (SSH) dan Port 443 (HTTPS).</li>
            <li><span class="bullet">✔</span> <strong>Resistensi Sensor:</strong> Mengaburkan header data dari deteksi pemindai otomatis.</li>
            <li><span class="bullet">✔</span> <strong>Inersia Tinggi:</strong> Lebih stabil menghadapi dorongan turbulensi Fan Vortex.</li>
            <li><span class="bullet">❌</span> <strong>Trade-Off Berat:</strong> Kecepatan jalan berkurang (-25%), dash menyusut (5 unit), dan regenerasi stamina lebih lambat.</li>
          </ul>
        </div>
      </div>
    </div>

    <!-- SLIDE 6: LEVEL DESIGN & WORLDS -->
    <div class="slide" data-notes="Slide 6 memperlihatkan progresi 7 World yang merefleksikan arsitektur jaringan nyata. Mulai dari World 1 (Localhost / PC desktop) yang berfungsi sebagai tutorial, World 2 (LAN Party dengan boss The Censor), World 3 (Fiber Deep kabel bawah laut dengan checkpoint TCP Handshake), hingga World 7 (Server Core dengan boss Sundown Virus). Total ada 32 segmen level terstruktur.">
      <span class="tag">[ LEVEL DESIGN ]</span>
      <h2 class="title">Arsitektur Jaringan: 7 Lapisan Dunia yang Menantang</h2>
      <div class="subtitle">Setiap bioma dirancang dengan palet visual khas, rintangan tematik, dan introduksi mekanik jaringan baru.</div>
      <div class="grid-7">
        <div class="card cyan">
          <span class="tag">WORLD 1</span>
          <h3 style="font-size: 13px;">Localhost</h3>
          <p style="font-size: 11px;">Desktop PC, Recycle Bin, Taskbar. Tutorial dasar pergerakan & dash.</p>
        </div>
        <div class="card green">
          <span class="tag green">WORLD 2</span>
          <h3 style="font-size: 13px;">LAN Party</h3>
          <p style="font-size: 11px;">Router kantor, Ethernet Hub, Encrypted Mode, Boss The Censor.</p>
        </div>
        <div class="card cyan">
          <span class="tag">WORLD 3</span>
          <h3 style="font-size: 13px;">Fiber Deep</h3>
          <p style="font-size: 11px;">Kabel optik laut dalam, arus data deras, TCP 3-Way Handshake.</p>
        </div>
        <div class="card amber">
          <span class="tag amber">WORLD 4</span>
          <h3 style="font-size: 13px;">Satellite</h3>
          <p style="font-size: 11px;">Relai satelit luar angkasa, gravitasi rendah, Boss Solaris.</p>
        </div>
        <div class="card red">
          <span class="tag red">WORLD 5</span>
          <h3 style="font-size: 13px;">Firewall</h3>
          <p style="font-size: 11px;">Tembok sensor skala negara, Deep Packet Inspection (DPI).</p>
        </div>
        <div class="card" style="border-top: 3px solid var(--muted);">
          <span class="tag" style="color: var(--muted);">WORLD 6</span>
          <h3 style="font-size: 13px;">Dark Web</h3>
          <p style="font-size: 11px;">Jaringan anonim TOR, distorsi visual glitch, Boss Phantom.</p>
        </div>
        <div class="card" style="border-top: 3px solid #ffffff;">
          <span class="tag" style="color: #ffffff;">WORLD 7</span>
          <h3 style="font-size: 13px;">Server Core</h3>
          <p style="font-size: 11px;">Ruang blade server putih bersih. Final showdown vs Sundown Virus.</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 7: ENEMIES & HAZARDS -->
    <div class="slide" data-notes="Slide 7 merinci jenis musuh dan rintangan di dalam game. Ada Cursor dan Data Minion yang mengejar pemain, Firewall Turret yang menembakkan laser DPI, Process Zombie yang memblokir pendaratan dash, serta Fan Vortex yang meniup pemain keluar jalur.">
      <span class="tag">[ ANCAMAN CYBER ]</span>
      <h2 class="title">Desain Rintangan: Malware, Scanner, & Bahaya Lingkungan</h2>
      <div class="subtitle">Ragam ancaman terprogram yang menguji reflek motorik dan ketepatan kalkulasi rute pemain.</div>
      <div class="grid-2">
        <div class="card cyan">
          <span class="tag">UNIT PENGEJAR</span>
          <h3>👾 Cursor & Data Minion</h3>
          <p>Program patroli reaktif dengan jangkauan deteksi 10 unit dan kecepatan kejar tinggi. Pemain dapat menaklukkannya dengan tebasan melee presisi atau memanfaatkan wall-jump untuk meloloskan diri.</p>
        </div>
        <div class="card red">
          <span class="tag red">PERTAHANAN OTOMATIS</span>
          <h3>🚨 Firewall Turret & DPI Laser</h3>
          <p>Sensor pemindai berputar yang memancarkan Deep Packet Inspection beam. Memotong pergerakan pemain dan mengharuskan penggunaan Mode Encrypted atau sinkronisasi waktu jeda tembak.</p>
        </div>
        <div class="card amber">
          <span class="tag amber">BLOKADE STATIS</span>
          <h3>🧟 Process Zombie & Memory Spikes</h3>
          <p>Proses korup yang memakan ruang platform sempit dan menara duri data. Berfungsi sebagai rintangan spatial yang membatasi titik pendaratan aman setelah melakukan dash panjang.</p>
        </div>
        <div class="card green">
          <span class="tag green">TURBULENSI LINGKUNGAN</span>
          <h3>💨 Fan Vortex & Packet Loss Chasm</h3>
          <p>Kipas pendingin server berkecepatan tinggi yang meniup pemain ke atas atau samping, serta celah packet loss yang menuntut lompatan presisi dan pemanfaatan inersia.</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 8: SCREENSHOT SHOWCASE -->
    <div class="slide" data-notes="Slide 8 menampilkan tangkapan layar langsung gameplay aktual. Di sebelah kiri terlihat aksi melee combat dan tampilan HUD terminal dengan bar TTL dan Stamina. Di sebelah kanan terlihat desain platforming vertikal dan rute pencarian Data Bits. Ini membuktikan game bukan konsep belaka, tapi sudah playable.">
      <span class="tag">[ TAMPILAN LANGSUNG ]</span>
      <h2 class="title">Visual & Gameplay Showcase: Retro-Futuristic Cyberpunk</h2>
      <div class="subtitle">Tangkapan layar nyata dari Unity engine yang memperlihatkan visual, tata panggung level, dan HUD.</div>
      <div class="grid-2">
        <div class="showcase-frame">
          <img src="{img1_b64}" alt="Combat Action">
          <div class="showcase-caption">
            <h4>Aksi Tempur Melee & Encounter Musuh</h4>
            <p>Pemain menyerang musuh dengan tebasan melee terarah (Left Click), didukung telemetri HUD lengkap: status bar TTL, stamina dash, dan cooldown penanda mode.</p>
          </div>
        </div>
        <div class="showcase-frame">
          <img src="{img2_b64}" alt="Vertical Platforming">
          <div class="showcase-caption">
            <h4>Platforming Vertikal & Floating Terraces</h4>
            <p>Teras platform dengan rentang elevasi 10-12 unit, menghadirkan tantangan wall-climb dinamis, celah rute tersembunyi, dan pos checkpoint pemulihan progres.</p>
          </div>
        </div>
      </div>
    </div>

    <!-- SLIDE 9: TECHNICAL ARCHITECTURE -->
    <div class="slide" data-notes="Slide 9 membahas arsitektur teknis. Game dibangun dengan Unity 2022.3 LTS (C#), memanfaatkan Rigidbody2D dengan continuous collision dan interpolasi fisika agar pergerakan snappy tanpa floatiness. Kami juga mengembangkan generator level modular berbasis teks dan suite QA otomatis (CombatSmoke, TraversalSmoke) untuk memverifikasi bahwa semua level bisa diselesaikan.">
      <span class="tag">[ ARSITEKTUR TEKNIS ]</span>
      <h2 class="title">Under the Hood: Rekayasa di Balik Kontrol yang Snappy</h2>
      <div class="subtitle">Fondasi arsitektur perangkat lunak dan pipeline pengembangan yang menjamin keandalan game.</div>
      <div class="grid-2">
        <div class="card cyan">
          <span class="tag">ENGINE & FISIKA</span>
          <h3>⚙️ Unity 2022.3 LTS & Custom Physics Tuning</h3>
          <p>Menggunakan Rigidbody2D terinterpolasi dengan continuous collision detection. Dilengkapi tuning percepatan/pengereman instan (45/55), air acceleration terkalibrasi, serta camera lookahead 1.8 unit untuk kenyamanan navigasi pemain.</p>
        </div>
        <div class="card green">
          <span class="tag green">TOOLING & WORKFLOW</span>
          <h3>📐 Modular ASCII Level Matrix Generator</h3>
          <p>Editor tool khusus yang membaca konfigurasi layout level dari matriks teks. Memungkinkan tim membangun, merevisi, dan meregenerasi 17 segmen level lengkap dengan spawn, gate, dan collider secara otomatis dan konsisten.</p>
        </div>
        <div class="card amber">
          <span class="tag amber">RESPONSIVITAS KONTROL</span>
          <h3>🎮 Precision Input Buffer & Coyote Time</h3>
          <p>Mendukung keyboard dan gamepad secara mulus. Dilengkapi Input Buffer (0.1s) dan Coyote Time sehingga perintah lompat atau dash tetap dieksekusi walau pemain menekan tombol beberapa milidetik sebelum mendarat.</p>
        </div>
        <div class="card red">
          <span class="tag red">KUALITAS & TESTING</span>
          <h3>🧪 Automated QA Smoke Test Suites</h3>
          <p>Diuji dengan suite tes otomatis (CombatSmoke, TraversalSmoke, ProgressionSmoke). Memverifikasi 17 transisi segmen, hitbox melee, line-of-sight checks, dan keterjangkauan rute sebelum dimainkan di pameran.</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 10: PROJECT STATUS & DEMO -->
    <div class="slide" data-notes="Slide 10 menguraikan status proyek saat ini. Proyek ini sudah berada pada tahap Playable Vertical Slice dengan 17 segmen level World 1-4 yang siap dicoba langsung di booth hari ini. Kami juga menampilkan roadmap ke depan: penambahan boss fights, audio synthwave orisinal, serta rilis publik di Steam dan Itch.io.">
      <span class="tag">[ STATUS & PETA JALAN ]</span>
      <h2 class="title">Status Proyek: Vertical Slice Siap Dimainkan di Booth!</h2>
      <div class="subtitle">Progres terkini yang terverifikasi dan target pencapaian pengembangan selanjutnya.</div>
      <div class="grid-2">
        <div class="card green">
          <span class="tag green">KONDISI PLAYABLE HARI INI</span>
          <h3>🎮 Siap Dimainkan di Pameran</h3>
          <ul>
            <li><span class="bullet">✔</span> <strong>17 Segmen Level Lengkap:</strong> World 1 (Localhost) hingga World 4 teruji dan dapat dimainkan langsung.</li>
            <li><span class="bullet">✔</span> <strong>Full Movement & Combat:</strong> Walk, sprint, double jump, walljump, dash 8 arah, dan directional melee swing.</li>
            <li><span class="bullet">✔</span> <strong>Mekanik Enkripsi & Port:</strong> Transisi mode Plaintext/Encrypted dan interaksi Firewall Port aktif.</li>
            <li><span class="bullet">✔</span> <strong>Telemetri HUD Dinamis:</strong> Visualisasi TTL, Stamina, Dash Cooldown, dan koleksi Data Bits.</li>
            <li><span class="bullet">✔</span> <strong>Dukungan Controller:</strong> Kompatibel penuh dengan keyboard PC dan stick Xbox/PlayStation.</li>
          </ul>
        </div>
        <div class="card cyan">
          <span class="tag">ROADMAP PENGEMBANGAN</span>
          <h3>🚀 Target Menuju Rilis Komersial</h3>
          <ul>
            <li><span class="bullet">➔</span> <strong>Boss Battles Bertahap:</strong> Implementasi mekanik multi-phase The Censor (W2), Solaris (W4), & Sundown (W7).</li>
            <li><span class="bullet">➔</span> <strong>Audio & Synthwave OST:</strong> Soundtrack orisinal berirama elektronik cepat dan audio feedback aksi terpoles.</li>
            <li><span class="bullet">➔</span> <strong>Steam & Itch.io Release:</strong> Peluncuran halaman toko, public demo, dan integrasi Online Leaderboard.</li>
            <li><span class="bullet">➔</span> <strong>Fitur Aksesibilitas:</strong> Remapping tombol bebas, mode kontras tinggi, dan assist mode ramah pemula.</li>
          </ul>
        </div>
      </div>
    </div>

    <!-- SLIDE 11: CALL TO ACTION -->
    <div class="slide" data-notes="Slide penutup untuk mengajak audiens dan juri datang ke booth! Ajak mereka mencoba langsung controller di tangan, merasakan kontrolnya yang cepat, dan adakan Speedrun Challenge kecil di booth untuk mencatat rekor waktu tercepat menyelesaikan World 1. Buka sesi tanya jawab dengan ramah!">
      <div class="cta-box">
        <span class="tag green">[ BOOTH INVITATION & CHALLENGE ]</span>
        <h2>COBA LANGSUNG DI BOOTH KAMI!</h2>
        <h3>Rasakan Sensasi Flow-State dan Kecepatan Packet-01</h3>
        <p>
          Teori dan video tidak bisa menggantikan kepuasan saat jari-jemari Anda mengendalikan pergerakan presisi Packet-01. Datanglah ke booth pameran kami dan buktikan sendiri ketatnya kontrol game ini!
        </p>
        <div style="background: rgba(0, 240, 255, 0.08); border: 1px dashed var(--cyan); border-radius: 10px; padding: 16px; margin-bottom: 24px;">
          <strong style="color: var(--amber); font-size: 16px;">🏆 SPEEDRUN CHALLENGE PAMERAN:</strong>
          <div style="font-size: 13px; color: #cbd5e1; margin-top: 4px;">Selesaikan World 1 secepat mungkin dan catat namamu di Top Leaderboard Pameran hari ini!</div>
        </div>
        <div class="cta-badges">
          <span class="meta-chip">🎮 Game: Packet Courier</span>
          <span class="meta-chip">🛠️ Engine: Unity 2D (C#)</span>
          <span class="meta-chip">📍 Lokasi: Booth Game Collab</span>
          <span class="meta-chip">💬 Q&A: Sesi Tanya Jawab Terbuka</span>
        </div>
      </div>
    </div>

  </main>

  <div id="speaker-notes-drawer">
    <div class="notes-header">
      <span>🎤 CATATAN PRESENTER (SPEAKER NOTES)</span>
      <span style="cursor: pointer;" onclick="toggleNotes()">✕ TUTUP</span>
    </div>
    <div id="notes-content"></div>
  </div>

  <footer>
    <div id="slide-info">SLIDE 01 / 11</div>
    <div class="footer-dots" id="dots-container"></div>
    <div>Tekan <strong>[← / →]</strong> Navigasi • <strong>[S]</strong> Notes • <strong>[F]</strong> Fullscreen</div>
  </footer>

  <script>
    const slides = document.querySelectorAll('.slide');
    const dotsContainer = document.getElementById('dots-container');
    const slideInfo = document.getElementById('slide-info');
    const progressBar = document.getElementById('progress-bar');
    const notesDrawer = document.getElementById('speaker-notes-drawer');
    const notesContent = document.getElementById('notes-content');
    let currentSlide = 0;

    // Build Dots
    slides.forEach((_, idx) => {{
      const dot = document.createElement('div');
      dot.className = 'dot' + (idx === 0 ? ' active' : '');
      dot.onclick = () => goToSlide(idx);
      dotsContainer.appendChild(dot);
    }});

    function updateSlide() {{
      slides.forEach((slide, idx) => {{
        slide.classList.toggle('active', idx === currentSlide);
      }});
      document.querySelectorAll('.dot').forEach((dot, idx) => {{
        dot.classList.toggle('active', idx === currentSlide);
      }});
      slideInfo.innerText = `SLIDE ${{String(currentSlide + 1).padStart(2, '0')}} / ${{String(slides.length).padStart(2, '0')}}`;
      progressBar.style.width = `${{((currentSlide + 1) / slides.length) * 100}}%`;

      // Update speaker notes
      const notes = slides[currentSlide].getAttribute('data-notes') || 'Tidak ada catatan untuk slide ini.';
      notesContent.innerText = notes;
    }}

    function nextSlide() {{
      if (currentSlide < slides.length - 1) {{
        currentSlide++;
        updateSlide();
      }}
    }}

    function prevSlide() {{
      if (currentSlide > 0) {{
        currentSlide--;
        updateSlide();
      }}
    }}

    function goToSlide(idx) {{
      currentSlide = idx;
      updateSlide();
    }}

    function toggleNotes() {{
      notesDrawer.classList.toggle('open');
    }}

    function toggleFullscreen() {{
      if (!document.fullscreenElement) {{
        document.documentElement.requestFullscreen().catch(() => {{}});
      }} else {{
        if (document.exitFullscreen) {{
          document.exitFullscreen();
        }}
      }}
    }}

    document.addEventListener('keydown', (e) => {{
      if (e.key === 'ArrowRight' || e.key === ' ' || e.key === 'PageDown') {{
        nextSlide();
      }} else if (e.key === 'ArrowLeft' || e.key === 'PageUp') {{
        prevSlide();
      }} else if (e.key === 's' || e.key === 'S') {{
        toggleNotes();
      }} else if (e.key === 'f' || e.key === 'F') {{
        toggleFullscreen();
      }}
    }});

    updateSlide();
  </script>
</body>
</html>
"""

output_html_path = "D:/unity/game-collab/Packet_Courier_Presentasi_Web.html"
with open(output_html_path, "w", encoding="utf-8") as f:
    f.write(html_content)

print(f"Interactive Web Presentation saved successfully to {output_html_path}")
