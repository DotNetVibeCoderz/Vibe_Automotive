# Command line

```powershell
dotnet tool install -g Gravicode.Automotive.Net.Cli
automotive vehicles
automotive simulate gravi-sedan-15 --test lane-change --speed 90 --csv run.csv
automotive scan --fault Overheating --report report.html
automotive run charging --charger 150 --chart charging.svg
automotive export-cad gravi-sedan-15 sedan.step
```

| Command | Options |
|---|---|
| `vehicles [id]` | `--json` |
| `simulate <id>` | `--test lane-change\|acceleration\|cycle\|cruise`, `--cycle Urban\|ExtraUrban\|NEDC`, `--speed`, `--friction`, `--payload`, `--csv`, `--save`, `--json` |
| `vin <vin>` | |
| `dtc <code>` | `--lang en\|id` |
| `scan` | `--fault`, `--report file.md\|file.html`, `--lang`, `--complaint`, `--explain offline\|claude\|azure\|deepseek\|local` |
| `samples` | `--lang` |
| `run <sample>` | the inputs of the sample, `--code`, `--json`, `--chart file.svg`, `--lang` |
| `export-cad <id> <file>` | |

`scan` uses a virtual vehicle. Exit code 0 means success, 1 a failed operation and 2 a mistake in the command.

## Language models

| Model | Environment variables |
|---|---|
| `claude` | `ant auth login` or `ANTHROPIC_API_KEY`; optional `ANTHROPIC_WORKSPACE_ID`, `AUTOMOTIVE_CLAUDE_MODEL` |
| `azure` | `AZURE_OPENAI_ENDPOINT`, `AZURE_OPENAI_DEPLOYMENT`, `AZURE_OPENAI_API_KEY` |
| `deepseek` | `DEEPSEEK_API_KEY`; optional `DEEPSEEK_MODEL` |
| `local` | `AUTOMOTIVE_LOCAL_MODEL`; optional `AUTOMOTIVE_LOCAL_URL` |

The desktop gallery accepts `--sample id`, `--lang en|id`, `--theme light|dark`, `--screenshot file.png` and `--check`.

---

Created by Gravicode Studios, led by Kang Fadhil.
