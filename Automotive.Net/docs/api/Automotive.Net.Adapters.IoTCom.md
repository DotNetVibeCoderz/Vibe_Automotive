# Automotive.Net.Adapters.IoTCom

[All packages](README.md)

## IoTComDiagnosticLink

`class` in `Automotive.Net.Adapters.IoTCom`

Diagnostic link over CAN: OBD-II and UDS on ISO-TP, through any IoTCom.Net CAN interface.

| Member | Description |
|---|---|
| `new IoTComDiagnosticLink(ICanBus bus, bool simulated, string description, uint requestId = 2016, uint responseId = 2024, TimeSpan? responseTimeout = default)` | Diagnostic link over CAN: OBD-II and UDS on ISO-TP, through any IoTCom.Net CAN interface. |
| `bool IsSimulated` |  |
| `string Description` |  |
| `ValueTask ConnectAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask<IReadOnlyList<EcuInfo>> DiscoverAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask<string> ReadVinAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask<IReadOnlyList<TroubleCode>> ReadTroubleCodesAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask<IReadOnlyList<LiveValue>> SupportedLiveValuesAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask<double> ReadLiveValueAsync(LiveValue value, CancellationToken cancellationToken = default)` |  |
| `ValueTask ClearTroubleCodesAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask DisposeAsync()` |  |

## VirtualCanVehicle

`class` in `Automotive.Net.Adapters.IoTCom`

A complete ECU on a virtual CAN bus: real ISO-TP and UDS frames without hardware.

| Member | Description |
|---|---|
| `IDiagnosticLink Link` |  |
| `Task<VirtualCanVehicle> StartAsync(Vin vin, IEnumerable<TroubleCode> codes = default, CancellationToken cancellationToken = default)` |  |
| `ValueTask DisposeAsync()` |  |
