param([string]$Out, [int]$Minutes = 15)
$ws = [System.Net.WebSockets.ClientWebSocket]::new()
$ct = [Threading.CancellationToken]::None
$ws.ConnectAsync([Uri]"ws://192.168.1.239:81", $ct).Wait()
$buf = New-Object byte[] 65536
$sw = [IO.StreamWriter]::new($Out)
$end = (Get-Date).AddMinutes($Minutes)
while ((Get-Date) -lt $end -and $ws.State -eq 'Open') {
  $t = $ws.ReceiveAsync([ArraySegment[byte]]::new($buf), $ct)
  if (-not $t.Wait(3000)) { continue }
  $s = [Text.Encoding]::UTF8.GetString($buf, 0, $t.Result.Count)
  if ($s -match '"cm"|scan|speed|goto') { $sw.WriteLine(([DateTime]::Now.ToString('HH:mm:ss.fff')) + "`t" + $s); $sw.Flush() }
}
$sw.Close(); "ws fine"
