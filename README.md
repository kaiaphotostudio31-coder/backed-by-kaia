# Backed by Kaia

Aplikasi Windows sederhana untuk backup foto dari SD card di studio.

- Folder otomatis: `YYYYMMDD <Pas Foto|Self Photo> <Nama customer>`, contoh `20261215 Pas Foto Kak Zahra`
- Kartu SD hanya dibaca, tidak pernah diubah atau dihapus
- Setiap file dicek ulang (MD5) setelah dicopy
- Foto yang sudah pernah dicopy dilewati
- Backup kedua opsional (misal hardisk eksternal)

Cara pakai untuk staf: lihat [CARA-PAKAI.txt](CARA-PAKAI.txt).

## Build

Butuh Windows 10/11 (.NET Framework 4.x sudah bawaan).

- **Windows:** dobel klik `build.bat` → hasil di `dist\BackedByKaia.exe`
- **Linux/macOS (Mono):** `./build.sh`
- **GitHub Actions:** setiap push ke `main`, file `.exe` siap unduh di tab *Actions* → run terbaru → *Artifacts*.

Pengaturan dan riwayat tersimpan di `%APPDATA%\BackedByKaia\`.

## Lisensi

MIT. Lihat [LICENSE](LICENSE).
