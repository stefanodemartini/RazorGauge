param([string]$Cmd, [int]$WaitSec = 15)
$ws = [System.Net.WebSockets.ClientWebSocket]::new()
$ct = [Threading.CancellationToken]::None
$ws.ConnectAsync([Uri]"ws://192.168.1.239:81", $ct).Wait()
$b = [Text.Encoding]::UTF8.GetBytes($Cmd)
$ws.SendAsync([ArraySegment[byte]]::new($b), 'Text', $true, $ct).Wait()
$buf = New-Object byte[] 65536
$end = (Get-Date).AddSeconds($WaitSec)
while ((Get-Date) -lt $end) {
  $t = $ws.ReceiveAsync([ArraySegment[byte]]::new($buf), $ct)
  if (-not $t.Wait(2000)) { continue }
  $s = [Text.Encoding]::UTF8.GetString($buf, 0, $t.Result.Count)
  if ($s -match 'gauge') { $s }
  if ($s -match "$Cmd OK|$Cmd\:") { break }
}
$ws.Dispose()
