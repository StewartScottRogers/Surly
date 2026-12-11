# Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See Book/LICENSE-CODE.txt.
# Relays the Windows named pipe \\.\pipe\<name> to a TCP port on 127.0.0.1, one connection at
# a time, until it is stopped. It plays the Windows service that answers on a pipe.
# Usage: pwsh -NoProfile -File pipe-relay.ps1 <name> <port>
param([string]$Name, [int]$Port)
$ErrorActionPreference = 'Stop'
$announced = $false
while ($true) {
    $pipe = [IO.Pipes.NamedPipeServerStream]::new($Name, 'InOut', 1, 'Byte', 'Asynchronous')
    if (-not $announced) {
        # The pipe exists from here on: say so, for the script that waits on this line.
        [Console]::Out.WriteLine("Relaying \\.\pipe\$Name to 127.0.0.1:$Port")
        [Console]::Out.Flush()
        $announced = $true
    }
    $pipe.WaitForConnection()
    $tcp = [Net.Sockets.TcpClient]::new('127.0.0.1', $Port)
    $socket = $tcp.GetStream()
    $toServer = $pipe.CopyToAsync($socket)
    $toClient = $socket.CopyToAsync($pipe)
    $finished = [Threading.Tasks.Task]::WaitAny([Threading.Tasks.Task[]]@($toServer, $toClient))
    # The server finished first: let the client read the rest before the pipe closes.
    if ($finished -eq 1) { try { $pipe.WaitForPipeDrain() } catch { } }
    $tcp.Dispose()
    $pipe.Dispose()
}
