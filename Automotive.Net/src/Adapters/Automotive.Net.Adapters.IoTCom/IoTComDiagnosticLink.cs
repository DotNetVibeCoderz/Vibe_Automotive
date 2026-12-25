using Automotive.Net.Core;
using Automotive.Net.Ecu;
using IoTCom.Net.Protocols.Uds;
using IoTCom.Net.Transport.Can;

namespace Automotive.Net.Adapters.IoTCom;

/// <summary>Diagnostic link over CAN: OBD-II and UDS on ISO-TP, through any IoTCom.Net CAN interface.</summary>
/// <param name="simulated">True when no physical vehicle is attached to the bus.</param>
/// <param name="responseTimeout">Longest wait for an answer; 500 ms by default. Some vehicles need more.</param>
public sealed class IoTComDiagnosticLink(ICanBus bus, bool simulated, string description, uint requestId = 0x7E0, uint responseId = 0x7E8, TimeSpan? responseTimeout = null) : IDiagnosticLink
{
    private ObdClient? _obd;
    private UdsClient? _uds;

    public bool IsSimulated => simulated;
    public string Description => description;

    private ObdClient Obd => _obd ?? throw new InvalidOperationException("Call ConnectAsync first.");

    public async ValueTask ConnectAsync(CancellationToken cancellationToken = default)
    {
        if (_obd is not null) return;
        // The caller's safety policy decides about clearing codes, so the client itself is not read-only.
        var obd = ObdClient.Create(bus, o => { o.EcuRequestId = requestId; o.ResponseId = responseId; o.ReadOnly = false; if (responseTimeout is { } t) o.Timeout = t; });
        await obd.ConnectAsync(cancellationToken).ConfigureAwait(false);
        _obd = obd;
        _uds = UdsClient.Create(bus, o => { o.RequestId = requestId; o.ResponseId = responseId; if (responseTimeout is { } t) o.P2 = t; });
        await _uds.ConnectAsync(cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<IReadOnlyList<EcuInfo>> DiscoverAsync(CancellationToken cancellationToken = default)
    {
        string? part = null, software = null;
        try
        {
            part = await _uds!.ReadStringAsync(UdsDid.SparePartNumber, cancellationToken).ConfigureAwait(false);
            software = await _uds.ReadStringAsync(UdsDid.SoftwareVersion, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception e) when (e is not OperationCanceledException) { /* identification data is optional */ }
        return [new("ECM", requestId, responseId, part?.Trim(), software?.Trim())];
    }

    public async ValueTask<string> ReadVinAsync(CancellationToken cancellationToken = default) => (await Obd.ReadVinAsync(cancellationToken).ConfigureAwait(false)).Trim('\0', ' ');

    public async ValueTask<IReadOnlyList<TroubleCode>> ReadTroubleCodesAsync(CancellationToken cancellationToken = default)
    {
        var confirmed = await Obd.ReadDtcsAsync(cancellationToken).ConfigureAwait(false);
        var pending = await Obd.ReadPendingDtcsAsync(cancellationToken).ConfigureAwait(false);
        // IoTCom keeps the UDS three-byte form; the two high bytes are the OBD code.
        var codes = confirmed.Select(d => new TroubleCode(DtcCode.FromRaw((ushort)(d.Code >> 8)), DtcState.Confirmed)).ToList();
        codes.AddRange(pending.Select(d => new TroubleCode(DtcCode.FromRaw((ushort)(d.Code >> 8)), DtcState.Pending)).Where(p => codes.All(c => c.Code != p.Code)));
        return codes;
    }

    public async ValueTask<IReadOnlyList<LiveValue>> SupportedLiveValuesAsync(CancellationToken cancellationToken = default)
    {
        var supported = (await Obd.GetSupportedPidsAsync(cancellationToken).ConfigureAwait(false)).Select(p => (byte)p).ToHashSet();
        return [.. Enum.GetValues<LiveValue>().Where(v => supported.Contains((byte)v) && ObdPids.All.ContainsKey((byte)v))];
    }

    public async ValueTask<double> ReadLiveValueAsync(LiveValue value, CancellationToken cancellationToken = default) =>
        (await Obd.ReadPidAsync(ObdPids.All[(byte)value], cancellationToken).ConfigureAwait(false)).Value;

    public async ValueTask ClearTroubleCodesAsync(CancellationToken cancellationToken = default) => await Obd.ClearDtcsAsync(cancellationToken).ConfigureAwait(false);

    public async ValueTask DisposeAsync()
    {
        if (_uds is IAsyncDisposable u) await u.DisposeAsync().ConfigureAwait(false);
        if (_obd is IAsyncDisposable o) await o.DisposeAsync().ConfigureAwait(false);
    }
}

/// <summary>A complete ECU on a virtual CAN bus: real ISO-TP and UDS frames without hardware.</summary>
public sealed class VirtualCanVehicle : IAsyncDisposable
{
    private readonly EcuSimulator _ecu;
    private readonly List<IAsyncDisposable> _nodes;

    private VirtualCanVehicle(EcuSimulator ecu, IDiagnosticLink link, List<IAsyncDisposable> nodes) => (_ecu, Link, _nodes) = (ecu, link, nodes);

    public IDiagnosticLink Link { get; }

    public static async Task<VirtualCanVehicle> StartAsync(Vin vin, IEnumerable<TroubleCode>? codes = null, CancellationToken cancellationToken = default)
    {
        var network = new VirtualCanNetwork($"automotive-{Guid.NewGuid():N}");
        var ecuNode = network.CreateNode(); var testerNode = network.CreateNode();
        await ecuNode.ConnectAsync(cancellationToken).ConfigureAwait(false);
        await testerNode.ConnectAsync(cancellationToken).ConfigureAwait(false);
        var ecu = EcuSimulator.Create(ecuNode, o => { o.Vin = vin.Value; o.PartNumber = "GRV-ECM-1500"; o.SoftwareVersion = "1.4.2"; });
        ecu.Vehicle.WarmUp();
        foreach (var c in codes ?? []) ecu.SetDtc(Dtc.Parse(c.Code.Code, c.State == DtcState.Pending ? DtcStatus.Pending : DtcStatus.Confirmed));
        await ecu.StartAsync(cancellationToken).ConfigureAwait(false);
        // The virtual ECU shares the thread pool with the application, so a busy computer can delay it.
        return new(ecu, new IoTComDiagnosticLink(testerNode, true, "Virtual CAN bus (IoTCom.Net, ISO-TP)", responseTimeout: TimeSpan.FromSeconds(10)), [testerNode, ecuNode]);
    }

    public async ValueTask DisposeAsync()
    {
        await Link.DisposeAsync().ConfigureAwait(false);
        await _ecu.StopAsync().ConfigureAwait(false);
        foreach (var n in _nodes) await n.DisposeAsync().ConfigureAwait(false);
    }
}
