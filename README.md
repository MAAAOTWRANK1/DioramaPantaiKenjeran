# Diorama Pantai Kenjeran

Final project mata kuliah Grafika Komputer, Institut Teknologi Sepuluh Nopember.

Aplikasi 3D interaktif di Unity yang menampilkan Pantai Kenjeran, Surabaya. Ada siklus siang-malam, perahu nelayan, misi mengumpulkan ikan, dan Jembatan Suramadu di kejauhan yang dibangun secara prosedural dari ukuran nyatanya.

**Anggota kelompok:** _(isi nama dan NRP)_

## Menjalankan

1. Buka folder ini di Unity Hub dengan **Unity 6.7 LTS (6000.7.0f1)**.
2. Buka scene `Assets/Scenes/Kenjeran.unity`, lalu tekan Play.
3. Untuk membangun ulang scene dari kode: **Tools › Diorama Kenjeran › Setup Scene**. Perubahan manual di scene akan tertimpa.

## Kontrol

| Input | Aksi |
| --- | --- |
| W A S D atau panah + mouse | Berjalan dan melihat |
| Shift / Space | Berlari / melompat |
| [ dan ] | Kurangi / tambah sensitivitas mouse |
| Klik kiri pada objek | Info objek dan sumber asetnya |
| Q / E, Scroll, R | Putar, ubah skala, reset skala objek |
| Klik kanan | Lempar batu ke laut |
| G | Mulai / akhiri tur berpemandu (N lanjut, B kembali) |
| Tab | Peta mini |
| T (tahan) | Percepat waktu ke senja dan malam |
| C / M | Ganti cuaca / musik on-off |
| H | Panel bantuan |
| Esc | Jeda, pengaturan, keluar |
| Gamepad | Stik kiri jalan, stik kanan melihat, A lompat, stik kiri ditekan atau LT lari, Start jeda |

Misi: kumpulkan 5 ikan yang tercecer di dermaga dan pantai.

## Fitur versi 1.0

- **Layar judul, jeda, dan pengaturan:** sensitivitas mouse, volume, kualitas grafis, layar penuh.
- **Tur berpemandu:** 9 titik dengan narasi berbahasa Indonesia (perahu Madura, dermaga, mercusuar, kampung nelayan, Suramadu, Kenjeran Park dan Jembatan Suroboyo, kuliner, penutup).
- **Peta mini** dengan panah arah pandang.
- **Air dengan shader HLSL sendiri:** ombak, riak, kedalaman, buih, pantulan langit dan bulan.
- **Langit prosedural:** awan, bintang, bulan, senja; **cuaca** cerah, berawan, hujan dengan petir.
- **Audio hasil sintesis kode:** ombak, angin, hujan, jangkrik, musik latar, camar, guntur (tanpa file audio).
- **Kehidupan:** nelayan (memancing, berjalan, menambal jaring), camar, kepiting, perahu layar.
- **Aset prosedural:** perahu Madura, rumah panggung, dermaga, mercusuar, tanah pantai berkontur, Jembatan Suramadu.

## Membuat build desktop (Windows)

Di Unity: **Tools › Diorama Kenjeran › Build Windows (Desktop)**. Hasilnya di `Builds/Windows/DioramaPantaiKenjeran.exe` (folder `Builds` tidak masuk git). Jalankan file `.exe` itu langsung; folder `_Data` harus tetap berada di sebelahnya.

## Implementasi grafika komputer


| Konsep | Implementasi | Script |
| --- | --- | --- |
| Objek 3D (min. 5 aset) | Perahu, pohon kelapa, peti, tong, api unggun, rumah panggung, mercusuar, Suramadu | `DioramaSceneSetup.cs` |
| Translasi | Perahu dan pelampung naik-turun, ikan melayang, batu terlempar | `Bobbing.cs`, `FishPickup.cs`, `StoneThrower.cs` |
| Rotasi | Lampu mercusuar, ikan berputar, objek diputar dengan Q/E | `Rotator.cs`, `FishPickup.cs`, `InteractionController.cs` |
| Skala | Objek diperbesar/diperkecil dengan scroll | `InteractionController.cs` |
| Kamera dan navigasi | First-person dengan CharacterController | `PlayerController.cs` |
| Material dan tekstur | URP Lit, tekstur Kenney, perahu dicat ulang, emissive malam | `DioramaSceneSetup.cs` |
| Pencahayaan | Directional (matahari), point (rumah, api), spot (mercusuar), bloom | `DayNightCycle.cs` |
| Animasi | Perahu, pelampung, ikan, lampu mercusuar | `Bobbing.cs`, `Rotator.cs` |
| Interaksi | Keyboard dan mouse, raycast, trigger | `InteractionController.cs`, `FishPickup.cs` |
| UI dan bantuan | HUD jam, penghitung misi, panel info, panel bantuan | `UIManager.cs`, `FishMission.cs` |
| Bonus: particle system | Api unggun, percikan air | `Splash.cs`, `DioramaSceneSetup.cs` |
| Bonus: physics | Batu Rigidbody | `StoneThrower.cs` |
| Bonus: procedural modeling | Jembatan Suramadu dari kode (bentang 192 + 434 + 192 m, pylon 140 m) | `SuramaduBuilder.cs` |

## Sumber aset

| Aset | Sumber | Lisensi |
| --- | --- | --- |
| Perahu nelayan, perahu dayung, pelampung | [Kenney Watercraft Kit](https://kenney.nl/assets/watercraft-kit) | CC0 |
| Pohon kelapa, semak | [Kenney Nature Kit](https://kenney.nl/assets/nature-kit) | CC0 |
| Peti, tong, ember, ikan, api unggun, batu, papan penunjuk | [Kenney Survival Kit](https://kenney.nl/assets/survival-kit) | CC0 |
| Perahu Madura, rumah panggung, dermaga, mercusuar, tanah pantai, nelayan, camar, kepiting, Jembatan Suramadu | Dibuat dari kode (mesh dan primitive Unity) | – |
| Shader air dan langit | Ditulis sendiri (HLSL, URP) | – |
| Seluruh suara | Disintesis lewat kode saat runtime | – |
| Font | LiberationSans (bawaan TextMesh Pro) | SIL OFL |

## Sumber informasi narasi tur

Fakta pada narasi dicek dari: Antara Jatim (Pantai Kenjeran, sejarah Suramadu), Detik Jatim (struktur Suramadu), Liputan6 (Jembatan Suroboyo, Sanggar Agung, Suramadu), IDN Times (Kelenteng Sanggar Agung), Wikipedia (Suramadu Bridge), dan situs pariwisata Kota Surabaya. Mercusuar dan rumah panggung adalah elemen diorama, bukan bangunan asli.

## Penggunaan AI

Dalam proses pengembangan project ini, Claude (Anthropic) dan ChatGPT (OpenAI) digunakan untuk membantu eksplorasi konsep, implementasi kode, pemodelan aset 3D prosedural, pengembangan fitur interaktif, penyusunan dokumentasi, serta debugging.

Penentuan konsep, pemilihan fitur, dan evaluasi hasil pengembangan dilakukan oleh anggota kelompok. Pengujian dan validasi fitur tambahan dilakukan secara bertahap melalui Unity Editor.
