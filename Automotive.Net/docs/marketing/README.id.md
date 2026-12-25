# Materi publikasi

Teks dan gambar untuk mengumumkan Automotive.Net 0.2.0. [English](README.md)

![Sedan hijau kebiruan yang berubah menjadi gambar potongan teknik dengan baterai dan suspensi](images/banner-id.jpg)

## Gambar

| Gambar | Ukuran | Pemakaian | Teks alternatif |
|---|---|---|---|
| [banner](images/banner-id.jpg) | 1200 x 630 | Pratinjau tautan, kepala blog | Sedan hijau kebiruan yang berubah menjadi gambar potongan teknik dengan baterai dan suspensi |
| [flow](images/flow-id.jpg) | 1600 x 900 | Slide, LinkedIn, X | Meja desain, lintasan uji, bengkel, dan depo armada yang tersambung satu kabel |
| [lane-change](images/lane-change-id.jpg) | 1080 x 1080 | Instagram, Facebook | Mobil dari atas pada lintasan berbentuk S di antara kerucut |

![Meja desain, lintasan uji, bengkel, dan depo armada yang tersambung satu kabel](images/flow-id.jpg)

Enam slide potret (1080 x 1350) untuk Instagram atau dokumen LinkedIn. Unggah dengan urutan ini:

| 1 | 2 | 3 |
|---|---|---|
| ![Slide 1](images/carousel-1-id.jpg) | ![Slide 2](images/carousel-2-id.jpg) | ![Slide 3](images/carousel-3-id.jpg) |
| ![Slide 4](images/carousel-4-id.jpg) | ![Slide 5](images/carousel-5-id.jpg) | ![Slide 6](images/carousel-6-id.jpg) |

Folder [illustrations](illustrations) berisi gambar tanpa teks untuk tata letak Anda sendiri.

## Tangkapan layar dan keterangan

Semua tangkapan layar berasal dari aplikasi yang berjalan dengan data simulasi.

![Pindah lajur ganda](screenshots/lane-change-id.jpg)

**Pindah lajur ganda.** Model pengemudi mengarahkan sedan melewati kerucut pada 80 km/jam. Simpangan terbesar 0,37 m.

![Pengisian cepat](screenshots/charging-id.jpg)

**Pengisian cepat.** Pengisi 100 kW mengisi e-Hatch 50 dari 10 ke 80 persen dalam 31 menit. Dayanya turun setelah sekitar separuh.

![Pindai kendaraan](screenshots/ecu-scan-id.jpg)

**Pindai kendaraan.** Mobil virtual dengan misfire melaporkan P0300 dan P0301, lalu framework menyarankan pemeriksaan berikutnya.

![Pemeriksaan cat](screenshots/surface-inspection-id.jpg)

**Pemeriksaan cat.** Menemukan lima dari lima cacat simulasi pada citra panel buatan.

![Sel las titik](screenshots/weld-cell-id.jpg)

**Sel las titik.** Robot simulasi menjangkau delapan dari delapan titik las dalam siklus 14,7 detik.

![Papan bengkel](screenshots/ops-workshop-id.jpg)

**Papan bengkel.** Perbaikan tidak dapat dimulai selama suku cadangnya habis.

![Lini paket baterai](screenshots/ops-factory-id.jpg)

**Lini paket baterai.** Setiap unit menyimpan lot selnya, sehingga lot itu dapat dilacak kemudian.

![Perawatan armada](screenshots/ops-fleet-id.jpg)

**Perawatan armada.** Jadwal servis mengikuti kalender dan odometer, lalu dikirim ke bengkel dengan satu klik.

## Artikel pengumuman

### Automotive.Net: satu model kendaraan, dari desain sampai bengkel

Perangkat lunak otomotif biasanya terpisah-pisah. Alat simulasi punya gambaran mobil sendiri, alat diagnostik punya yang lain, dan sistem bengkel hanya mengenal nomor polisi. Automotive.Net adalah framework .NET 10 sumber terbuka yang membuat semua bagian itu memakai data kendaraan yang sama.

Definisikan kendaraan dalam C#, jalankan uji pindah lajur, beri gangguan misfire, lalu pindai. Hasilnya berupa kode masalah dan saran perbaikan. Saran itu menjadi perintah kerja lengkap dengan suku cadang, jasa, dan pajak, lalu berakhir sebagai laporan servis. Semuanya berjalan dengan kendaraan virtual, jadi Anda bisa mulai tanpa perangkat keras.

```csharp
using Automotive.Net.Simulation;
using Automotive.Net.Vehicles;

var run = new SimulationRunner().Run(VehicleScenario.AccelerationAndBraking(VehicleCatalog.Sedan, 100));
foreach (var m in run.Metrics) Console.WriteLine($"{m.Name}: {m.Value:0.0} {m.Unit}");
```

Ke-30 paket domainnya tidak punya dependensi pihak ketiga. Adaptor menghubungkannya ke CAN, CAD, ROS 2, SQLite, peta, dan model bahasa jika diperlukan. Galeri web dan desktop memuat 41 contoh, dan setiap contoh menampilkan kode di balik hasilnya.

Versi 0.2.0 menambahkan jarak jalan untuk perencanaan rute, kemiringan jalan dari peta elevasi, perjalanan di globe 3D, pencarian perbaikan serupa, serta aplikasi web untuk bengkel, pabrik, dan armada.

Ini masih versi awal. Simulasinya belum dibandingkan dengan pengukuran mobil sungguhan, dan diagnostiknya baru diuji dengan kendaraan virtual. Jika Anda punya antarmuka CAN atau data ukur, hasil uji Anda akan sangat membantu.

```powershell
dotnet add package Gravicode.Automotive.Net
dotnet new install Gravicode.Automotive.Net.Templates
```

## Naskah unggahan

**LinkedIn atau Facebook** (dengan carousel)

> Satu model mobil untuk simulasi, satu lagi untuk diagnostik, satu lagi untuk bengkel. Kami ingin cukup satu.
>
> Automotive.Net adalah framework .NET 10 sumber terbuka yang membawa kendaraan yang sama dari desain sampai laporan servis. Simulasikan pindah lajur, pindai ECU virtual, buka perintah kerja, rencanakan armada. Tidak perlu perangkat keras untuk mulai.
>
> 0.2.0 sudah ada di NuGet, dengan 41 contoh dalam bahasa Indonesia dan Inggris. Kami mencari teman-teman yang punya antarmuka CAN atau data ukur kendaraan untuk ikut menguji.
>
> https://github.com/DotNetVibeCoderz/Vibe_Automotive/tree/main/Automotive.Net
>
> #dotnet #csharp #otomotif #opensource

**X** (dengan gambar pindah lajur)

> Uji pindah lajur tanpa lintasan uji.
>
> Automotive.Net 0.2.0: paket .NET 10 sumber terbuka untuk simulasi kendaraan, diagnostik, manufaktur, dan armada.
>
> dotnet add package Gravicode.Automotive.Net

**WhatsApp atau Telegram**

> Automotive.Net 0.2.0 sudah rilis: framework .NET 10 sumber terbuka untuk simulasi kendaraan, diagnostik, bengkel, dan armada. Ada kendaraan virtualnya, jadi bisa dicoba tanpa perangkat keras. https://github.com/DotNetVibeCoderz/Vibe_Automotive/tree/main/Automotive.Net

## Fakta yang boleh dipakai

| Topik | Fakta |
|---|---|
| Paket | 49: 30 modul domain, satu paket yang memuat semuanya, 16 adaptor, alat baris perintah, dan templat |
| Contoh | 41, di galeri web dan desktop, dalam bahasa Indonesia dan Inggris |
| Platform | .NET 10. Pengujian otomatis berjalan di Windows, Linux, dan macOS |
| Lisensi | MIT |
| Kredit | Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil |

## Jangan diklaim

- Sudah terbukti pada kendaraan atau robot sungguhan. Belum ada uji dengan perangkat keras.
- Hasilnya menggantikan pengukuran, uji tabrak, atau alat bersertifikat.
- Pemantau perhatian adalah sistem keselamatan. Pengujiannya memakai data buatan dan satu foto.
- Aplikasi operasional siap dibuka ke internet. Versi 0.2.0 belum punya login; versi sesudahnya perlu dipasang di belakang HTTPS.

Ilustrasinya dibuat dengan GPT Image. Judulnya ditambahkan kemudian dengan font proyek. Sebutkan hal ini jika platform meminta label untuk gambar buatan AI.

Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
