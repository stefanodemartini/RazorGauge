import json,sys,time,urllib.request,statistics as st
out=open(sys.argv[1],'a'); n=int(sys.argv[2]); dt=float(sys.argv[3])
def g():
    t=urllib.request.urlopen('http://192.168.1.239/gauge',timeout=6).read().decode(); return json.loads(t[:t.rindex('}')+1])
t0=time.time()
for k in range(n):
    try:
        rs=[]
        for j in range(5):
            rs.append(g()); time.sleep(0.4)
        ok=[r for r in rs if r['ok']]
        rec={'t':time.strftime('%H:%M:%S'),'min':round((time.time()-t0)/60,2),'nok':len(ok)}
        for key in ['e40','e40raw','e40corr','xl','xr','flat','peak','corr']:
            v=[r[key] for r in ok]; rec[key]=round(st.median(v),4) if v else None
        rec['uptime']=rs[-1]['uptime']; rec['raw']=rs[-1]['raw']; rec['ref']=rs[-1]['refmv']; rec['dark']=rs[-1]['darkmv']
        out.write(json.dumps(rec)+'\n'); out.flush()
        print(rec['t'],rec['min'],'min e40',rec['e40'],'raw',rec['e40raw'],'xl',rec['xl'],'xr',rec['xr'],'flat',rec['flat'],'peak',rec['peak'],'ok',rec['nok'],flush=True)
    except Exception as e: print('err',e,flush=True)
    time.sleep(max(0,dt-2.5))
