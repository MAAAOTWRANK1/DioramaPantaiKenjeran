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
| W A S D + mouse | Berjalan dan melihat |
| Shift / Space | Berlari / melompat |
| Klik kiri pada objek | Info objek dan sumber asetnya |
| Q / E, Scroll, R | Putar, ubah skala, reset skala objek |
| Klik kanan | Lempar batu ke laut |
| T (tahan) | Percepat waktu ke senja dan malam |
| H | Panel bantuan |
| Esc | Lepas kursor |

Misi: kumpulkan 5 ikan yang tercecer di dermaga dan pantai.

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
| Rumah panggung, dermaga, mercusuar, Jembatan Suramadu | Dibuat sendiri dari primitive Unity lewat script | – |
| Font | LiberationSans (bawaan TextMesh Pro) | SIL OFL |

## Penggunaan AI

Rancangan konsep, starter script C#, script setup scene, dan perbaikan bug disusun dengan bantuan Claude (Anthropic). Semua kode diuji di Unity, dipelajari, dan dimodifikasi oleh anggota kelompok, yang bisa menjelaskan setiap bagiannya.
