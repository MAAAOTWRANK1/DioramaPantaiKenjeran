# Catatan serah-terima: Diorama Pantai Kenjeran

Final project Grafika Komputer ITS, dikerjakan berdua, tenggat sekitar 3 hari. Unity 6.7 LTS (6000.7.0f1), template Universal 3D (URP), Input System (baru), TextMeshPro.

## Sudah selesai dan diuji jalan

- `Tools > Diorama Kenjeran > Setup Scene` (`Assets/Editor/DioramaSceneSetup.cs`) membangun ulang scene `Assets/Scenes/Kenjeran.unity` dari nol. **Jangan edit scene secara manual, karena perubahannya akan tertimpa kalau menu ini dijalankan lagi.** Ubah script setup-nya, lalu jalankan menu ini lagi.
- Isi scene: pantai, laut (tag `Water` + trigger), dermaga, 3 rumah panggung, 2 perahu (`Bobbing`), mercusuar dengan spot light berputar (`Rotator`), 4 pohon kelapa, peti ikan, api unggun (particle), Jembatan Suramadu prosedural (`SuramaduBuilder`), batas tak terlihat, player first-person, HUD, panel info, panel bantuan, GlobalVolume (bloom + ACES).
- Fitur yang sudah diuji di Play: berjalan, klik objek (panel info), lempar batu (klik kanan), siang ke malam (tombol T), lampu Suramadu berpendar di malam hari. Console: 0 error, 0 warning.
- Belum diuji: Q/E untuk memutar, scroll untuk skala, efek percikan saat batu masuk air, dan lompat.

## Script runtime (`Assets/Scripts`)

| Script | Fungsi |
| --- | --- |
| PlayerController | WASD, mouse look, lari, lompat (CharacterController) |
| InteractionController | Raycast dari tengah layar: klik untuk info, Q/E untuk rotasi, scroll untuk skala |
| Interactable | Data objek: nama, deskripsi, sumber aset, batas skala |
| DayNightCycle | Rotasi matahari, lampu malam, emissive, ambient dan reflection |
| Bobbing / Rotator | Animasi perahu dan lampu mercusuar |
| StoneThrower / Splash | Bonus physics dan particle |
| SuramaduBuilder | Bonus procedural modeling (ukuran nyata: bentang 192 + 434 + 192 m, pylon 140 m) |
| UIManager | HUD, info, bantuan (H), pesan misi |
| FishMission / FishPickup | Misi kumpulkan 5 ikan: rotasi dan translasi ikan, trigger, penghitung HUD |

## Langkah berikutnya

1. SELESAI (13 Des): model Kenney CC0 sudah dipasang dari `Assets/Models/Kenney/` (Watercraft: perahu nelayan, perahu dayung, pelampung; Nature: pohon kelapa, semak; Survival: peti, tong, ember, ikan, api unggun, rak bakar ikan, batu, papan penunjuk). Pemasangannya lewat fungsi `Model()` di `DioramaSceneSetup.cs`, dengan placeholder sebagai cadangan. Sudah diuji di Play: 0 error, 0 warning.
2. SELESAI (14 Des): perahu dicat kuning, hijau, dan merah (`Tint()`, material `Assets/Materials/Cat_*`) dengan bendera merah putih, pasir dibuat lebih terang, dan ditambah misi "kumpulkan 5 ikan" (`FishMission.cs`, `FishPickup.cs`, `UIManager.ShowMessage`) dengan penghitung di HUD kanan atas. Ikan ke-1 dan ke-2 sudah diuji bisa diambil; pesan "Misi Selesai" belum diuji.
3. Rumah panggung dan mercusuar tetap dibuat sendiri, tapi dirapikan dengan tekstur dinding dan atap seng. Perahu dicat warna-warni khas Madura lewat material.
4. Buat repo GitHub, isi tabel sumber aset dan catatan penggunaan AI di README.
5. Rekam video demo 2–3 menit, ditutup dengan Suramadu di malam hari. Buat slide sesuai 10 bagian format dosen.

Rencana lengkap ada di dokumen rancangan "Rancangan Final Project Grafika Komputer: Diorama Pantai Kenjeran".
