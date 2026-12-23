# Panduan pengujian pengembangan Diorama Pantai Kenjeran

## Menjalankan
1. Extract ZIP, buka Unity Hub > Add > Add project from disk.
2. Pilih root folder yang langsung berisi Assets, Packages, ProjectSettings.
3. Gunakan editor 6000.7.0f1 (sesuai ProjectSettings/ProjectVersion.txt). Tunggu import dan kompilasi selesai.
4. Buka Assets/Scenes/Kenjeran.unity, tekan Play, lalu Mulai Jelajah.
5. Tidak perlu Setup Scene atau mengatur Inspector. PlayerController memasang dua controller tambahan saat Start; InteractionController memasang ObjectHighlight. Scene Kenjeran tetap digunakan; collider dermaga telah diperbaiki.

## Uji fitur baru
Semua kasus berikut menunggu konfirmasi Play Mode di komputer pengguna.

| ID | Cara uji | Hasil yang diharapkan |
| --- | --- | --- |
| EXT-01 | Dari spawn, maju ke tengah dermaga sampai sejajar perahu kuning di kanan (z sekitar 43). | Petunjuk F muncul. Di luar area dermaga, petunjuk tidak muncul dan F tidak menaikkan pemain. |
| EXT-02 | Tekan F saat petunjuk muncul. Gerakkan mouse. | Kamera mengikuti penumpang di atas perahu, perahu berjalan dan berbelok halus, pemain tidak berjalan atau jatuh ke laut. |
| EXT-03 | Biarkan tur selesai otomatis. | Perahu kembali ke lokasi semula; pemain mendarat di tengah dermaga dan dapat berjalan lagi. |
| EXT-04 | Mulai tur lagi; tekan F saat berlayar. | Perahu berbalik melalui waypoint sebelumnya, kembali ke dermaga, dan kontrol normal pulih. |
| EXT-05 | Tekan Esc atau H selama Boat Ride, tunggu, kemudian tutup menu/bantuan. | Tur berhenti sementara saat menu/bantuan aktif dan berlanjut setelahnya, tanpa kehilangan kontrol. |
| EXT-06 | Saat eksplorasi, tekan P. Gerakkan mouse, WASD, Q/E; scroll untuk zoom. | HUD asli hilang; panel kontrol Photo Mode terlihat, FOV dibatasi 25–90°, pemain tidak berjalan saat kamera bergeser. |
| EXT-07 | Tekan F12 sekali selama Photo Mode. | PNG bersih tanpa HUD/panel foto tersimpan. Console mencetak lokasi PNG. Cek dengan membuka file PNG tersebut. |
| EXT-08 | Tekan P lagi; ulangi Photo Mode tiga kali. | Kamera, FOV, HUD dan kontrol pemain kembali normal, tidak ada overlay duplikat. |
| EXT-09 | Tekan P saat tur perahu berjalan. Gunakan Photo Mode lalu tekan P. | Perahu berhenti sementara selama Photo Mode, kamera bisa mengambil gambar, tur berlanjut setelah keluar. |
| EXT-10 | Arahkan crosshair ke peti/perahu/objek yang memiliki Interactable, lalu pindah fokus. | Tint emas sementara ketika fokus; kembali ke warna asli setelah tidak fokus. Klik info, Q/E, scroll dan R masih berfungsi untuk objek yang mendukung transformasi. |
| EXT-11 | Fokus pada objek, lalu tekan P atau buka menu/bantuan. | Highlight bersih ketika interaksi ditahan; tidak tersisa tint permanen. |
| EXT-12 | Tekan G untuk tur darat. Coba F/P selama tur. | Boat Ride dan Photo Mode tidak mengambil alih tur darat; N/B/G tetap bekerja. |

## Uji regresi fitur lama
- [ ] Mulai Jelajah dari menu judul; WASD/mouse, lari, lompat.
- [ ] Panel informasi dan transformasi objek (Q/E, scroll, R).
- [ ] Lima ikan bisa diambil dan penghitung misi benar.
- [ ] Lempar batu dengan klik kanan dan cek efek percikan.
- [ ] G/N/B pada tur berpemandu; Tab untuk peta mini.
- [ ] T, C, M untuk waktu, cuaca, musik.
- [ ] Esc, pengaturan, bantuan, pengaturan sensitivitas.
- [ ] Ulangi setelah Settings atau perubahan kualitas.
- [ ] Stop Play lalu Play ulang, tidak ada tint, overlay, atau state ride lama yang tertinggal.
- [ ] Console: periksa error maupun warning baru dibanding project awal.

## Catatan teknis
- Pemasangan runtime membuat fitur tersedia baik pada scene Kenjeran yang tersimpan maupun setelah procedural Setup Scene, selama nama Environment/Perahu_1 dan struktur Player tetap sama.
- Boat Ride menonaktifkan CharacterController selama perjalanan dan mengembalikannya saat mendarat. Voyage yang sudah ada tetap dipertahankan dan beroperasi independen.
- Saat Photo Mode, jangan mengedit komponen kamera di Inspector. Tekan P untuk mengembalikan keadaan kamera. Hanya kontrol keyboard/mouse tambahan yang tersedia.
- Object Highlight mempertahankan shared materials dan memulihkan per-material property block.
- Pengujian Play Mode, kompilasi C# oleh Unity, kualitas visual dan build Windows belum dilakukan di lingkungan tambahan ini karena Unity Editor tidak tersedia.

## Hasil verifikasi statis
- Pada versi Extended awal, file scene, aset asli, Packages, dan ProjectSettings sama dengan ZIP sumber. Versi landmark ini mengubah hanya scene Kenjeran untuk memperbaiki collider dan menambahkan data mesh. Enam script existing diintegrasikan, tiga script baru dibuat beserta metadata Unity, dan README serta panduan ini diperbarui.
- Pemeriksaan leksikal/delimiter pada script baru dan pemeriksaan perubahan pada script lama tidak menunjukkan masalah baru. Ini bukan kompilasi C# oleh Unity.
- Hierarki scene Kenjeran yang tersimpan memiliki Environment/Perahu_1, Player, Main Camera, Canvas, dan HelpBody. Perahu wisata bertambat di koordinat (6,5; 0,3; 43).
- Model numerik perpindahan waypoint (bukan simulasi fisika Unity) diuji pada 30, 60 dan 120 FPS, masing-masing untuk tur penuh dan permintaan pulang pada 0,1; 4; 9; 12 detik: 15/15 skenario menyelesaikan rute pulang. Tur penuh sekitar 30 detik pada kecepatan yang dipilih.

## Perbaikan akses dermaga
- Versi ini menghapus BoxCollider pembungkus Dermaga yang menghalangi jalur masuk. LantaiCollider, Tanjakan, dan batas pantai tetap ada. Perbaikan juga diterapkan pada pembangun scene prosedural.
- Uji di Play Mode: berjalan dari pantai menuju ujung tengah dermaga tanpa melompat, lalu tekan F saat prompt muncul.

## Uji landmark
| ID | Langkah | Harapan |
| --- | --- | --- |
| LM-01 | Mulai Jelajah; jalan lurus ke arah dermaga dari spawn. | Tidak ada collider pembungkus yang menahan pemain; lantai/tanjakan tetap bisa diinjak. F muncul di tengah dermaga. |
| LM-02 | Dari pantai menghadap laut, berjalan ke kiri hingga Sentra Ikan Bulak. | Gedung dua lantai dengan nama terlihat; dapat masuk ke kios lantai dasar dan membaca informasi saat klik objek. |
| LM-03 | Dari pantai berjalan ke kanan hingga Sanggar Agung. | Gerbang terbuka, klenteng utama, patung Kwan Im dan dua naga terlihat; halaman dapat dilalui. Klik bagian bangunan untuk info. |
| LM-04 | Tahan T hingga malam. | Lampu pasar dan lampion klenteng menyala; kembali padam saat siang. |
| LM-05 | Tekan G; maju hingga titik 7 dan 8. | Kamera menghadap dua landmark yang kini ada. Total tetap 9 titik. |
| LM-06 | Coba kumpulkan ikan misi. | Tetap 5 ikan, pajangan di kios bukan ikan misi. |
| LM-07 | Coba P, F, highlight serta Play ulang. | Fitur tambahan sebelumnya tetap berjalan; tidak ada landmark duplikat. |

Geometri: kedua berkas JSON sudah diperiksa untuk validitas indeks, segitiga tidak degenerat, seluruh footprint di darat, dan jalur tengah pintu masuk tidak tertutup collider tinggi. Ini pemeriksaan numerik, bukan pengujian CharacterController atau Play Mode Unity.
