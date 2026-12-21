# Simulazione del goto a frenata uniforme dello slave 0.6.12 (21/12/2026): motore con accelerazione limitata,
# encoder a impulsi interi (ratio passi/impulso vero), POS dal master ogni 50 ms, profilo v = sqrt(2*decel*passi mancanti).
# Stampa tempo, velocita' all'arresto e velocita' a 10/4/1/0.2 cm dal target.
import math,sys
def run(dist_cm, ratio=27.0, ppc=30.18, decel=600, acc=800, vmax=6600, vmin=40):
    dt=0.001; t=0; steps=0.0; v=0.0; cmd=0
    target=round(dist_cm*ppc); enc=0; encFed=0; stepAtPos=0; stepAtEdge=0.0; prevPosStep=0.0; lastPos=0; startStep=0; startEnc=0
    lastUpd=-1; trace=[]
    def spe():
        p=abs(encFed-startEnc); s=abs(stepAtEdge-startStep)
        return 25.0 if p<60 else min(40,max(15,s/p))
    def prof():
        rem=target-encFed
        if rem<=0: return vmin
        rs=max(0,rem*spe()-min(spe(),steps-stepAtEdge))
        return min(vmax,max(vmin,math.sqrt(2*decel*rs)))
    cmd=prof()
    while t<2000:
        # motor follows cmd with accel limit
        if v<cmd: v=min(cmd,v+acc*dt)
        else: v=max(cmd,v-acc*dt)
        steps+=v*dt; t+=dt
        enc=int(steps/ratio)
        if int(t*1000)%50==0 and int(t*1000)!=lastPos:   # POS every 50 ms (+UART ~1ms ignored)
            lastPos=int(t*1000)
            if enc!=encFed: stepAtEdge=(prevPosStep+steps)/2
            prevPosStep=steps; encFed=enc; stepAtPos=steps
            if encFed>=target:
                return t,v,(encFed-target)/ppc,(enc-target)/ppc,trace
        if int(t*1000)%10==0 and int(t*1000)!=lastUpd:
            lastUpd=int(t*1000); cmd=prof()
        if int(t*100)%1==0: trace.append((t,v,(target-enc)/ppc))
    return None
for d in (1500,50,5,1):
    t,v,e1,e2,tr=run(d)
    # speed at 4 cm, 1 cm, 0.2 cm before
    def at(cm):
        for (tt,vv,rem) in tr:
            if rem<=cm: return vv
    print(f"goto {d:5} cm: tempo {t:6.1f} s, velocita' all'arresto {v:5.0f} Hz, errore encoder {e2*100:+.2f} mm | v a 10/4/1/0.2 cm: {at(10) or 0:.0f}/{at(4) or 0:.0f}/{at(1) or 0:.0f}/{at(0.2) or 0:.0f} Hz")
