<img src="assets/icon-512.png" alt="Ikon Automotive.Net" width="110">

# Automotive.Net

[![NuGet](https://img.shields.io/nuget/v/Gravicode.Automotive.Net)](https://www.nuget.org/packages/Gravicode.Automotive.Net)

Framework .NET 10 modular untuk rekayasa kendaraan, simulasi, diagnostik, manufaktur, AI, dan bisnis otomotif. [English](README.md)

Rancang kendaraan, jalankan dalam simulasi, pindai ECU-nya, buka work order, lalu tulis laporan servis. Semuanya memakai model yang sama dan tanpa perangkat keras.

![Galeri web dengan uji pindah lajur](docs/images/web-home.png)

## Mulai

```powershell
dotnet add package Gravicode.Automotive.Net
```

```csharp
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;

var car = VehicleCatalog.Sedan;
var run = new SimulationRunner().Run(VehicleScenario.AccelerationAndBraking(car, 100));
foreach (var m in run.Metrics) Console.WriteLine($"{m.Name}: {m.Value:0.0} {m.Unit}");
```

Paketnya tersedia di [nuget.org](https://www.nuget.org/packages?q=Gravicode.Automotive.Net):

| Paket | Kegunaan |
|---|---|
| [Gravicode.Automotive.Net](https://www.nuget.org/packages/Gravicode.Automotive.Net) | Semua modul domain |
| [Gravicode.Automotive.Net.Adapters.*](https://www.nuget.org/packages?q=Gravicode.Automotive.Net.Adapters) | Penghubung ke pustaka lain, dipasang satu per satu |
| [Gravicode.Automotive.Net.Templates](https://www.nuget.org/packages/Gravicode.Automotive.Net.Templates) | `dotnet new install Gravicode.Automotive.Net.Templates` |
| [Gravicode.Automotive.Net.Cli](https://www.nuget.org/packages/Gravicode.Automotive.Net.Cli) | `dotnet tool install -g Gravicode.Automotive.Net.Cli` |

Adaptor CAN `Gravicode.Automotive.Net.Adapters.IoTCom` masih preview, jadi tambahkan `--prerelease`.

Nama paket diawali `Gravicode.`, namespace diawali `Automotive.Net`. Templat proyek dijelaskan di [Memulai](docs/id/getting-started.md).

## Isi

- **Modul domain** dalam 30 paket tanpa dependensi pihak ketiga. `Gravicode.Automotive.Net` memuat semuanya.
- **Adaptor** dalam 16 paket untuk CAN dan UDS, Chrono, CAD, ROS 2, SQLite, 3D, grafik, peta, visi komputer, reinforcement learning, model kalimat, numerik, dan Claude.
- **Dua galeri** dengan 44 contoh yang sama: web (Blazor dan Three.js) dan desktop (Avalonia dan ThreeNet). Setiap contoh menampilkan kode yang menghasilkan hasilnya.
- **Alat baris perintah** `automotive` dan empat template `dotnet new`.
- **Aplikasi operasional** untuk bengkel, pabrik, dan armada, dengan akun dan data dalam satu berkas SQLite.
- **Simulator untuk semua perangkat keras**: kendaraan virtual, bus CAN virtual, dan tautan robot simulasi.

| Web | Desktop |
|---|---|
| ![Pindah lajur di galeri web](docs/images/web-lane-change.png) | ![Sel las titik di galeri desktop](docs/images/desktop-weld-cell.png) |
| ![Pengisian cepat di galeri web](docs/images/web-charging.png) | ![Model kendaraan di galeri desktop](docs/images/desktop-vehicle.png) |
| ![Papan bengkel di aplikasi operasional](docs/images/operations-workshop.png) | ![Halaman armada di aplikasi operasional](docs/images/operations-fleet.png) |

## Menjalankan dari kode sumber

Diperlukan .NET SDK 10.0.203 atau lebih baru. Node.js hanya untuk mengubah penampil 3D galeri web, dan Rust hanya untuk membangun ulang kernel native.

```powershell
dotnet build Automotive.Net.slnx
dotnet test Automotive.Net.slnx
dotnet run --project apps/Automotive.Net.Gallery.Web        # http://localhost:5210
dotnet run --project apps/Automotive.Net.Gallery.Desktop
dotnet run --project apps/Automotive.Net.Operations         # http://localhost:5220
```

## Dokumentasi

| Topik | |
|---|---|
| [Memulai](docs/id/getting-started.md) | Simulasi, pemindaian, dan work order pertama |
| [Arsitektur](docs/id/architecture.md) | Lapisan, aturan, performa |
| [Modul dan adaptor](docs/id/modules.md) | Kegunaan setiap paket |
| [Panduan](docs/id/guides.md) | Perangkat nyata, keselamatan, AI, penyimpanan, plugin |
| [Baris perintah](docs/id/cli.md) | Semua perintah |
| [Migrasi](docs/id/migration.md) | Versi, nama pada desain, perubahan |
| [Materi publikasi](docs/marketing/README.id.md) | Gambar, tangkapan layar dengan keterangan, naskah pengumuman |
| [Referensi API](docs/api/README.md) | Tipe dan anggota publik (Inggris) |

[Rencana](PLAN.md) | [Progres](Progress.md) | [Catatan perubahan](CHANGELOG.md) | [Kontribusi](CONTRIBUTING.md) | [Keamanan](SECURITY.md)

## Batasan

Kendaraan, suku cadang, dan harga acuan adalah rekaan. Hasilnya membantu pekerjaan rekayasa dan bukan sertifikasi terhadap standar apa pun. Keluaran AI adalah rekomendasi yang harus dikonfirmasi oleh orang yang kompeten.

Lisensi MIT.

---

Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
