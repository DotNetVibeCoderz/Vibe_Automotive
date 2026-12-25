# Baris perintah

```powershell
dotnet tool install -g Gravicode.Automotive.Net.Cli
automotive vehicles
automotive simulate gravi-sedan-15 --test lane-change --speed 90 --csv run.csv
automotive scan --fault Overheating --report report.html
automotive run charging --charger 150 --chart charging.svg
automotive export-cad gravi-sedan-15 sedan.step
```

| Perintah | Opsi |
|---|---|
| `vehicles [id]` | `--json` |
| `simulate <id>` | `--test lane-change\|acceleration\|cycle\|cruise`, `--cycle Urban\|ExtraUrban\|NEDC`, `--speed`, `--friction`, `--payload`, `--csv`, `--save`, `--json` |
| `vin <vin>` | |
| `dtc <kode>` | `--lang en\|id` |
| `scan` | `--fault`, `--report file.md\|file.html`, `--lang`, `--complaint`, `--explain offline\|claude\|azure\|deepseek\|local` |
| `samples` | `--lang` |
| `run <contoh>` | input milik contoh, `--code`, `--json`, `--chart file.svg`, `--lang` |
| `export-cad <id> <berkas>` | |

`scan` memakai kendaraan virtual. Kode keluar 0 berarti berhasil, 1 operasi gagal, dan 2 perintah keliru.

## Model bahasa

| Model | Variabel lingkungan |
|---|---|
| `claude` | `ant auth login` atau `ANTHROPIC_API_KEY`; opsional `ANTHROPIC_WORKSPACE_ID`, `AUTOMOTIVE_CLAUDE_MODEL` |
| `azure` | `AZURE_OPENAI_ENDPOINT`, `AZURE_OPENAI_DEPLOYMENT`, `AZURE_OPENAI_API_KEY` |
| `deepseek` | `DEEPSEEK_API_KEY`; opsional `DEEPSEEK_MODEL` |
| `local` | `AUTOMOTIVE_LOCAL_MODEL`; opsional `AUTOMOTIVE_LOCAL_URL` |

Galeri desktop menerima `--sample id`, `--lang en|id`, `--theme light|dark`, `--screenshot file.png`, dan `--check`.

---

Dibuat oleh Gravicode Studios dipimpin oleh Kang Fadhil.
