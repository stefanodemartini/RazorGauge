$sp = "C:\Users\Stefano\AppData\Local\Temp\claude\114d14157a3ae3be\8a8bb9bd-ff41-41ae-a179-1a69efb7f908\scratchpad"
$t0 = Get-Date; $rows = @()
while (((Get-Date) - $t0).TotalMinutes -lt 30) {
  try {
    $j = (Invoke-WebRequest -Uri "http://192.168.1.239/gauge" -TimeoutSec 5 -UseBasicParsing).Content | ConvertFrom-Json
    $rows += [pscustomobject]@{ t=[math]::Round(((Get-Date)-$t0).TotalSeconds); ok=$j.ok; diam=$j.diam; edge=$j.edge; center=$j.center; k=$j.k; flat=$j.flat; peak=$j.peak; norm=($j.norm -join ',') }
  } catch {}
  Start-Sleep -Seconds 10
}
$rows | ConvertTo-Json -Depth 3 | Set-Content -Encoding utf8 "$sp\profili\fly112_30min.json"
"fatto: $($rows.Count) letture"
