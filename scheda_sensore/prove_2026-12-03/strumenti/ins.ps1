param([string]$Name)
$sp = "C:\Users\Stefano\AppData\Local\Temp\claude\114d14157a3ae3be\8a8bb9bd-ff41-41ae-a179-1a69efb7f908\scratchpad"
& "$sp\grab.ps1" -Name $Name -N 20 | Out-Null
python -c "import json,statistics as s,sys; f=json.load(open(sys.argv[1],encoding='utf-8-sig')); km=s.median(x['k'] for x in f); g=[x for x in f if abs(x['k']-km)<0.03]; print('%s: %d ok, raw %.4f sd %.1f um | fronti %.4f | centro %+.3f | k mediano %.3f, anomali %d' % (sys.argv[2], len(f), s.mean(x['diam'] for x in g), 1000*s.pstdev([x['diam'] for x in g]), s.mean(x['edge'] for x in g), s.mean(x['center'] for x in g), km, len(f)-len(g)))" "$sp\profili\$Name.json" $Name



