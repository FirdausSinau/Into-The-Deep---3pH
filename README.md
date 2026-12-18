# Hutan Senja — Starter Modul 5: Polish, Playtest & Proyek Akhir

Proyek Godot 4.7 (C#/.NET) untuk course **Build a Walking Simulator with Godot**.
Folder ini adalah titik awal **Modul 5 — Polish, Playtest & Proyek Akhir**.

## Cara membuka

Sama seperti starter sebelumnya: ekstrak, lalu **Import** `project.godot` dari Project Manager, tunggu impor dan build C# selesai, tekan **Play** (F5).

## Apa yang sudah ada di starter ini

| Folder / berkas | Isi |
| --- | --- |
| Hasil Modul 1–4 | Permainan lengkap dengan suara: gerakan, interaksi, ambience, footsteps |
| `audio/`, `default_bus_layout.tres` | Sistem audio dari Modul 4 |

Permainan sudah bisa dimainkan dari awal sampai akhir, tetapi belum punya layar mulai,
menu jeda, maupun sentuhan akhir.

## Apa yang akan Anda buat di modul ini

- Layar mulai dan **menu jeda** (Lanjutkan / Mulai Ulang / Keluar) dengan `GetTree().Paused`.
- `world/Main.cs`: mereset progres setiap kali scene dimuat.
- Head bob dan FOV yang melebar saat berlari.
- **Ending sinematik** (`world/EndingController.cs`): kabut sirna, langit cerah, layar akhir.
- Pengukuran performa, lalu **proyek akhir** mahasiswa.

Ikuti langkah-langkahnya di handout Modul 5. Bila gagal di tengah jalan, bandingkan
pekerjaan Anda dengan starter modul berikutnya (isi awalnya = hasil akhir modul ini).
