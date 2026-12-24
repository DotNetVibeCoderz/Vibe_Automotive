# Automotive.Net.Ecu

[All packages](README.md)

## CanDatabase

`class` in `Automotive.Net.Ecu`

A CAN database. Reads the common subset of the DBC format.

| Member | Description |
|---|---|
| `new CanDatabase(IEnumerable<CanMessage> messages)` |  |
| `IReadOnlyList<CanMessage> Messages` |  |
| `bool TryGet(uint id, ref CanMessage message)` |  |
| `CanMessage Message(string name)` |  |
| `CanDatabase ParseDbc(string text)` | Parses BO_, SG_ and VAL_ records. Other DBC sections are ignored; multiplexed signals are rejected. |

## CanMessage

`record` in `Automotive.Net.Ecu`

A CAN message with its signals.

| Member | Description |
|---|---|
| `new CanMessage(uint Id, bool Extended, string Name, int Length, string Sender, IReadOnlyList<CanSignal> Signals)` | A CAN message with its signals. |
| `uint Id` |  |
| `bool Extended` |  |
| `string Name` |  |
| `int Length` |  |
| `string Sender` |  |
| `IReadOnlyList<CanSignal> Signals` |  |
| `CanSignal Signal(string name)` |  |
| `IReadOnlyDictionary<string, double> Decode(ReadOnlySpan<byte> data)` | Decodes every signal of one frame. |
| `byte[] Encode(IReadOnlyDictionary<string, double> values)` | Encodes signals into a frame. Missing signals are zero; values outside the raw range are clamped. |
| `TimeSeries DecodeSeries(string signal, IReadOnlyList<ValueTuple<double, byte[]>> frames)` | Decodes one signal from a recording into a time series. |

## CanSignal

`record` in `Automotive.Net.Ecu`

A signal inside a CAN message, using DBC conventions.

| Member | Description |
|---|---|
| `new CanSignal(string Name, int StartBit, int Length, bool BigEndian, bool Signed, double Factor, double Offset, double Min, double Max, string Unit)` | A signal inside a CAN message, using DBC conventions. |
| `string Name` |  |
| `int StartBit` |  |
| `int Length` |  |
| `bool BigEndian` |  |
| `bool Signed` |  |
| `double Factor` |  |
| `double Offset` |  |
| `double Min` |  |
| `double Max` |  |
| `string Unit` |  |
| `IReadOnlyDictionary<long, string> ValueTable` | Raw value to text, for example gear positions. |

## DtcCode

`struct` in `Automotive.Net.Ecu`

A five-character trouble code such as P0301 (SAE J2012).

| Member | Description |
|---|---|
| `UInt16 Raw` | The two-byte OBD-II representation. |
| `Char System` | P powertrain, C chassis, B body, U network. |
| `bool IsManufacturerSpecific` |  |
| `string Code` |  |
| `DtcCode FromRaw(UInt16 raw)` |  |
| `DtcCode Parse(string text)` |  |
| `bool TryParse(string text, ref DtcCode code)` |  |
| `int CompareTo(DtcCode other)` |  |

## DtcState

`enum` in `Automotive.Net.Ecu`

Whether a code was detected once or has matured.

Values: `Pending`, `Confirmed`, `Permanent`

## EcuInfo

`record` in `Automotive.Net.Ecu`

An ECU that answered discovery.

| Member | Description |
|---|---|
| `new EcuInfo(string Name, uint RequestId, uint ResponseId, string PartNumber = default, string SoftwareVersion = default)` | An ECU that answered discovery. |
| `string Name` |  |
| `uint RequestId` |  |
| `uint ResponseId` |  |
| `string PartNumber` |  |
| `string SoftwareVersion` |  |

## GraviCan

`static class` in `Automotive.Net.Ecu`

CAN database of the virtual vehicle.

| Member | Description |
|---|---|
| `string Dbc` |  |
| `CanDatabase Database` |  |

## IDiagnosticLink

`interface` in `Automotive.Net.Ecu`

Connection to the diagnostic services of a vehicle. The transport and protocol live in the implementation; permission checks live in the diagnostic service that calls it.

| Member | Description |
|---|---|
| `bool IsSimulated` | True when no physical vehicle is attached. |
| `string Description` |  |
| `ValueTask ConnectAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask<IReadOnlyList<EcuInfo>> DiscoverAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask<string> ReadVinAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask<IReadOnlyList<TroubleCode>> ReadTroubleCodesAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask<IReadOnlyList<LiveValue>> SupportedLiveValuesAsync(CancellationToken cancellationToken = default)` |  |
| `ValueTask<double> ReadLiveValueAsync(LiveValue value, CancellationToken cancellationToken = default)` |  |
| `ValueTask ClearTroubleCodesAsync(CancellationToken cancellationToken = default)` | Clears codes. Callers must check the safety policy first. |

## LiveValue

`enum` in `Automotive.Net.Ecu`

Standard live values. The numeric value is the OBD-II mode 01 PID.

Values: `EngineLoad`, `CoolantTemperature`, `IntakePressure`, `EngineRpm`, `VehicleSpeed`, `IntakeTemperature`, `MassAirFlow`, `ThrottlePosition`, `RunTime`, `FuelLevel`, `ModuleVoltage`, `AmbientTemperature`, `OilTemperature`, `FuelRate`

## LiveValues

`static class` in `Automotive.Net.Ecu`

Display names and normal ranges for warm-engine operation.

| Member | Description |
|---|---|
| `ValueTuple<LocalizedText, string, double, double> Describe(LiveValue v)` |  |

## SimulatedDiagnosticLink

`class` in `Automotive.Net.Ecu`

In-process diagnostic link to a `VirtualVehicle`. Needs no CAN stack.

| Member | Description |
|---|---|
| `new SimulatedDiagnosticLink(VirtualVehicle vehicle)` | In-process diagnostic link to a `VirtualVehicle`. Needs no CAN stack. |
| `VirtualVehicle Vehicle` |  |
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

## TroubleCode

`record` in `Automotive.Net.Ecu`

| Member | Description |
|---|---|
| `new TroubleCode(DtcCode Code, DtcState State, string Ecu = "ECM")` |  |
| `DtcCode Code` |  |
| `DtcState State` |  |
| `string Ecu` |  |

## VirtualFault

`enum` in `Automotive.Net.Ecu`

Faults that the virtual vehicle can reproduce, including their effect on live data.

Values: `None`, `CylinderOneMisfire`, `Overheating`, `WeakAlternator`, `VacuumLeak`, `CatalystAging`, `WheelSpeedSensor`

## VirtualVehicle

`class` in `Automotive.Net.Ecu`

Virtual vehicle state behind a simulated link. Thread safe for concurrent readers.

| Member | Description |
|---|---|
| `new VirtualVehicle(Vin vin)` | Virtual vehicle state behind a simulated link. Thread safe for concurrent readers. |
| `Vin Vin` |  |
| `IReadOnlyList<EcuInfo> Ecus` |  |
| `IReadOnlyList<TroubleCode> Codes` |  |
| `IReadOnlyList<LiveValue> Supported` |  |
| `double this[LiveValue key]` |  |
| `void Set(TroubleCode code)` |  |
| `void ClearCodes()` |  |
| `VirtualVehicle Inject(VirtualFault fault)` |  |
