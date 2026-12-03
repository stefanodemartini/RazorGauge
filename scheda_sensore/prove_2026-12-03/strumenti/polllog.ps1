param([string]$Out, [int]$Minutes = 15)
$sw = [IO.StreamWriter]::new($Out)
$end = (Get-Date).AddMinutes($Minutes)
while ((Get-Date) -lt $end) {
  try { $j = (Invoke-WebRequest -Uri "http://192.168.1.239/gauge" -TimeoutSec 3 -UseBasicParsing).Content | ConvertFrom-Json
        $sw.WriteLine("{0}`t{1}`t{2}`t{3}`t{4}`t{5}`t{6}" -f ([DateTime]::Now.ToString('HH:mm:ss.fff')), $j.n, $j.ok, $j.diam, $j.edge, $j.center, $j.k); $sw.Flush() } catch {}
  Start-Sleep -Milliseconds 150
}
$sw.Close(); "poll fine"
