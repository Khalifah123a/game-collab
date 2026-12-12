# Packet Courier: Handoff untuk OpenCode

## Tujuan

Lanjutkan pengembangan game Unity 2D `Packet Courier` secara bertahap dan dapat dimainkan. Project berada di `D:\unity\game-collab\packet-courier` dan menggunakan Unity `6000.6.0f1`.

Jangan menghapus atau membatalkan perubahan yang sudah ada. Worktree memang kotor; anggap perubahan lain berasal dari pengguna atau pekerjaan sebelumnya. Jangan memakai `git reset --hard` atau `git checkout --`.

Dokumen desain utama ada di Obsidian vault yang benar:

- `C:\Users\khaleefa\Documents\Obsidian Vault\Packet Courier\Monster Udara, Safe Zone, Misi dan Boss.md`
- `C:\Users\khaleefa\Documents\Obsidian Vault\Packet Courier\Status Implementasi.md`
- `C:\Users\khaleefa\Documents\Obsidian Vault\Packet Courier\Implementasi Tahap 1 - Monster Udara.md`

Jangan menggunakan vault `pelajaran` atau `peljaran`.

## Yang Sudah Selesai

- Player sudah memiliki kontrol halus, idle/walk/dash/jump/double-jump/attack sementara, klik kiri untuk melee, TTL sebagai health, stamina, checkpoint, kamera yang lebih dekat, dan world 1-4 yang lebih panjang serta vertikal.
- Ada 17 segmen: World 1 `3`, World 2 `4`, World 3 `5`, World 4 `5`. Platform melayang, item, checkpoint island, gate, hazard, dan variasi traversal sudah ada.
- Musuh darat memiliki patrol/chase/windup/attack/recovery dan 2 HP.
- Monster udara sudah selesai dan tervalidasi:
  - `Assets/_Scripts/Level/Enemy_Flying.cs`
  - `Assets/_Scripts/Level/IEnemyDamageable.cs`
  - `Assets/_Scripts/Editor/EditorFlyingCampaign.cs`
  - `Assets/_Scripts/Editor/FlyingEnemyRuntimeValidation.cs`
  - World 1 berisi 2 drone per segmen, World 2-3 3, World 4 4.
  - Drone memakai line-of-sight, mengejar di udara, tanda sebelum dive, 12 TTL damage sekali per dive, recovery, dan dapat ditebas dua kali.
- Menu editor untuk drone: `Tools > Packet Courier > Install Flying Enemies` dan `Validate Flying Enemies`.

## Keputusan Desain Yang Sudah Disetujui

- Setiap world memiliki safe zone di awal dan akhir. Area ini aman dari musuh/hazard.
- NPC selalu memiliki dialog.
- NPC berdiri sendiri memberi misi; NPC di toko membuka percakapan lalu pilihan membeli upgrade atau tidak jadi.
- Misi paket adalah satu-satunya misi wajib untuk membuka progres world. Ambil paket di safe zone awal dan antar ke NPC penerima di safe zone akhir.
- Misi lain bersifat opsional dan memberi lebih banyak Data Bits/resource untuk overclock/upgrades.
- Jenis misi opsional: bunuh tipe monster tertentu 3 kali, ambil item tertentu, dan variasi lain yang tetap dapat dijelaskan di UI.
- Upgrade toko: wall cling, damage senjata, level senjata, range senjata, kecepatan serangan, dan kecepatan lari. Pertahankan upgrade lama bila masih dipakai.
- Wall cling bukan climbing: player menempel di dinding, perlahan meluncur turun, stamina khusus tampil hanya saat menempel, habis stamina langsung jatuh.
- Mini-boss: The Censor di World 2 dan Solaris di World 4.
- Boss akhir berada di world penutup setelah World 4. Nama sementara `Boss Akhir`; pengguna akan memberi nama final kemudian.
- Aset final sedang dibuat pengguna. Gunakan placeholder yang mudah diganti, jangan mengunci implementasi ke art sementara.

## Urutan Tugas Wajib

### Tahap 2: Safe Zone, Dialog, Misi, Toko

1. Sebelum mengubah kode, tulis/update note implementasi di Obsidian vault benar dengan checklist, mekanik, file yang disentuh, dan strategi test.
2. Buat sistem `SafeZone` yang dipasang di awal segmen pertama dan akhir segmen terakhir setiap world. Area aman mematikan aktivasi musuh/hazard sementara player berada di dalamnya.
3. Buat NPC dasar dengan prompt interact, panel dialog, pilihan jawaban, dan input keyboard/touch yang tidak bentrok dengan gameplay.
4. Buat quest state yang tahan perpindahan scene melalui `GameManager` atau service yang persistent.
5. Implementasikan package delivery wajib: pemberi paket di awal world, paket aktif di inventory/quest UI, penerima di akhir world. Goal world harus tetap terkunci hingga pengantaran selesai, namun misi opsional tidak mengunci progres.
6. Buat set misi opsional random tetapi deterministik per run/world (seed disimpan). Minimal kill-3 dan collect-item. Beri Data Bits tambahan pada selesai.
7. Buat NPC toko dengan dialog pilihan beli/batal dan shop UI yang padat. Upgrade harus benar-benar mengubah stat; jangan hanya menjadi teks.
8. Implementasikan wall-cling stamina sesuai keputusan di atas, termasuk HUD hanya saat cling.
9. Tambahkan tes Play Mode untuk quest wajib, quest opsional, safe-zone damage suppression, dialog, pembelian, persistence antar scene, dan wall-cling depletion.

### Tahap 3: Mini-Boss dan Keseimbangan

1. Buat arena serta encounter The Censor di World 2 dan Solaris di World 4, di segmen akhir yang cocok tanpa menghapus jalur utama.
2. Masing-masing boss mini butuh telegraph jelas, lebih dari satu pola, HP, fase/variasi tekanan, reward Data Bits/upgrade resource, checkpoint sebelum arena, dan tidak boleh merusak progres package delivery.
3. Sesuaikan jumlah/penempatan musuh, platform, dan resource berdasarkan tipe world supaya tidak datar atau terlalu mudah.
4. Jalankan playtest seluruh lintasan sampai goal pada semua world dengan hazard aktif dan catat hasil di Obsidian.

### Tahap 4: World Akhir dan Boss Akhir

1. Buat world penutup setelah World 4 dengan safe zone pembuka, arena, checkpoint yang adil, dan placeholder nama `Boss Akhir`.
2. Pisahkan data nama/visual/dialog boss dari perilaku agar pengguna dapat mengganti nama tanpa refactor.
3. Boss akhir perlu beberapa fase, pola tertelegraf, dialog awal/akhir, reward/ending placeholder, dan semua sistem player tetap berfungsi.

### Tahap 5: Integrasi Aset dan Polish

1. Ganti placeholder player/drone/NPC/boss dengan aset final ketika tersedia; jangan ubah contract animator/gameplay jika tidak perlu.
2. Periksa sorting layer, collider, hitbox, transisi animasi, UI semua resolusi, dan kontrol mobile.
3. Lakukan regression test menyeluruh serta perbarui Status Implementasi di vault.

## Konvensi Implementasi

- Prioritaskan pola yang sudah ada pada `Assets/_Scripts` dan editor generator di `Assets/_Scripts/Editor`.
- Gunakan `apply_patch` untuk edit manual. Gunakan `rg` untuk pencarian.
- Jangan lakukan refactor massal yang tidak diperlukan.
- Untuk scene massal gunakan generator/editor menu; jangan edit 17 scene satu per satu jika generator bisa menjaga perubahan.
- Tambahkan tes sesuai risiko. File tes sebelumnya berada di `D:\unity\game-collab\tests\GameplayRules`.
- Setelah setiap tahap, jalankan Unity batch validation atau Play Mode test yang nyata, lalu catat hasilnya di Obsidian.
- Jangan commit kecuali pengguna meminta.

## Mulai Sekarang

Mulai Tahap 2. Baca file desain dan source terkait terlebih dahulu. Implementasikan safe zone, NPC/dialog, package delivery wajib, quest opsional, shop, serta wall-cling stamina dalam perubahan kecil yang tervalidasi. Beri update singkat dalam bahasa Indonesia setelah tiap bagian besar selesai.
