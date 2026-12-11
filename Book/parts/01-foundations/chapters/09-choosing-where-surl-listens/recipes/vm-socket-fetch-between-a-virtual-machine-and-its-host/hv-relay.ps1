# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Listens on a Hyper-V socket in this machine's loopback partition, under the given service
# GUID, and relays each connection to a TCP port on 127.0.0.1, one at a time, until it is
# stopped. It plays the service inside the virtual machine.
# Usage: pwsh -NoProfile -File hv-relay.ps1 <service GUID> <port>
param([string]$Service, [int]$Port)
$ErrorActionPreference = 'Stop'

# .NET knows no Hyper-V socket address, so this one writes SOCKADDR_HV itself: the family
# (34, AF_HYPERV), two reserved bytes, the VM ID and the service ID.
Add-Type -TypeDefinition @'
using System;
using System.Net;
using System.Net.Sockets;

public sealed class HyperVSocketEndPoint : EndPoint
{
    public const AddressFamily HyperV = (AddressFamily)34;
    public const ProtocolType Raw = (ProtocolType)1;
    public static readonly Guid Loopback = new Guid("e0e16197-dd56-4a10-9195-5ee7a155a838");

    public HyperVSocketEndPoint(Guid vmId, Guid serviceId)
    {
        VmId = vmId;
        ServiceId = serviceId;
    }

    public Guid VmId { get; }
    public Guid ServiceId { get; }
    public override AddressFamily AddressFamily => HyperV;

    public override SocketAddress Serialize()
    {
        var address = new SocketAddress(HyperV, 36);
        byte[] vmBytes = VmId.ToByteArray();
        byte[] serviceBytes = ServiceId.ToByteArray();
        for (int index = 0; index < 16; index++)
        {
            address[4 + index] = vmBytes[index];
            address[20 + index] = serviceBytes[index];
        }
        return address;
    }

    public override EndPoint Create(SocketAddress address) => this;
}
'@

$listener = [Net.Sockets.Socket]::new([HyperVSocketEndPoint]::HyperV, 'Stream', [HyperVSocketEndPoint]::Raw)
$listener.Bind([HyperVSocketEndPoint]::new([HyperVSocketEndPoint]::Loopback, [Guid]$Service))
$listener.Listen(4)
# The socket listens from here on: say so, for the script that waits on this line.
[Console]::Out.WriteLine("Relaying Hyper-V socket loopback:$Service to 127.0.0.1:$Port")
[Console]::Out.Flush()

while ($true) {
    $guest = $listener.Accept()
    $tcp = [Net.Sockets.TcpClient]::new('127.0.0.1', $Port)
    $toServer = [Net.Sockets.NetworkStream]::new($guest, $true).CopyToAsync($tcp.GetStream())
    $toClient = $tcp.GetStream().CopyToAsync([Net.Sockets.NetworkStream]::new($guest, $false))
    $finished = [Threading.Tasks.Task]::WaitAny([Threading.Tasks.Task[]]@($toServer, $toClient))
    # The server finished first: send the rest of its answer, then end the guest's side.
    if ($finished -eq 1) { try { $toClient.Wait(); $guest.Shutdown('Send') } catch { } }
    $tcp.Dispose()
    $guest.Dispose()
}
