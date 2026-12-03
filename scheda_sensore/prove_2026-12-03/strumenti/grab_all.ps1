param([string]$Name, [int]$N = 20)
$dir = "C:\Users\Stefano\AppData\Local\Temp\claude\114d14157a3ae3be\8a8bb9bd-ff41-41ae-a179-1a69efb7f908\scratchpad\profili"
$out = @()
for ($i = 0; $i -lt $N; $i++) {
  $j = (Invoke-WebRequest -Uri "http://192.168.1.239/gauge" -TimeoutSec 8 -UseBasicParsing).Content | ConvertFrom-Json
  $out += [pscustomobject]@{ n=$j.n; ok=$j.ok; why=$j.why; k=$j.k; flat=$j.flat; peak=$j.peak; norm=($j.norm -join ','); raw=($j.raw -join ',') }
  Start-Sleep -Milliseconds 250
}
$out | ConvertTo-Json -Depth 3 | Set-Content -Encoding utf8 "$dir\$Name.json"
$g = $out | ? { [math]::Abs($_.k - 1) -lt 0.08 }
"{0}: {1} letture, why={2}, k medio {3:N4}, flat medio {4:N2}%, peak {5:N0}" -f $Name, $out.Count, $out[0].why, ($g | Measure-Object k -Average).Average, ($g | Measure-Object flat -Average).Average, ($g | Measure-Object peak -Average).Average
