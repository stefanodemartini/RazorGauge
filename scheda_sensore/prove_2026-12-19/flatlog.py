import json,sys,time,urllib.request
out=open(sys.argv[1],'a'); n=int(sys.argv[2]); dt=float(sys.argv[3])
for k in range(n):
    try:
        t=urllib.request.urlopen('http://192.168.1.239/gauge',timeout=6).read().decode()
        d=json.loads(t[:t.rindex('}')+1])
        rec={k2:d[k2] for k2 in ['uptime','why','flat','peak','dirt','dirtPx','dirty','refDirt','refDirtPx','msg']}
        rec['t']=time.strftime('%H:%M:%S'); rec['raw']=d['raw']; rec['ref']=d['refmv']; rec['dark']=d['darkmv']
        out.write(json.dumps(rec)+'\n'); out.flush()
        print(rec['t'],'up',rec['uptime'],rec['why'] or 'linea','flat',rec['flat'],'peak',rec['peak'],'dirt',rec['dirt'],flush=True)
    except Exception as e: print('err',e,flush=True)
    if k<n-1: time.sleep(dt)
