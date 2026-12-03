param([string]$Name, [int]$N = 60)
$dir = "C:\Users\Stefano\AppData\Local\Temp\claude\114d14157a3ae3be\8a8bb9bd-ff41-41ae-a179-1a69efb7f908\scratchpad\profili"
New-Item -ItemType Directory -Force $dir | Out-Null
$out = @()
for ($i = 0; $i -lt $N; $i++) {
  $j = (Invoke-WebRequest -Uri "http://192.168.1.239/gauge" -TimeoutSec 8 -UseBasicParsing).Content | ConvertFrom-Json
  if ($j.ok) { $out += [pscustomobject]@{ n=$j.n; diam=$j.diam; edge=$j.edge; k=$j.k; center=$j.center; norm=($j.norm -join ','); raw=($j.raw -join ',') } }
  Start-Sleep -Milliseconds 250
}
$out | ConvertTo-Json -Depth 3 | Set-Content -Encoding utf8 "$dir\$Name.json"
"$Name : $($out.Count) frame validi"
