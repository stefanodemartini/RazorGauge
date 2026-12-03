import sys, math
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Circle, Rectangle, FancyArrowPatch, Arc

out = sys.argv[1]
ZC, XC = 21.55, 22.22          # asse laser / centro fila di pixel (Z), mezzeria coda di topo (X)
RB = 15.6 / 2                  # raggio del fascio dopo L2
ROW = 8.13                     # lunghezza fila di pixel (128 x 63.5 um)
Y_CHIP, Y_LINE = 64.41, 67.91  # faccia chip, asse linea
CARD_Z0, CARD_Z1 = ZC + 3.0, ZC + 8.0
CARD_X0, CARD_X1 = XC - 9, XC + 14   # dal fondo fino oltre il fronte
WHEEL_ZC, WHEEL_YC, WHEEL_R = ZC - 28.0, 66.83 - 31.83, 31.83

fig, (a1, a2) = plt.subplots(1, 2, figsize=(16, 8.2))
fig.suptitle("Prova del cartoncino: copre una parte del fascio laser SENZA stare sopra la fila di pixel  (quote in mm, dal CAD)", fontsize=13, weight="bold")

# --- vista dall'alto (come la vede il laser)
a = a1
a.set_title("VISTA DALL'ALTO (guardando giu' come il laser)", fontsize=11)
a.add_patch(Circle((ZC, XC), RB, fc="#ffe3e3", ec="#d33", lw=1.5, ls="--"))
a.text(ZC - RB + 0.3, XC + RB - 1.2, "fascio laser Ø15.6", color="#b22", fontsize=9)
a.add_patch(Rectangle((ZC - 0.15, XC - ROW / 2), 0.3, ROW, fc="#1f4fd1", ec="#1f4fd1"))
a.annotate("fila di pixel (8.1 mm)\nla luce DRITTA che la colpisce\nscende solo da questa striscia", xy=(ZC, XC - 2), xytext=(ZC - 16, XC - 9),
           fontsize=9, color="#1f4fd1", arrowprops=dict(arrowstyle="->", color="#1f4fd1"))
a.add_patch(Rectangle((ZC - 20, XC - 0.56), 40, 1.12, fc="none", ec="#e08a00", lw=1, ls=":"))
a.text(ZC - 19.5, XC + 0.9, "percorso della linea (gola VUOTA durante la prova)", color="#c07000", fontsize=8.5)
a.add_patch(Rectangle((CARD_Z0, CARD_X0), CARD_Z1 - CARD_Z0, CARD_X1 - CARD_X0, fc="#222", ec="k", alpha=0.85))
a.text((CARD_Z0 + CARD_Z1) / 2, CARD_X0 + 2.5, "CARTONCINO\nnero\n5 x ~20", color="w", ha="center", fontsize=9, weight="bold")
a.add_patch(FancyArrowPatch((ZC + 0.15, XC + 9.5), (CARD_Z0, XC + 9.5), arrowstyle="<->", mutation_scale=12, color="k"))
a.text((ZC + CARD_Z0) / 2, XC + 10, ">= 3 mm", ha="center", fontsize=10, weight="bold")
a.plot([ZC, ZC], [XC + 4.5, XC + 10.5], color="#1f4fd1", lw=0.8, ls="--")
a.annotate("", xy=(ZC - 19, XC - 12.5), xytext=(ZC - 12, XC - 12.5), arrowprops=dict(arrowstyle="->", lw=2, color="green"))
a.text(ZC - 19, XC - 13.8, "verso la RUOTA (qui NON)", color="green", fontsize=9)
a.annotate("", xy=(CARD_Z1 + 7, XC - 12.5), xytext=(CARD_Z1, XC - 12.5), arrowprops=dict(arrowstyle="->", lw=2, color="k"))
a.text(CARD_Z1 - 1, XC - 13.8, "lato opposto alla ruota", fontsize=9)
a.annotate("FRONTE / sportellino aperto\n(il cartoncino entra da qui)", xy=((CARD_Z0 + CARD_Z1) / 2, CARD_X1), xytext=(ZC + 9, XC + 16.5),
           fontsize=9, arrowprops=dict(arrowstyle="->"))
a.set_xlim(ZC - 21, ZC + 21); a.set_ylim(XC - 15, XC + 19); a.set_aspect("equal")
a.set_xlabel("Z = lungo la linea (mm)"); a.set_ylabel("X = verso il fronte (mm)")
a.grid(alpha=0.25)

# --- vista frontale (dal fronte, X+)
a = a2
a.set_title("VISTA DAL FRONTE (sportellino aperto)", fontsize=11)
a.add_patch(Arc((WHEEL_ZC, WHEEL_YC), 2 * WHEEL_R, 2 * WHEEL_R, theta1=40, theta2=90, color="green", lw=2))
a.text(ZC - 19, 63.0, "ruota encoder", color="green", fontsize=9)
a.add_patch(Rectangle((ZC - 6, Y_CHIP - 2.6), 13, 1.6, fc="#333", ec="k"))
a.text(ZC + 7.5, Y_CHIP - 2.1, "scheda sensore", fontsize=8.5, va="center")
a.add_patch(Rectangle((ZC - 1.5, Y_CHIP - 1.0), 3.0, 1.0, fc="#7fb3ff", ec="#1f4fd1"))
a.annotate("chip TSL1401CL\n(faccia Y 64.41)", xy=(ZC, Y_CHIP), xytext=(ZC - 13, Y_CHIP - 4.5), fontsize=9, arrowprops=dict(arrowstyle="->"))
for dz in (-6, -3, 0, 3, 6):
    a.annotate("", xy=(ZC + dz, Y_CHIP + 0.2), xytext=(ZC + dz, Y_CHIP + 11), arrowprops=dict(arrowstyle="->", color="#d33", lw=1))
a.text(ZC - 7.5, Y_CHIP + 11.5, "luce laser dall'alto (fascio Ø15.6)", color="#b22", fontsize=9)
a.add_patch(Rectangle((ZC - 20, Y_LINE - 0.56), 40, 1.12, fc="none", ec="#e08a00", ls=":"))
a.text(ZC - 19.5, Y_LINE + 0.9, "quota della linea (assente)", color="#c07000", fontsize=8.5)
a.add_patch(Rectangle((CARD_Z0, Y_LINE - 0.25), CARD_Z1 - CARD_Z0, 0.5, fc="#222", ec="k"))
a.annotate("CARTONCINO, orizzontale,\nall'altezza della linea (~3.5 sopra il chip)", xy=(CARD_Z1, Y_LINE), xytext=(ZC + 6, Y_LINE + 5.5),
           fontsize=9, arrowprops=dict(arrowstyle="->"))
a.add_patch(FancyArrowPatch((ZC, Y_LINE - 1.6), (CARD_Z0, Y_LINE - 1.6), arrowstyle="<->", mutation_scale=12))
a.text((ZC + CARD_Z0) / 2, Y_LINE - 2.5, ">= 3", ha="center", fontsize=10, weight="bold")
a.plot([ZC, ZC], [Y_CHIP, Y_LINE + 3], color="#1f4fd1", lw=0.8, ls="--")
a.text(ZC + 0.3, Y_LINE + 3.2, "asse fila di pixel", color="#1f4fd1", fontsize=8)
a.set_xlim(ZC - 21, ZC + 21); a.set_ylim(Y_CHIP - 9, Y_CHIP + 14); a.set_aspect("equal")
a.set_xlabel("Z = lungo la linea (mm)"); a.set_ylabel("Y = altezza (mm)")
a.grid(alpha=0.25)

fig.text(0.5, 0.02, "Gola VUOTA. Il cartoncino non deve stare sopra la fila di pixel ne' toccare chip, scheda o connettore. "
         "Se la luce arriva tutta dritta, il chip non deve cambiare; se cambia, arriva luce inclinata da quella parte del fascio.",
         ha="center", fontsize=10)
plt.tight_layout(rect=(0, 0.05, 1, 0.95))
plt.savefig(out, dpi=130)
print(out)
