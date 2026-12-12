import base64
import os

def img_to_base64(path):
    if os.path.exists(path):
        with open(path, "rb") as f:
            return f"data:image/png;base64,{base64.b64encode(f.read()).decode('utf-8')}"
    return ""

img1_b64 = img_to_base64("D:/unity/game-collab/artifacts/preview-1920.png")
img2_b64 = img_to_base64("D:/unity/game-collab/artifacts/floating-platforms-2560.png")

html_content = f"""<!DOCTYPE html>
<html lang="id">
<head>
  <meta charset="UTF-8">
  <meta name="viewport" content="width=device-width, initial-scale=1.0">
  <title>PACKET COURIER — Presentasi Seru untuk Siswa SMP</title>
  <link rel="preconnect" href="https://fonts.googleapis.com">
  <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin>
  <link href="https://fonts.googleapis.com/css2?family=Fredoka:wght@400;600;700&family=Plus+Jakarta+Sans:wght@400;600;700;800&family=Fira+Code:wght@600&display=swap" rel="stylesheet">
  <style>
    :root {{
      --bg: #0d111c;
      --card: #161e30;
      --card-border: #283c5f;
      --cyan: #00f0ff;
      --green: #00ff80;
      --amber: #ffb900;
      --red: #ff4b69;
      --purple: #b95fff;
      --white: #ffffff;
      --muted: #a5b9d2;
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
      height: 6px;
      background: rgba(255,255,255,0.1);
      position: fixed;
      top: 0;
      left: 0;
      z-index: 100;
    }}
    #progress-bar {{
      height: 100%;
      width: 9%;
      background: linear-gradient(90deg, var(--cyan), var(--green), var(--amber));
      transition: width 0.3s ease;
    }}
    /* Header */
    header {{
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 14px 36px;
      background: rgba(13, 17, 28, 0.9);
      backdrop-filter: blur(10px);
      border-bottom: 1px solid rgba(0, 240, 255, 0.2);
      z-index: 10;
    }}
    .brand {{
      display: flex;
      align-items: center;
      gap: 12px;
      font-family: 'Fredoka', cursive;
      font-weight: 700;
      font-size: 18px;
      color: var(--cyan);
    }}
    .brand-badge {{
      background: rgba(0, 255, 128, 0.15);
      border: 1px solid var(--green);
      color: var(--green);
      padding: 3px 10px;
      border-radius: 6px;
      font-size: 11px;
      font-family: 'Fira Code', monospace;
    }}
    .nav-controls {{
      display: flex;
      gap: 10px;
      align-items: center;
      font-family: 'Plus Jakarta Sans', sans-serif;
    }}
    .btn {{
      background: var(--card);
      border: 1px solid var(--card-border);
      color: var(--white);
      padding: 7px 14px;
      border-radius: 8px;
      cursor: pointer;
      transition: all 0.2s;
      font-size: 12px;
      font-weight: 700;
      display: inline-flex;
      align-items: center;
      gap: 6px;
    }}
    .btn:hover {{
      border-color: var(--cyan);
      color: var(--cyan);
      transform: translateY(-1px);
      box-shadow: 0 0 12px rgba(0,240,255,0.3);
    }}

    /* Main Deck */
    #deck {{
      flex: 1;
      position: relative;
      overflow: hidden;
      display: flex;
      justify-content: center;
      align-items: center;
      padding: 20px 48px;
    }}
    .slide {{
      position: absolute;
      width: calc(100% - 96px);
      max-width: 1400px;
      height: calc(100% - 40px);
      opacity: 0;
      visibility: hidden;
      transform: translateY(20px);
      transition: all 0.35s cubic-bezier(0.16, 1, 0.3, 1);
      display: flex;
      flex-direction: column;
      justify-content: center;
    }}
    .slide.active {{
      opacity: 1;
      visibility: visible;
      transform: translateY(0);
    }}

    /* Typography */
    .tag {{
      font-family: 'Fredoka', cursive;
      font-size: 14px;
      font-weight: 700;
      color: var(--cyan);
      letter-spacing: 1px;
      text-transform: uppercase;
      margin-bottom: 6px;
      display: inline-block;
    }}
    .tag.green {{ color: var(--green); }}
    .tag.amber {{ color: var(--amber); }}
    .tag.red {{ color: var(--red); }}
    .tag.purple {{ color: var(--purple); }}

    .title {{
      font-family: 'Fredoka', cursive;
      font-size: 40px;
      font-weight: 700;
      letter-spacing: 0.5px;
      margin-bottom: 8px;
      line-height: 1.2;
    }}
    .subtitle {{
      font-size: 16px;
      color: var(--muted);
      margin-bottom: 24px;
      max-width: 950px;
      line-height: 1.5;
    }}

    /* Layout Grids */
    .grid-3 {{
      display: grid;
      grid-template-columns: repeat(3, 1fr);
      gap: 20px;
    }}
    .grid-2 {{
      display: grid;
      grid-template-columns: repeat(2, 1fr);
      gap: 24px;
    }}
    .grid-5 {{
      display: grid;
      grid-template-columns: repeat(5, 1fr);
      gap: 14px;
    }}

    /* Cards */
    .card {{
      background: var(--card);
      border: 1px solid var(--card-border);
      border-radius: 14px;
      padding: 24px;
      display: flex;
      flex-direction: column;
      position: relative;
      transition: transform 0.2s, box-shadow 0.2s, border-color 0.2s;
    }}
    .card:hover {{
      transform: translateY(-4px);
      box-shadow: 0 10px 30px rgba(0,0,0,0.5);
    }}
    .card.cyan {{ border-top: 4px solid var(--cyan); }}
    .card.green {{ border-top: 4px solid var(--green); }}
    .card.amber {{ border-top: 4px solid var(--amber); }}
    .card.red {{ border-top: 4px solid var(--red); }}
    .card.purple {{ border-top: 4px solid var(--purple); }}

    .card h3 {{
      font-family: 'Fredoka', cursive;
      font-size: 20px;
      font-weight: 700;
      margin-bottom: 10px;
    }}
    .card p {{
      font-size: 14px;
      color: var(--muted);
      line-height: 1.6;
    }}
    .card ul {{
      list-style: none;
      margin-top: 8px;
    }}
    .card li {{
      font-size: 14px;
      color: #e2e8f0;
      margin-bottom: 10px;
      line-height: 1.5;
      display: flex;
      align-items: flex-start;
      gap: 8px;
    }}
    .bullet {{
      font-weight: bold;
      color: var(--cyan);
    }}

    /* Hero / Cover Slide */
    .hero-container {{
      display: grid;
      grid-template-columns: 1.15fr 0.85fr;
      gap: 36px;
      align-items: center;
    }}
    .hero-title {{
      font-family: 'Fredoka', cursive;
      font-size: 60px;
      font-weight: 700;
      line-height: 1.05;
      margin: 10px 0;
      background: linear-gradient(135deg, #ffffff 40%, var(--cyan) 100%);
      -webkit-background-clip: text;
      -webkit-text-fill-color: transparent;
    }}
    .hero-sub {{
      font-size: 22px;
      color: var(--cyan);
      font-weight: 700;
      margin-bottom: 14px;
    }}
    .hero-desc {{
      font-size: 16px;
      color: var(--muted);
      line-height: 1.6;
      margin-bottom: 24px;
    }}
    .hero-chips {{
      display: flex;
      gap: 12px;
      flex-wrap: wrap;
    }}
    .chip {{
      background: rgba(0, 240, 255, 0.08);
      border: 1px solid rgba(0, 240, 255, 0.3);
      border-radius: 8px;
      padding: 6px 14px;
      font-size: 13px;
      font-weight: 700;
      color: var(--cyan);
    }}
    .hero-img-box {{
      border-radius: 14px;
      overflow: hidden;
      border: 2px solid var(--cyan);
      box-shadow: 0 0 35px rgba(0, 240, 255, 0.3);
    }}
    .hero-img-box img {{
      width: 100%;
      height: auto;
      display: block;
    }}

    /* Showcase */
    .showcase-frame {{
      background: var(--card);
      border: 1px solid var(--card-border);
      border-radius: 14px;
      overflow: hidden;
    }}
    .showcase-frame img {{
      width: 100%;
      height: 290px;
      object-fit: cover;
      display: block;
    }}
    .showcase-caption {{
      padding: 16px 20px;
    }}
    .showcase-caption h4 {{
      font-family: 'Fredoka', cursive;
      font-size: 18px;
      font-weight: 700;
      color: var(--cyan);
      margin-bottom: 6px;
    }}
    .showcase-caption p {{
      font-size: 13px;
      color: var(--muted);
      line-height: 1.5;
    }}

    /* Big Callout Box */
    .big-callout {{
      background: linear-gradient(135deg, rgba(255,185,0,0.08), rgba(0,255,128,0.05));
      border: 2px solid var(--amber);
      border-radius: 16px;
      padding: 40px;
      text-align: center;
      max-width: 950px;
      margin: 0 auto;
      box-shadow: 0 0 40px rgba(255,185,0,0.15);
    }}
    .big-callout h2 {{
      font-family: 'Fredoka', cursive;
      font-size: 44px;
      color: var(--amber);
      margin-bottom: 12px;
    }}
    .big-callout h3 {{
      font-size: 22px;
      color: var(--white);
      margin-bottom: 16px;
    }}
    .big-callout p {{
      font-size: 16px;
      color: var(--muted);
      line-height: 1.6;
      margin-bottom: 24px;
    }}

    /* Footer */
    footer {{
      display: flex;
      justify-content: space-between;
      align-items: center;
      padding: 12px 36px;
      background: rgba(13, 17, 28, 0.95);
      border-top: 1px solid var(--card-border);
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
      background: rgba(15, 23, 42, 0.98);
      backdrop-filter: blur(14px);
      border: 2px solid var(--cyan);
      border-radius: 14px;
      padding: 22px 30px;
      color: #e2e8f0;
      font-size: 14px;
      line-height: 1.65;
      box-shadow: 0 10px 45px rgba(0,0,0,0.8);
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
      margin-bottom: 10px;
      font-weight: 700;
      color: var(--cyan);
      font-family: 'Fredoka', cursive;
      font-size: 16px;
    }}
  </style>
</head>
<body>

  <div id="progress-container">
    <div id="progress-bar"></div>
  </div>

  <header>
    <div class="brand">
      <span>PACKET COURIER</span>
      <span class="brand-badge">EDISI SERU SISWA SMP</span>
    </div>
    <div class="nav-controls">
      <button class="btn" onclick="toggleNotes()">🎤 Naskah Bicara Kamu (S)</button>
      <button class="btn" onclick="toggleFullscreen()">⛶ Layar Penuh (F)</button>
      <button class="btn" onclick="prevSlide()">◀ Mundur (←)</button>
      <button class="btn" onclick="nextSlide()">Maju (→) ▶</button>
    </div>
  </header>

  <main id="deck">

    <!-- SLIDE 1: COVER -->
    <div class="slide active" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Halo semuanya! Selamat pagi/siang adik-adik SMP Negeri! Siapa di sini yang tiap hari gak bisa lepas dari HP? Yang suka main Mobile Legends, Free Fire, Roblox, atau nonton TikTok angkat tangan dong! Nah, bayangin kalau semua game dan sosmed favorit kalian itu tiba-tiba gak bisa dibuka selamanya gara-gara internet dunia diserang virus! Hari ini kakak mau ngenalin game 2D seru bikinan kakak sendiri berjudul 'Packet Courier', di mana kalian bakal jadi penyelamat internet dunia! Yuk kita tonton bareng-bareng!'">
      <div class="hero-container">
        <div>
          <span class="tag green">🚀 PRESENTASI KARYA GAME KREATIF</span>
          <h1 class="hero-title">PACKET COURIER</h1>
          <div class="hero-sub">Misi Penyelamatan Internet Dunia dalam Game 2D Cyberpunk!</div>
          <p class="hero-desc">
            Bayangkan jika kamu jadi <strong>'Paket Data Terakhir'</strong> yang harus berlari secepat kilat menembus kabel internet, tebas monster virus pembajak, dan selamatkan server dunia sebelum internet mati total!
          </p>
          <div class="hero-chips">
            <span class="chip">🎮 Game Aksi 2D Cepat</span>
            <span class="chip">🛠️ Dibuat Pakai Unity & C#</span>
            <span class="chip">🔥 Parkour & Tebas Pedang</span>
            <span class="chip">🕹️ Siap Dimainkan di Booth!</span>
          </div>
        </div>
        <div class="hero-img-box">
          <img src="{img1_b64}" alt="Packet Courier Preview">
        </div>
      </div>
    </div>

    <!-- SLIDE 2: BAYANGKAN INTERNET MATI -->
    <div class="slide" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Coba bayangin ini: Hari Minggu, kalian udah janjian mau mabar bareng temen sekelas, pas buka HP... jeng jeng! Sinyal ilang, server down, YouTube muter-muter terus. Di game Packet Courier, ini bukan cuma gangguan kuota habis, tapi ada monster virus jahat bernama PHANTOM yang gigitin kabel internet dunia! Dan satu-satunya cara nyelametin internet adalah dengan mengantar file obat penawar ke server pusat. Siapa yang nganter? Ya si Packet-01 alias kamu!'">
      <span class="tag red">🤔 BAYANGKAN INI...</span>
      <h2 class="title">Gimana Jadinya Kalau INTERNET DUNIA Tiba-tiba MATI TOTAL?</h2>
      <div class="subtitle">Bayangkan saat kamu lagi asyik mabar, scroll TikTok, atau nonton YouTube... tiba-tiba layar 'No Connection' selamanya!</div>
      <div class="grid-3">
        <div class="card red">
          <span class="tag red">😱 MALAPETAKA BESAR</span>
          <h3>Monster Virus Menyerang!</h3>
          <p>Ada virus raksasa bernama <strong>PHANTOM</strong> yang merusak kabel bawah laut dan router Wi-Fi. Semua game online, video streaming, dan chat WA langsung mati seketika! Dunia jadi gelap tanpa internet.</p>
        </div>
        <div class="card cyan">
          <span class="tag">📦 HARAPAN TERAKHIR</span>
          <h3>Kamu Si Kurir Penyelamat!</h3>
          <p>Di dalam komputer, ada satu paket data ajaib bernama <strong>Packet-01</strong>. Paket kecil ini membawa 'Obat Penyelamat' (Patch) yang harus diantarkan sampai ke Jantung Server Pusat.</p>
        </div>
        <div class="card amber">
          <span class="tag amber">⏱️ BERPACU DENGAN WAKTU</span>
          <h3>Lari Sebelum Kabel Putus!</h3>
          <p>Kamu gak punya banyak waktu! Waktu hidup paket ini terus berkurang tiap detik. Kalau kamu terlalu lambat, paketnya bakal hangus dan internet dunia musnah selamanya!</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 3: APA ITU PAKET DATA? -->
    <div class="slide" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Nah, adik-adik tahu gak, sebenernya apa sih 'Paket Data' itu? Sering kan minta uang jajan buat 'beli paket data'? Nah, internet itu cara kerjanya kayak jasa kurir Shopee atau GoSend! Kalau kamu kirim foto kucing lewat WA ke temenmu, foto itu gak dikirim glondongan utuh, tapi dipotong jadi ratusan kotak paket kecil. Nah kotak paket itu lari lewat kabel secepat kilat! Di game ini, kamu yang jadi si kurir paketnya!'">
      <span class="tag green">💡 ILMU GAMPANG</span>
      <h2 class="title">Apa Sih Sebenarnya 'Paket Data' Itu? (Gak Seseram Namanya!)</h2>
      <div class="subtitle">Biar paham serunya game ini, yuk bayangkan internet seperti kantor pos kurir raksasa!</div>
      <div class="grid-3">
        <div class="card cyan">
          <span class="tag">📱 KETIKA KAMU CHAT TEMAN</span>
          <h3>Foto & Chat Dipotong-potong</h3>
          <p>Waktu kamu kirim chat 'P', stiker lucu, atau foto selfie, internet memotong gambarmu jadi ribuan kotak paket kecil bernama <strong>DATA PACKET</strong>.</p>
        </div>
        <div class="card green">
          <span class="tag green">🚚 JALAN RAYA INTERNET</span>
          <h3>Kabel & Wi-Fi Itu Jalannya!</h3>
          <p>Kabel fiber optik di bawah tanah dan sinyal Wi-Fi itu jalan tolnya. Paket data melesat secepat cahaya sampai ke HP temenmu dalam hitungan milidetik.</p>
        </div>
        <div class="card amber">
          <span class="tag amber">🏃 DI GAME INI...</span>
          <h3>Kamu yang Jadi Kurir Pelarinya!</h3>
          <p>Kamu mengendalikan si paket kurir ini langsung! Kamu harus lompat platform, parkour dinding, hindari duri, dan ngebut sampai garis finish!</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 4: WAKTU = NYAWA -->
    <div class="slide" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Di game petualangan biasa, kalau kamu diam aja karakternya gak mati kan? TAPI di game Packet Courier, ADA ATURAN GILA: Waktu kamu adalah darah kamu! Istilah kerennya TTL (Time-To-Live). Baterai waktumu berkurang 1 angka tiap 1 detik! Jadi gak ada kata santai atau bengong, kamu harus lari, sprint, double jump, dan ambil baterai tambahan di jalan. Pas sisa waktu tinggal 2 detik dan kamu berhasil nyampe finish, sensasinya puas banget kayak menang ranked!'">
      <span class="tag amber">⚡ ATURAN PALING TEGANG</span>
      <h2 class="title">Di Game Ini, BATERAI WAKTU Adalah NYAWAMU! (Sistem TTL)</h2>
      <div class="subtitle">Gak ada darah pasif! Detik yang terus berdetak adalah batas hidupmu di setiap level.</div>
      <div class="grid-2">
        <div class="card amber">
          <span class="tag amber">⏱️ APA ITU TTL (TIME-TO-LIVE)?</span>
          <h3>Baterai Waktu yang Terus Menipis</h3>
          <ul>
            <li><span class="bullet">•</span> Di dunia IT sungguhan, semua paket data punya batas waktu hidup biar gak nyasar selamanya di kabel.</li>
            <li><span class="bullet">•</span> Di game ini, waktu TTL itu jadi <strong>DARAH (HP)</strong> kamu! Tiap 1 detik, energimu berkurang 1 poin.</li>
            <li><span class="bullet">•</span> Gak bisa diam bengong! Kamu harus terus lari, dash, dan lompat biar gak keburu <em>Game Over</em>.</li>
            <li><span class="bullet">•</span> Ambil <strong>Baterai Ekstra</strong> (Snippet) di sepanjang jalan buat nambah waktu hidup paketmu!</li>
          </ul>
        </div>
        <div class="card cyan">
          <span class="tag">🎯 KENAPA INI BIKIN NAGIH BANGET?</span>
          <h3>Sensasi Balapan Melawan Jarum Jam!</h3>
          <ul>
            <li><span class="bullet">✔</span> <strong>Adrenalin Mengalir:</strong> Kamu merasa seperti atlet lari cepat yang lagi balapan melawan waktu!</li>
            <li><span class="bullet">✔</span> <strong>Gerakan Sangat Lincah:</strong> Kamu dibekali Dash 8 Arah, Double Jump, dan Wall-Climb (panjat tembok).</li>
            <li><span class="bullet">✔</span> <strong>Kepuasan Maksimal:</strong> Saat berhasil menyentuh garis finish dengan sisa 2 detik terakhir, rasanya lega dan bangga banget!</li>
            <li><span class="bullet">✔</span> <strong>Tantangan Seru:</strong> Sangat cocok buat kalian yang suka game rintangan obby Roblox atau Mario Bros!</li>
          </ul>
        </div>
      </div>
    </div>

    <!-- SLIDE 5: DUA WUJUD SPESIAL -->
    <div class="slide" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Pernah nonton anime superhero yang bisa ganti wujud zirah? Nah, kurir kita punya jurus spesial: bisa ganti wujud cuma dengan pencet satu tombol (Alt)!
1. Mode Biasa (Plaintext): Wujud kurir tanpa beban, larinya ngebut banget kayak Flash! Tapi kelemahannya badannya lembek, kesenggol dikit langsung sakit.
2. Mode Zirah Rahasia (Encrypted): Kurirmu pakai baju zirah gembok password! Badannya kebal pukulan musuh dan bisa nembus pintu gerbang satpam berkunci. Tapi karena baju zirahnya berat, larinya jadi agak santai.'">
      <span class="tag">🛡️ JURUS SPESIAL KURIR</span>
      <h2 class="title">Dua Wujud Keren: Mode Kilat Biasa vs Mode Zirah Rahasia!</h2>
      <div class="subtitle">Cukup pencet satu tombol, karaktermu langsung berubah wujud seketika untuk beradaptasi!</div>
      <div class="grid-2">
        <div class="card cyan">
          <span class="tag">MODE KILAT (PLAINTEXT)</span>
          <h3>⚡ Mode Biasa: Lari Secepat Angin!</h3>
          <ul>
            <li><span class="bullet">✔</span> <strong>Artinya:</strong> Surat terbuka yang tidak digembok sandi.</li>
            <li><span class="bullet">✔</span> <strong>Kecepatan Maksimal:</strong> Lari 40% LEBIH CEPAT! Dash-nya meluncur jauh banget menyeberangi jurang.</li>
            <li><span class="bullet">✔</span> <strong>Kapan Dipakai:</strong> Waktu ada jalan lurus panjang dan kamu harus balapan ngejar waktu.</li>
            <li><span class="bullet">❌</span> <strong>Kelemahan:</strong> Badannya rapuh! Kalau kena tembak laser pemindai atau senggol monster, langsung hancur!</li>
          </ul>
        </div>
        <div class="card green">
          <span class="tag green">MODE ZIRAH SAKTI (ENCRYPTED)</span>
          <h3>🔒 Mode Enkripsi: Kebal Zirah Rahasia!</h3>
          <ul>
            <li><span class="bullet">✔</span> <strong>Artinya:</strong> Surat rahasia yang digembok password super aman.</li>
            <li><span class="bullet">✔</span> <strong>Perisai Pelindung:</strong> Menyerap pukulan monster virus dan bisa menembus Pintu Gerbang Berkunci (Port 443 / 22)!</li>
            <li><span class="bullet">✔</span> <strong>Kapan Dipakai:</strong> Waktu ada laser berbahaya atau gerbang satpam yang menolak paket biasa.</li>
            <li><span class="bullet">❌</span> <strong>Kelemahan:</strong> Karena membawa zirah pelindung yang berat, larinya jadi agak lebih pelan.</li>
          </ul>
        </div>
      </div>
    </div>

    <!-- SLIDE 6: PINTU SATPAM & MONSTER -->
    <div class="slide" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Di perjalanan, kalian gak cuma lari doang! Ada preman jaringan dan pintu satpam yang menghadang!
Pertama: Pintu Satpam (Port). Ada Pintu 80 yang bebas dilewati kayak pintu mall. Tapi ada Pintu 443 yang dijaga ketat, kalian harus ganti ke mode zirah gembok dulu baru pintunya mau ngebuka!
Kedua: Monster Virus nakal (Cursor & Zombie) yang ngejar kalian! Cara ngelawannya gimana? Kurir kita bawa Pedang Cyber! Klik Kiri mouse: TEBAS! Monsternya bakal mental dan hancur jadi kepingan data!'">
      <span class="tag red">👾 RINTANGAN & PREMAN JARINGAN</span>
      <h2 class="title">Pintu Gerbang Satpam (Port) & Monster Virus Pembajak</h2>
      <div class="subtitle">Rintangan pintar yang menuntut kombinasi reflek jari cepat dan strategi cerdas!</div>
      <div class="grid-2">
        <div class="card amber">
          <span class="tag amber">🚪 PINTU SATPAM (FIREWALL PORT)</span>
          <h3>Nomor Pintu Gerbang Otomatis</h3>
          <p>Di jaringan komputer ada nomor pintu. Pintu 80 itu gerbang umum (bebas dilewati). Tapi Pintu 443 adalah gerbang VIP berkunci rahasia: kamu wajib berubah jadi <strong>Mode Zirah Gembok</strong> baru pintunya mau membuka!</p>
        </div>
        <div class="card cyan">
          <span class="tag">⚔️ PEDANG CYBER (LEFT CLICK)</span>
          <h3>Tebasan Pedang Melawan Malware!</h3>
          <p>Kalau ada monster virus yang menghadang di depan jalan, tebas saja! Klik Kiri mouse untuk mengayunkan pedang energi cyber terarah yang bikin monster terpental dan hancur.</p>
        </div>
        <div class="card red">
          <span class="tag red">👾 MONSTER PATROLI 'CURSOR'</span>
          <h3>Preman Virus yang Mengejar</h3>
          <p>Monster patroli berbentuk kursor jahat yang punya radar 10 meter. Begitu kamu lewat, dia bakal ngejar kamu kencang banget! Kamu bisa tebas dengan pedang atau lompati kepalanya.</p>
        </div>
        <div class="card green">
          <span class="tag green">💨 KIPAS PENDINGIN RAKSASA</span>
          <h3>Hembusan Angin Fan Vortex</h3>
          <p>Kipas pendingin server raksasa yang meniup kurirmu terbang tinggi ke angkasa! Kamu harus pasang ancang-ancang lompatan biar gak terhempas ke jurang duri.</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 7: 7 DUNIA PETUALANGAN -->
    <div class="slide" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Game ini punya 7 dunia petualangan yang seru banget!
Level 1 mulainya dari kamar kalian: di dalam Desktop komputer PC, lompatin folder dan tempat sampah (Recycle Bin).
Level 2 masuk ke kotak Router Wi-Fi kantor yang penuh lampu kelap-kelip.
Level 3 menyelam ke dasar samudra laut dalam, melintasi kabel optik raksasa!
Level 4 terbang ke luar angkasa di satelit tanpa gravitasi!
Sampai akhirnya di Level 7: Jantung Server Pusat buat ngalahin Raja Terakhir: Virus Sundown!'">
      <span class="tag purple">🗺️ PETA PETUALANGAN</span>
      <h2 class="title">Menjelajah 7 Dunia Digital dari Desktop Sampai Luar Angkasa!</h2>
      <div class="subtitle">Perjalanan epik melintasi rute kabel dan arsitektur internet sungguhan di dunia nyata.</div>
      <div class="grid-5">
        <div class="card cyan">
          <span class="tag">DUNIA 1</span>
          <h3>Desktop PC</h3>
          <p>Mulai dari icon folder, taskbar, hingga melompati jurang Tempat Sampah (Recycle Bin).</p>
        </div>
        <div class="card green">
          <span class="tag green">DUNIA 2</span>
          <h3>Router Wi-Fi</h3>
          <p>Kotak pemancar sinyal penuh kabel ethernet dan melawan Bos Pemblokir (The Censor)!</p>
        </div>
        <div class="card cyan">
          <span class="tag">DUNIA 3</span>
          <h3>Kabel Bawah Laut</h3>
          <p>Kabel optik raksasa di dasar samudra dengan arus aliran data super kencang.</p>
        </div>
        <div class="card amber">
          <span class="tag amber">DUNIA 4</span>
          <h3>Satelit Angkasa</h3>
          <p>Relai satelit di luar angkasa dengan gravitasi rendah melayang-layang!</p>
        </div>
        <div class="card red">
          <span class="tag red">DUNIA 5-7</span>
          <h3>Server Pusat</h3>
          <p>Tembus Great Firewall, lorong Dark Web, hingga duel lawan Bos Terakhir: Virus Sundown!</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 8: SCREENSHOT GAMEPLAY -->
    <div class="slide" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Nah, sekarang lihat ke layar! Ini foto asli waktu gamenya lagi dimainkan di laptop!
Di gambar sebelah kiri: kalian bisa lihat karakter kita lagi melompat dan menebas monster pake pedang cyber! Di pojok kiri atas ada bar hijau baterai waktu (TTL) dan stamina dash.
Di gambar sebelah kanan: ada rute platform melayang yang tinggi banget! Kalian bisa parkour nempel di tembok, lompat dua kali di udara, dan ngumpulin koin kepingan data!'">
      <span class="tag">📸 INTIP GAMEPLAY-NYA LANGSUNG</span>
      <h2 class="title">Begini Kerennya Tampilan Saat Dimainkan Langsung!</h2>
      <div class="subtitle">Gaya visual pixel-art retro dipadukan dengan efek cahaya neon cyberpunk modern.</div>
      <div class="grid-2">
        <div class="showcase-frame">
          <img src="{img1_b64}" alt="Aksi Tempur Melee">
          <div class="showcase-caption">
            <h4>⚔️ Tebasan Pedang Melee & Indikator Baterai Waktu</h4>
            <p>Pemain menyerang monster patroli dengan tebasan pedang terarah. Di kiri atas terlihat indikator baterai waktu (TTL) dan stamina dash yang harus dijaga jangan sampai habis!</p>
          </div>
        </div>
        <div class="showcase-frame">
          <img src="{img2_b64}" alt="Platforming Vertikal">
          <div class="showcase-caption">
            <h4>🧗 Parkour Platform Melayang & Lompat Tembok</h4>
            <p>Rute platforming bertingkat tinggi yang menguji ketangkasan jari: kamu bisa nempel di dinding, lompat ganda (double jump), dan mencari koin data rahasia!</p>
          </div>
        </div>
      </div>
    </div>

    <!-- SLIDE 9: MOTIVASI BIKIN GAME -->
    <div class="slide" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Pasti adik-adik mikir: 'Kak, bikin game kayak gini susah gak sih? Harus jago matematika ya?'
Jawabannya: BISA DIPELAJARI KOK! Game ini dibikin pakai aplikasi bernama Unity dan coding C#.
Tahu gak, pelajaran Matematika SMP yang kalian pelajari di kelas, kayak Koordinat Kartesius X dan Y, Kecepatan Jarak per Waktu, itu dipake langsung lho saat bikin karakter gerak dan lompat!
Jadi kakak mau pesen ke adik-adik: Jangan cuma puas jadi pemain game! Mulai sekarang, kalian juga bisa belajar bikin game sendiri!'">
      <span class="tag green">💡 GIMANA CARA BIKINNYA?</span>
      <h2 class="title">Kalian Siswa SMP Juga Bisa Bikin Game Sendiri Lho!</h2>
      <div class="subtitle">Dari yang tadinya hobi main game, kalian bisa naik level jadi pencipta game karya anak bangsa!</div>
      <div class="grid-2">
        <div class="card cyan">
          <span class="tag">🛠️ APLIKASI YANG DIGUNAKAN</span>
          <h3>Aplikasi Gratis: Unity Engine</h3>
          <p>Game ini dibuat menggunakan aplikasi pembuat game bernama <strong>Unity</strong>. Banyak game terkenal di HP dan komputer yang kalian mainkan juga dibuat pakai aplikasi ini lho!</p>
        </div>
        <div class="card green">
          <span class="tag green">💻 BAHASA CODING: C#</span>
          <h3>Coding Itu Seperti Memberi Perintah</h3>
          <p>Coding itu bukan sihir rumit! Coding itu seperti memberi instruksi ke komputer: <em>"JIKA tombol spasi ditekan, MAKA karakter melompat ke atas setinggi 5 meter!"</em> Mudah dipahami!</p>
        </div>
        <div class="card amber">
          <span class="tag amber">📐 MATEMATIKA SMP TERPAKAI DI SINI!</span>
          <h3>Pelajaran Sekolah yang Jadi Nyata</h3>
          <p>Pelajaran SMP seperti <strong>Koordinat X dan Y</strong>, Rumus Kecepatan, dan Logika dipakai langsung buat mengatur posisi lompatan dan arah lari kurir paket!</p>
        </div>
        <div class="card purple">
          <span class="tag purple">🌟 PESAN INSPIRASI UNTUK KALIAN</span>
          <h3>Jangan Cuma Jadi Konsumen!</h3>
          <p>Indonesia butuh banyak pembuat game hebat di masa depan. Siapa tahu beberapa tahun lagi, game buatan salah satu dari kalian yang bakal dimainkan jutaan orang di dunia!</p>
        </div>
      </div>
    </div>

    <!-- SLIDE 10: TANTANGAN BOOTH -->
    <div class="slide" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Nah, daripada cuma dengerin kakak ngomong, siapa yang ngerasa jarinya paling lincah se-sekolahan? Kakak nantang kalian semua buat adu kecepatan di Booth Pameran kami!
Tantangannya gampang: Selesaikan Level 1 di bawah 60 detik! Yang bisa mecahin rekor tercepat bakal dicatat namanya di Papan Skor Kehormatan Pameran! Siapa yang berani coba maju duluan?'">
      <div class="big-callout">
        <span class="tag amber">🏆 TANTANGAN SERU PAMERAN</span>
        <h2>SIAPA JAGOAN PARKOUR DI SINI?</h2>
        <h3>🔥 SPEEDRUN CHALLENGE SMP: LEVEL 1 RECYCLE BIN! 🔥</h3>
        <p>
          Buktikan kehebatan jarimu di depan teman-teman sekelas! Selesaikan Level 1 secepat kilat dan catatkan namamu di <strong>Top Leaderboard Pameran</strong> hari ini!
        </p>
        <div style="background: rgba(0, 240, 255, 0.1); border: 1px dashed var(--cyan); border-radius: 12px; padding: 18px; margin-bottom: 24px;">
          <strong style="color: var(--cyan); font-size: 18px;">🎮 KONTROL TOMBOLNYA GAMPANG BANGET:</strong>
          <div style="font-size: 15px; color: #ffffff; margin-top: 8px;">
            <strong>[A / D]</strong> Lari Kiri Kanan  •  <strong>[Spasi]</strong> Lompat / Panjat Tembok  •  <strong>[Klik Kiri]</strong> Tebas Pedang  •  <strong>[Ctrl]</strong> Dash Meluncur  •  <strong>[Alt]</strong> Ganti Zirah Gembok
          </div>
        </div>
        <div style="color: var(--green); font-weight: 700; font-size: 17px;">
          📍 Yuk Langsung Berbaris ke Booth Kami Buat Mabar & Unjuk Gigi!
        </div>
      </div>
    </div>

    <!-- SLIDE 11: PENUTUP & TANYA JAWAB -->
    <div class="slide" data-notes="[CARA NGOMONG KE ADIK-ADIK SMP]:
'Sekian presentasi dari kakak tentang game Packet Courier. Terima kasih banyak adik-adik SMP Negeri yang luar biasa antusias! Sekarang sesi tanya jawab dibuka: ada yang mau nanya? Boleh tanya apa aja: gimana cara gambarnya, gimana cara bikin codingnya, atau apa aja yang bikin kalian penasaran. Jangan malu-malu ya, angkat tangannya!'">
      <div class="big-callout" style="border-color: var(--cyan); box-shadow: 0 0 40px rgba(0,240,255,0.2);">
        <span class="tag green">🎉 TERIMA KASIH ADIK-ADIK SMP NEGERI!</span>
        <h2 style="color: var(--cyan);">ADA YANG MAU DITANYAKAN?</h2>
        <h3>Boleh Tanya Apa Saja Seputar Game & Cara Bikinnya!</h3>
        <p>
          Jangan malu-malu ya! Boleh tanya gimana cara bikin karakternya gerak, gimana cara pasang suaranya, atau gimana langkah awal buat belajar bikin game dari laptop sendiri di rumah.
        </p>
        <div style="margin: 20px 0; font-size: 24px;">
          🙋‍♂️ 🙋‍♀️ 🎮 💻 🏆
        </div>
        <div style="font-size: 16px; font-weight: 700; color: var(--green);">
          Sampai jumpa di Booth Game Collab! Mari kita main bareng! 🚀
        </div>
      </div>
    </div>

  </main>

  <div id="speaker-notes-drawer">
    <div class="notes-header">
      <span>🎤 PANDUAN BICARA PRESENTER (CARA NGOMONG KE SISWA SMP)</span>
      <span style="cursor: pointer;" onclick="toggleNotes()">✕ TUTUP (S)</span>
    </div>
    <div id="notes-content"></div>
  </div>

  <footer>
    <div id="slide-info">SLIDE 01 / 11</div>
    <div class="footer-dots" id="dots-container"></div>
    <div>Tekan <strong>[← / →]</strong> Navigasi • <strong>[S]</strong> Naskah Presenter • <strong>[F]</strong> Layar Penuh</div>
  </footer>

  <script>
    const slides = document.querySelectorAll('.slide');
    const dotsContainer = document.getElementById('dots-container');
    const slideInfo = document.getElementById('slide-info');
    const progressBar = document.getElementById('progress-bar');
    const notesDrawer = document.getElementById('speaker-notes-drawer');
    const notesContent = document.getElementById('notes-content');
    let currentSlide = 0;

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

dest_unity = "D:/unity/game-collab/Packet_Courier_Presentasi_SMP.html"
dest_desktop = "C:/Users/khaleefa/Desktop/Packet_Courier_Presentasi_SMP.html"

with open(dest_unity, "w", encoding="utf-8") as f:
    f.write(html_content)

with open(dest_desktop, "w", encoding="utf-8") as f:
    f.write(html_content)

print(f"SMP HTML Presentation saved to {dest_unity} and {dest_desktop}")
