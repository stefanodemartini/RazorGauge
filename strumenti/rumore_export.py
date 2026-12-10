"""Rumore del profilo (/export) per fascia di diametro, e periodo dell'oscillazione (10/12/2026).
Uso: python rumore_export.py <export.csv>
"""
import sys, numpy as np
from scipy.ndimage import median_filter, uniform_filter1d
d = np.loadtxt(sys.argv[1], delimiter=",", skiprows=1)[:, 1]
m = median_filter(d, 9, mode="nearest"); res = d - m; jump = np.abs(np.diff(d))
print("fascia D      N   rms resid   salto mediano  %salti>0.03  %salti>0.05")
for lo, hi in [(0.6,1.0),(1.0,1.2),(1.2,1.4),(1.4,1.6),(1.6,1.8),(1.8,2.0),(2.0,2.2),(2.2,2.5),(2.5,3.5)]:
    k = (m >= lo) & (m < hi)
    if k.sum() < 10: continue
    kj = k[1:] & k[:-1]
    print(f"{lo:.1f}-{hi:.1f} {k.sum():5d}   {np.sqrt(np.mean(res[k]**2)):.3f}      {np.median(jump[kj]):.3f}        "
          f"{100*np.mean(jump[kj]>0.03):5.1f}      {100*np.mean(jump[kj]>0.05):5.1f}")
r = d - uniform_filter1d(median_filter(d, 41, mode="nearest"), 41, mode="nearest")
print("\nfinestre di 200-300 cm: oscillazione attorno al trend (41 cm)")
n = len(d)
for a in range(0, n - 150, 250):
    x = r[a:a+250] - r[a:a+250].mean(); L = len(x)
    ac = np.correlate(x, x, "full")[L-1:] / (x.var() * np.arange(L, 0, -1))
    lag = np.argmax(ac[5:80]) + 5
    print(f"cm {a:5d}-{a+L:5d}  D~{np.median(d[a:a+L]):.2f}  std {x.std():.3f} mm  autocorr lag1 {ac[1]:.2f}  picco a {lag} cm")
