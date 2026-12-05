"""Quote lungo la linea dal modello 3D: cima della ruota encoder, cima del rullo inferiore, fondo della gola (guide a J
e fondo sopra il chip) a ogni Z. Coordinate del modello (Y in alto, Z lungo la linea, asse linea X 22.22, fondo linea
di progetto Y 66.91). Uso: python quote_gola.py assieme.glb pezzo_unico.stl"""
import sys, numpy as np, trimesh

g = trimesh.load(sys.argv[1]); P = trimesh.load(sys.argv[2])
X_LINE, Y_LINE = 22.22, 66.91
print("parti nell'assieme:", ", ".join(sorted(g.geometry.keys())))
geo = g.dump(concatenate=False) if hasattr(g, "dump") else []
names = {}
for node in g.graph.nodes_geometry:
    T, gname = g.graph[node]
    m = g.geometry[gname].copy(); m.apply_transform(T); names[node] = m

def top_at(mesh, x, z, y0=40, y1=90):
    """Y massima della mesh sul raggio verticale (x, z)."""
    o = np.array([[x, y1, z]]); d = np.array([[0, -1, 0]])
    loc, _, _ = mesh.ray.intersects_location(o, d)
    return loc[:, 1].max() if len(loc) else None

for nm, m in names.items():
    if any(k in nm.lower() for k in ("ruota", "encoder", "rullo", "spintore")):
        b = m.bounds
        zc = (b[0][2] + b[1][2]) / 2
        print(f"{nm:40s} Y {b[0][1]:.2f}..{b[1][1]:.2f}  Z {b[0][2]:.2f}..{b[1][2]:.2f}  "
              f"cima sull'asse linea (X {X_LINE}, Z centro {zc:.2f}): {top_at(m, X_LINE, zc)}")

print(f"\nfondo della gola del pezzo unico sull'asse della linea (X {X_LINE}); fondo linea di progetto Y {Y_LINE}:")
for z in np.arange(-10, 66, 1.0):
    # superficie del pezzo sotto la linea: primo contatto scendendo da sopra la linea
    o = np.array([[X_LINE, Y_LINE + 1.0, z]]); d = np.array([[0, -1, 0]])
    loc, _, _ = P.ray.intersects_location(o, d)
    y = loc[:, 1].max() if len(loc) else None
    print(f"  Z {z:6.1f}  fondo Y {y:.2f}  ({y - Y_LINE:+.2f} rispetto al fondo linea)" if y is not None else f"  Z {z:6.1f}  nessun fondo")
