# Modul dan adaptor

Nama paket diawali `Gravicode.`, sedangkan namespace dan assembly tidak. Paket `Gravicode.Automotive.Net.EV` berisi namespace `Automotive.Net.EV`.

`Gravicode.Automotive.Net` mereferensikan semua modul di tabel ini. Anda juga dapat memasangnya satu per satu.

| Paket | Lapisan | Isi |
|---|---|---|
| `Gravicode.Automotive.Net.Units` | Foundation | Besaran fisika tanpa alokasi, dengan konversi, parsing, dan JSON |
| `Gravicode.Automotive.Net.Abstractions` | Foundation | Event, repository, mode operasi, kebijakan keselamatan, jejak audit |
| `Gravicode.Automotive.Net.Core` | Foundation | VIN, uang, event bus, outbox, validasi, serialisasi |
| `Gravicode.Automotive.Net.Signals` | Foundation | Deret waktu, resampling, statistik, CSV |
| `Gravicode.Automotive.Net.Vehicles` | Foundation | Definisi kendaraan, kendaraan fisik, katalog acuan |
| `Gravicode.Automotive.Net.Components` | Foundation | Komponen, revisi, bill of materials, material |
| `Gravicode.Automotive.Net.Native` | Foundation | Kernel Rust dengan cadangan C# |
| `Gravicode.Automotive.Net.Design` | Engineering | Geometri parametrik, kinematika suspensi, packaging |
| `Gravicode.Automotive.Net.Mechanics` | Engineering | Tegangan, balok, kelelahan, getaran, kenyamanan, panas |
| `Gravicode.Automotive.Net.Engine` | Engineering | Siklus pembakaran, pelepasan panas, peta performa dan bahan bakar |
| `Gravicode.Automotive.Net.Powertrain` | Engineering | Rasio gigi, traksi, perpindahan gigi, manajemen energi hybrid |
| `Gravicode.Automotive.Net.EV` | Engineering | Paket baterai, SOC dan SOH, pengisian, motor, penuaan, jarak tempuh |
| `Gravicode.Automotive.Net.Simulation` | Simulation | Skenario, siklus berkendara, runner, metrik, sweep |
| `Gravicode.Automotive.Net.Simulation.Replay` | Simulation | Berkas simulasi ringkas dan pemutaran ulang |
| `Gravicode.Automotive.Net.Ecu` | Electronics | Sinyal CAN (DBC), codec, kontrak diagnostik, kendaraan virtual |
| `Gravicode.Automotive.Net.Diagnostics` | Electronics | Sesi, pengetahuan kode gangguan, skor kesehatan, laporan |
| `Gravicode.Automotive.Net.Telematics` | Electronics | Perjalanan, geofence, perilaku pengemudi, buffer offline |
| `Gravicode.Automotive.Net.Manufacturing` | Manufacturing | Order, OEE, penyeimbangan lini, penjadwalan |
| `Gravicode.Automotive.Net.Manufacturing.MES` | Manufacturing | Eksekusi lantai produksi, ketertelusuran nomor seri |
| `Gravicode.Automotive.Net.Manufacturing.Quality` | Manufacturing | Kendali proses, kapabilitas, inspeksi, cacat |
| `Gravicode.Automotive.Net.Manufacturing.Robotics` | Manufacturing | Kinematika lengan, lintasan, sel las |
| `Gravicode.Automotive.Net.Parts` | Business | Katalog, supersesi, kecocokan, persediaan, pengadaan |
| `Gravicode.Automotive.Net.Workshop` | Business | Booking, work order, estimasi, garansi, laporan servis |
| `Gravicode.Automotive.Net.Dealer` | Business | Stok, penawaran, pembiayaan, tukar tambah, pipeline penjualan |
| `Gravicode.Automotive.Net.Fleet` | Business | Utilisasi, rencana perawatan, biaya, rute |
| `Gravicode.Automotive.Net.AI` | Intelligence | Asisten diagnostik, klien model, perawatan prediktif, anomali |
| `Gravicode.Automotive.Net.AI.Forecasting` | Intelligence | Peramalan permintaan dengan backtest |
| `Gravicode.Automotive.Net.AI.Vision` | Intelligence | Pipeline dan kontrak inspeksi permukaan |
| `Gravicode.Automotive.Net.AI.RL` | Intelligence | Lingkungan pembelajaran dan pengawas keselamatan |
| `Gravicode.Automotive.Net.Visualization` | Visualization | Grafik dan adegan 3D tanpa renderer, keluaran SVG |

## Adaptor

| Paket | Pustaka | Kegunaan |
|---|---|---|
| `Gravicode.Automotive.Net.Adapters.IoTCom` | IoTCom.Net | OBD-II dan UDS lewat CAN, ECU virtual di bus CAN |
| `Gravicode.Automotive.Net.Adapters.Chrono` | Chrono.Net | Dinamika kendaraan multibody (Windows x64) |
| `Gravicode.Automotive.Net.Adapters.GravicodeScience` | Gravicode.Science | Filter, spektrum, identifikasi beban jalan |
| `Gravicode.Automotive.Net.Adapters.RLNet` | Gravicode.RLNet | Pelatihan agen untuk lingkungan RL |
| `Gravicode.Automotive.Net.Adapters.CAD` | Gravicode.CAD | Pertukaran STEP, STL, dan glTF |
| `Gravicode.Automotive.Net.Adapters.Three` | ThreeNet | Render 3D untuk adegan |
| `Gravicode.Automotive.Net.Adapters.Charts` | Gravicode.Matplotlib.Net | Grafik PNG, SVG, dan PDF |
| `Gravicode.Automotive.Net.Adapters.ROS2` | ROS2.Net | Lintasan sendi robot |
| `Gravicode.Automotive.Net.Adapters.Sqlite` | Microsoft.Data.Sqlite | Repository dan outbox offline |
| `Gravicode.Automotive.Net.Adapters.Anthropic` | Anthropic | Claude untuk asisten diagnostik |
| `Gravicode.Automotive.Net.Adapters.Plotly` | Gravicode.Plotly.Net | Grafik HTML interaktif |
| `Gravicode.Automotive.Net.Adapters.GeoPandas` | GeoPandas.Net | Jarak jaringan jalan untuk perencanaan rute |
| `Gravicode.Automotive.Net.Adapters.GDAL` | Gravicode.GDAL.Net | Kemiringan jalan dari peta elevasi |
| `Gravicode.Automotive.Net.Adapters.Cesium` | Cesium.Net | Perjalanan, geofence, dan rute di globe 3D |
| `Gravicode.Automotive.Net.Adapters.MediaPipe` | Gravicode.MediaPipeNet | Pelacakan mata untuk pemantau perhatian pengemudi |
| `Gravicode.Automotive.Net.Adapters.HFNet` | Gravicode.HFNet | Model kalimat untuk mencari kasus perbaikan |

`Adapters.IoTCom` berstatus preview karena IoTCom.Net juga preview. `Adapters.ROS2` memakai format ROS2.Net 0.1.0; pengujiannya dilakukan antara dua konteks pustaka itu, bukan dengan robot fisik.

---

Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
