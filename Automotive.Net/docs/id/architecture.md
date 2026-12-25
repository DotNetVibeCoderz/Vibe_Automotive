# Arsitektur

```mermaid
flowchart TD
  F[Foundation] --> E[Engineering] & S[Simulation] & L[Electronics] & M[Manufacturing] & B[Business] & I[Intelligence] & V[Visualization]
  E & S & L & M & B & I & V --> A[Adaptor: pustaka eksternal]
  A --> P[Galeri, baris perintah, aplikasi Anda]
```

## Aturan

- Foundation tidak bergantung pada modul lain. Engineering tidak mengenal dealer atau bengkel.
- Pustaka eksternal hanya ada di `Gravicode.Automotive.Net.Adapters.*`. Aplikasi memilih implementasi yang diperlukan.
- `VehicleDefinition` adalah rancangan. `VehicleInstance` adalah satu kendaraan fisik dengan VIN dan riwayat.
- Modul bekerja sama lewat identifier dan domain event. Outbox mengirim event setelah aplikasi dimulai ulang, dan penerima mengabaikan duplikat.
- Setiap kontrak perangkat keras memiliki simulator.
- Grafik dan adegan 3D berupa data. Galeri web, galeri desktop, dan penulis SVG menggambar model yang sama.

Satuan selalu jelas: besaran seperti `Mass` dan `Length` membawa satuannya, dan angka biasa menyebutkannya pada nama (`OdometerKm`). Adegan memakai meter dengan sumbu Y ke atas. CAD dan Chrono memakai Z ke atas, dan adaptornya melakukan konversi.

## Kernel Rust

`Gravicode.Automotive.Net.Native` memuat versi Rust untuk hitungan rainflow, dekode CAN massal, dan downsampling di Windows x64, Linux x64, dan macOS. Sistem lain memakai versi C# dengan hasil yang sama. `build-native.ps1` membangun pustakanya, dan `AUTOMOTIVE_NATIVE=0` mematikannya.

## Patokan performa

Pengukuran singkat BenchmarkDotNet pada laptop Intel Core i7-8650U, .NET 10, 25 Desember 2026. Hanya tiga iterasi per benchmark, jadi anggap selisih kecil sebagai derau.

| Benchmark | Rust | C# |
|---|---|---|
| Rainflow, 100.000 titik | 1,5 ms, 0,7 MB | 2,4 ms, 2,3 MB |
| Dekode CAN, 100.000 frame | 0,27 ms | 0,28 ms |
| Downsample 100.000 ke 1.000 titik | 0,57 ms | 0,54 ms |

Satu uji pindah lajur ganda memerlukan sekitar 3 ms dan 123 kB. Siklus perkotaan 195 detik memerlukan sekitar 2 ms dan 110 kB. Rust membantu hitungan rainflow; untuk dua kernel lain C# sama cepatnya.

```powershell
dotnet run -c Release --project benchmarks/Automotive.Net.Benchmarks -- --filter '*'
```

---

Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
