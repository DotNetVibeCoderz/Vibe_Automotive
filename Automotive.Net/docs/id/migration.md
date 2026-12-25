# Migrasi

0.1.0 adalah versi pertama, jadi belum ada rilis lama yang perlu dimigrasikan.

## Versi

Sebelum 1.0, versi minor (0.x) dapat mengubah API. Catatan perubahan memuat setiap perubahan beserta penggantinya. Sejak 1.0, hanya versi mayor yang mengubah API.

## Dari nama pada desain

`solution-design.md` mengusulkan sekitar 100 paket kecil. Paket itu digabung agar aplikasi memerlukan lebih sedikit referensi.

| Desain | Sekarang |
|---|---|
| `Automotive.Net.Intelligence.*` | `Gravicode.Automotive.Net.AI`, `AI.Forecasting`, `AI.Vision`, `AI.RL` |
| `Automotive.Net.Simulation.Chrono` | `Gravicode.Automotive.Net.Adapters.Chrono` |
| Integrasi lain dengan pustaka eksternal | `Gravicode.Automotive.Net.Adapters.*` |
| Subpaket seperti `EV.Battery` atau `Workshop.WorkOrders` | Tipe di paket induknya, misalnya `Gravicode.Automotive.Net.EV` |

## Data tersimpan

JSON menulis besaran beserta satuannya. Berkas simulasi (`.amrun`) diawali versi format. Simpan ekspor CSV untuk data yang diarsipkan.

---

Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
