#!/usr/bin/env python3
"""罗想与夏威松2 艾莉丝版特效重绘：漫画墨线 + 赛璐璐平涂 + 速度线/网点。
程序化绘制，3x 超采样后缩小抗锯齿。产物只写本目录（暂存），不碰 Assets。
用法: python3 gen_vfx.py
"""
import math, os, random
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.dirname(os.path.abspath(__file__))
SS = 3

# ---------- 有限色板 ----------
INK    = (26, 19, 38, 255)      # 深紫墨线
WHITE  = (255, 252, 245, 255)
GOLD   = (255, 183, 38, 255);  GOLD_L = (255, 231, 150, 255); GOLD_D = (205, 108, 8, 255)
CRIM   = (224, 32, 58, 255);   CRIM_L = (255, 120, 130, 255); CRIM_D = (138, 12, 34, 255)
JADE   = (28, 199, 138, 255);  JADE_L = (160, 245, 205, 255); JADE_D = (8, 118, 84, 255)
VIO    = (154, 84, 255, 255);  VIO_L  = (216, 180, 255, 255); VIO_D  = (84, 32, 168, 255)
CYAN   = (74, 216, 232, 255);  CYAN_L = (190, 248, 255, 255); CYAN_D = (16, 128, 172, 255)
ORANGE = (255, 116, 28, 255)
STEEL  = (198, 212, 226, 255); STEEL_D = (104, 122, 144, 255)
DUST   = (216, 190, 150, 255); DUST_D = (150, 118, 84, 255)
GREY   = (168, 172, 184, 255); GREY_D = (96, 100, 116, 255)
CHAR   = (52, 44, 54, 255)

def A(c, a): return (c[0], c[1], c[2], int(a))

# ---------- 画布 ----------
class C:
    def __init__(self, w, h, ss=SS):
        self.w, self.h, self.ss = w, h, ss
        self.img = Image.new("RGBA", (w*ss, h*ss), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)
    def _p(self, pts): return [(x*self.ss, y*self.ss) for x, y in pts]
    def poly(self, pts, fill, outline=INK, width=6):
        self.d.polygon(self._p(pts), fill=fill,
                       outline=outline, width=max(1, int(width*self.ss)) if outline else 1)
    def line(self, pts, fill, width=6):
        self.d.line(self._p(pts), fill=fill, width=max(1, int(width*self.ss)), joint="curve")
    def ellipse(self, box, fill=None, outline=INK, width=6):
        b = [v*self.ss for v in box]
        self.d.ellipse(b, fill=fill, outline=outline,
                       width=max(1, int(width*self.ss)) if outline else 1)
    def circle(self, cx, cy, r, fill, outline=INK, width=5):
        self.ellipse([cx-r, cy-r, cx+r, cy+r], fill=fill, outline=outline, width=width)
    def arc(self, box, a0, a1, fill, width=8):
        self.d.arc([v*self.ss for v in box], a0, a1, fill=fill,
                   width=max(1, int(width*self.ss)))
    def finish(self, alpha=1.0):
        im = self.img.resize((self.w, self.h), Image.LANCZOS)
        if alpha < 0.999:
            a = im.getchannel("A").point(lambda v: int(v*alpha))
            im.putalpha(a)
        return im

# ---------- 几何工具 ----------
def pol(cx, cy, r, deg):
    t = math.radians(deg); return (cx + r*math.cos(t), cy + r*math.sin(t))

def star_pts(cx, cy, r_out, r_in, n, rot=0, jitter=0.0, seed=1, ry=1.0):
    rnd = random.Random(seed); pts = []
    for i in range(n*2):
        r = r_out if i % 2 == 0 else r_in
        if jitter: r *= 1 + rnd.uniform(-jitter, jitter)
        x, y = pol(cx, cy, r, rot + i*180.0/n)
        pts.append((x, y if ry == 1.0 else cy + (y-cy)*ry))
    return pts

def crescent_pts(cx, cy, r, thick, a0, a1, taper=0.15, steps=40):
    """月牙刀光：外弧 + 内弧，两端收尖。角度为度，y 向下。"""
    outer, inner = [], []
    for i in range(steps+1):
        f = i/steps; ang = a0 + (a1-a0)*f
        outer.append(pol(cx, cy, r, ang))
        tt = thick * (math.sin(math.pi*min(max(f, taper*0), 1))**0.6)
        tt = thick * (0.12 + 0.88*math.sin(math.pi*f)**0.7)
        inner.append(pol(cx, cy, r-tt, ang))
    return outer + inner[::-1]

def taper_line(c, p0, p1, w0, w1, fill, outline=None):
    dx, dy = p1[0]-p0[0], p1[1]-p0[1]
    L = max(math.hypot(dx, dy), 1e-6); nx, ny = -dy/L, dx/L
    pts = [(p0[0]+nx*w0/2, p0[1]+ny*w0/2), (p1[0]+nx*w1/2, p1[1]+ny*w1/2),
           (p1[0]-nx*w1/2, p1[1]-ny*w1/2), (p0[0]-nx*w0/2, p0[1]-ny*w0/2)]
    c.poly(pts, fill, outline=outline, width=3)

def speed_lines(c, cx, cy, r0, r1, angles, fill=INK, w=5):
    for a in angles:
        taper_line(c, pol(cx, cy, r0, a), pol(cx, cy, r1, a), w, 1, fill)

def halftone(c, pts, color, spacing=16, r=3.2, offset=0):
    """在多边形内铺网点（漫画网点纸感）。"""
    xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
    def inside(x, y):
        ok = False; n = len(pts); j = n-1
        for i in range(n):
            xi, yi = pts[i]; xj, yj = pts[j]
            if (yi > y) != (yj > y) and x < (xj-xi)*(y-yi)/(yj-yi)+xi: ok = not ok
            j = i
        return ok
    row = 0; y = min(ys)+spacing/2
    while y < max(ys):
        x = min(xs)+spacing/2 + (spacing/2 if row % 2 else 0) + offset
        while x < max(xs):
            if inside(x, y): c.circle(x, y, r, color, outline=None)
            x += spacing
        y += spacing*0.87; row += 1

def spark4(c, cx, cy, r, fill, rot=0, waist=0.16, outline=INK, width=5):
    pts = []
    for i in range(8):
        rr = r if i % 2 == 0 else r*waist
        pts.append(pol(cx, cy, rr, rot + i*45))
    c.poly(pts, fill, outline=outline, width=width)
    return pts

def shard(c, cx, cy, r, ang, fill, w_ratio=0.32):
    tip = pol(cx, cy, r, ang)
    b1 = pol(cx, cy, r*0.25, ang+90); b2 = pol(cx, cy, r*0.25, ang-90)
    mid = pol(cx, cy, r*0.55, ang)
    c.poly([tip, (mid[0]+(b1[0]-cx)*w_ratio, mid[1]+(b1[1]-cy)*w_ratio), b1,
            b2, (mid[0]+(b2[0]-cx)*w_ratio, mid[1]+(b2[1]-cy)*w_ratio)], fill, width=5)

def bolt_pts(x0, y0, x1, y1, w, seed=3, jag=0.35):
    rnd = random.Random(seed)
    dx, dy = x1-x0, y1-y0; L = math.hypot(dx, dy); nx, ny = -dy/L, dx/L
    spine = []
    for i in range(6):
        f = i/5; off = 0 if i in (0, 5) else rnd.uniform(-jag, jag)*L*0.22
        spine.append((x0+dx*f+nx*off, y0+dy*f+ny*off))
    left, right = [], []
    for i, (x, y) in enumerate(spine):
        ww = w*(0.25 if i in (0, 5) else 1.0)
        left.append((x+nx*ww/2, y+ny*ww/2)); right.append((x-nx*ww/2, y-ny*ww/2))
    return left + right[::-1]

def flame_pts(cx, base_y, h, w, lean=0.0, wob=0.0):
    def wf(f):  # 宽度轮廓：底部圆润、中下最宽、顶部收尖
        return (1-f)**0.78 * (0.42+0.58*(1-math.exp(-f*4.5)))
    pts = []
    for i in range(25):
        f = i/24
        x = cx - wf(f)*w/2 + lean*f*f + math.sin(f*7+wob)*w*0.05*f
        pts.append((x, base_y - f*h))
    for i in range(24, -1, -1):
        f = i/24
        x = cx + wf(f)*w/2 + lean*f*f + math.sin(f*7+wob+2)*w*0.05*f
        pts.append((x, base_y - f*h))
    for i in range(1, 6):  # 圆底
        a = i/6*math.pi
        pts.append((cx+math.cos(a)*wf(0)*w/2, base_y+math.sin(a)*w*0.10))
    return pts

def cloud(c, cx, cy, r, fill, shade, seed=5, flat=0.78):
    rnd = random.Random(seed); blobs = []
    for i in range(7):
        a = i/7*360 + rnd.uniform(-14, 14)
        bx, by = cx+math.cos(math.radians(a))*r*0.52, cy+math.sin(math.radians(a))*r*0.52*flat
        blobs.append((bx, by, r*rnd.uniform(0.42, 0.6)))
    blobs.append((cx, cy, r*0.62))
    for bx, by, br in blobs:  # 墨线底
        c.ellipse([bx-br-5, by-br*flat-5, bx+br+5, by+br*flat+5], fill=INK, outline=None)
    for bx, by, br in blobs:
        c.ellipse([bx-br, by-br*flat, bx+br, by+br*flat], fill=fill, outline=None)
    # 赛璐璐暗面：下半部
    for bx, by, br in blobs[::3]:  # 底部赛璐璐暗面小弧
        c.arc([bx-br*0.55, by-br*flat*0.55, bx+br*0.55, by+br*flat*0.55], 55, 125, A(shade,110), width=6)

def ring(c, cx, cy, r, fill, width=16, ry=1.0, a0=0, a1=360, ink_w=None):
    box = [cx-r, cy-r*ry, cx+r, cy+r*ry]
    c.arc(box, a0, a1, INK, width=width+(ink_w or 10))
    c.arc(box, a0, a1, fill, width=width)

def envelope(t):
    """序列包络：生长→爆发→消散，返回 (scale, alpha)"""
    s = 0.52 + 0.68*min(t/0.45, 1.0) + (0.25*max(0, t-0.45)/0.55)
    a = 1.0 if t < 0.62 else max(0.12, 1-(t-0.62)/0.38*0.88)
    return s, a

# ================= 各特效（t=相位 0..1，单张取峰值附近） =================

def fx_attack_alert(c, t=0.5):
    cx = cy = 64
    c.poly(star_pts(cx, cy, 60, 44, 12, rot=-90, jitter=0.06, seed=7), CRIM, width=6)
    c.poly(star_pts(cx, cy, 46, 36, 12, rot=-90, seed=7), GOLD, width=4)
    c.poly([(cx-9, 30), (cx+9, 30), (cx+5, 78), (cx-5, 78)], WHITE, width=5)
    c.circle(cx, 94, 8, WHITE, width=5)

def fx_bleed_drop(c, t=0.5):
    pts = flame_pts(64, 112, 92, 62, lean=6)
    c.poly(pts, CRIM, width=6)
    halftone(c, pts, CRIM_D, spacing=15, r=3)
    c.poly(flame_pts(50, 104, 58, 24, lean=2), CRIM_L, outline=None)
    taper_line(c, (46, 92), (52, 58), 9, 3, WHITE)
    for x, y, r in [(24, 108, 6), (104, 100, 7), (96, 122, 4)]:
        c.circle(x, y, r, CRIM, width=4)

def fx_blink_beam(c, t=0.5):
    grow = 0.25 + 0.75*min(t/0.4, 1)
    x0, x1, cy = 30, 30+950*grow, 128
    thick = 132*(0.55+0.45*math.sin(math.pi*min(t*1.15, 1)))
    body = [(x0, cy), (x0+180*grow, cy-thick/2), (x1-160, cy-thick*0.34), (x1, cy),
            (x1-160, cy+thick*0.34), (x0+180*grow, cy+thick/2)]
    c.poly(body, VIO, width=8)
    halftone(c, body, VIO_D, spacing=26, r=4.5)
    core = [(x0+40, cy), (x0+260*grow, cy-thick*0.22), (x1-190, cy-thick*0.15), (x1-60, cy),
            (x1-190, cy+thick*0.15), (x0+260*grow, cy+thick*0.22)]
    c.poly(core, WHITE, outline=None)
    for i in range(4):  # 速度箭羽
        fx_ = x0 + (140+i*210)*grow + t*60
        if fx_ < x1-120:
            c.poly([(fx_, cy-thick*0.62), (fx_+64, cy), (fx_, cy+thick*0.62),
                    (fx_+26, cy)], CYAN, width=5)
    speed_lines(c, x1-40, cy, 30, 110, [-55, -28, 28, 55], fill=CYAN_D, w=6)
    spark4(c, x0+16, cy, 52, VIO_L, rot=15)

def fx_blood_splat(c, t=0.5):
    cx = cy = 256; rnd = random.Random(11)
    pts = []
    for i in range(28):
        a = i/28*360; r = 150*(0.62+rnd.uniform(0, 0.55))
        pts.append(pol(cx, cy, r, a))
    c.poly(pts, CRIM, width=7)
    halftone(c, pts, CRIM_D, spacing=24, r=4.5)
    inner = [pol(cx, cy, 92*(0.7+rnd.uniform(0, 0.4)), i/20*360) for i in range(20)]
    c.poly(inner, CRIM_D, outline=None)
    for i in range(14):
        a = rnd.uniform(0, 360); r = rnd.uniform(190, 245)
        x, y = pol(cx, cy, r, a)
        taper_line(c, pol(cx, cy, r-46, a), (x, y), 13, 4, CRIM)
        c.circle(x, y, rnd.uniform(6, 15), CRIM, width=4)
    taper_line(c, (cx-70, cy-56), (cx-18, cy-84), 12, 4, CRIM_L)

def fx_boss_rune_circle(c, t=0.5):
    cx = cy = 256; s, _ = envelope(t); R = 228*min(s, 1.06)
    rot = t*70
    ring(c, cx, cy, R, VIO, width=13)
    ring(c, cx, cy, R*0.82, VIO_L, width=6)
    ring(c, cx, cy, R*0.55, VIO, width=8)
    for i in range(24):  # 刻度
        a = rot + i*15; long = i % 2 == 0
        taper_line(c, pol(cx, cy, R*0.86, a), pol(cx, cy, R*(0.99 if long else 0.93), a),
                   7 if long else 4, 3, VIO_L if long else VIO)
    for i in range(8):   # 符文小字（几何笔画）
        a = rot*0.6 + i*45 + 22; x, y = pol(cx, cy, R*0.68, a)
        c.circle(x, y, 21, VIO_D, width=5)
        g = random.Random(i*3+1)
        for _ in range(3):
            p0 = (x+g.uniform(-11, 11), y+g.uniform(-11, 11))
            p1 = (x+g.uniform(-11, 11), y+g.uniform(-11, 11))
            c.line([p0, p1], VIO_L, width=4)
    tri = [pol(cx, cy, R*0.5, rot*0.4-90+i*120) for i in range(3)]
    for i in range(3): c.line([tri[i], tri[(i+1) % 3]], VIO_L, width=7)
    spark4(c, cx, cy, R*0.2, WHITE, rot=rot)

def fx_dust_ring(c, t=0.5):
    cx, cy = 256, 140; s, _ = envelope(t)
    rx, ry = 215*min(s, 1.08), 82*min(s, 1.08)
    ring(c, cx, cy, rx, DUST, width=26, ry=ry/rx)
    ring(c, cx, cy, rx*0.8, DUST_D, width=7, ry=ry/rx)
    rnd = random.Random(4)
    for i in range(11):
        a = i/11*360 + rnd.uniform(-8, 8)
        x, y = cx+math.cos(math.radians(a))*rx, cy+math.sin(math.radians(a))*ry
        cloud(c, x, y-6, rnd.uniform(30, 46)*min(s, 1.05), DUST, DUST_D, seed=i+2)
    for a in range(0, 360, 30):
        p0 = (cx+math.cos(math.radians(a))*rx*1.06, cy+math.sin(math.radians(a))*ry*1.25)
        p1 = (cx+math.cos(math.radians(a))*rx*1.17, cy+math.sin(math.radians(a))*ry*1.5)
        taper_line(c, p0, p1, 6, 1, DUST_D)

def impact_burst_draw(c, cx, cy, R, main, light, dark, rot=0, seed=9, t=0.5):
    speed_lines(c, cx, cy, R*0.72, R*1.12, [rot+i*24+8 for i in range(15)], fill=dark, w=7)
    c.poly(star_pts(cx, cy, R, R*0.52, 13, rot=rot, jitter=0.16, seed=seed), main, width=8)
    halftone(c, star_pts(cx, cy, R*0.94, R*0.5, 13, rot=rot, jitter=0.16, seed=seed),
             dark, spacing=R*0.13, r=R*0.022)
    c.poly(star_pts(cx, cy, R*0.66, R*0.4, 11, rot=rot+14, jitter=0.14, seed=seed+1), light, width=6)
    c.poly(star_pts(cx, cy, R*0.4, R*0.24, 9, rot=rot-8, seed=seed+2), WHITE, width=5)
    rnd = random.Random(seed+3)
    for i in range(9):
        a = rnd.uniform(0, 360); d = R*rnd.uniform(0.85, 1.08)
        x, y = pol(cx, cy, d, a)
        shard(c, x, y, R*0.17, a, light if i % 2 else main)

def fx_comic_impact_burst(c, t=0.5):
    s, _ = envelope(t)
    impact_burst_draw(c, 256, 256, 205*min(s, 1.1), GOLD, GOLD_L, GOLD_D, rot=t*26, t=t)

def slash_draw(c, cx, cy, r, thick, a0, a1, main, light, dark, speed=True):
    if speed:
        mid = (a0+a1)/2
        for da in (-46, -30, 30, 46):
            taper_line(c, pol(cx, cy, r-thick*1.5, mid+da*1.6),
                       pol(cx, cy, r+34, mid+da*1.6), 6, 1, dark)
    body = crescent_pts(cx, cy, r, thick, a0, a1)
    c.poly(body, main, width=8)
    halftone(c, body, dark, spacing=22, r=3.6)
    c.poly(crescent_pts(cx, cy, r-thick*0.16, thick*0.52, a0+7, a1-7), light, outline=None)
    c.poly(crescent_pts(cx, cy, r-thick*0.34, thick*0.2, a0+16, a1-16), WHITE, outline=None)

def fx_slash_light(c, t=0.5):
    sweep = -72 + t*144
    slash_draw(c, 250, 270, 215, 74, -128+sweep*0.35, 18+sweep*0.35, CYAN, CYAN_L, CYAN_D)
    spark4(c, *pol(250, 270, 225, 14+sweep*0.35), 34, WHITE)

def fx_slash_heavy(c, t=0.5):
    sweep = -58 + t*116
    slash_draw(c, 246, 266, 222, 128, -138+sweep*0.3, 34+sweep*0.3, GOLD, GOLD_L, GOLD_D)
    c.poly(crescent_pts(246, 266, 232, 26, -120+sweep*0.3, 22+sweep*0.3), CRIM, width=5)
    spark4(c, *pol(246, 266, 230, 30+sweep*0.3), 44, GOLD_L)

def fx_slash_spin(c, t=0.5):
    rot = t*300
    slash_draw(c, 256, 256, 222, 84, rot-160, rot+150, CYAN, CYAN_L, CYAN_D, speed=False)
    slash_draw(c, 256, 256, 158, 46, rot+30, rot+300, GOLD, GOLD_L, GOLD_D, speed=False)
    speed_lines(c, 256, 256, 228, 250, [rot+i*36 for i in range(10)], fill=CYAN_D, w=6)


def slash_band(c, p0, p1, w, main, light, dark, bow=46):
    """弯月形斜斩带：两端尖、中间宽、整体弓弯。"""
    dx, dy = p1[0]-p0[0], p1[1]-p0[1]; L=math.hypot(dx,dy); nx,ny=-dy/L,dx/L
    top,bot=[],[]
    for i in range(25):
        f=i/24; cx=p0[0]+dx*f+nx*bow*math.sin(math.pi*f); cy=p0[1]+dy*f+ny*bow*math.sin(math.pi*f)
        ww=w*math.sin(math.pi*f)**0.62
        top.append((cx+nx*ww/2,cy+ny*ww/2)); bot.append((cx-nx*ww/2,cy-ny*ww/2))
    body=top+bot[::-1]
    c.poly(body, main, width=8); halftone(c, body, dark, spacing=22, r=3.6)
    top2,bot2=[],[]
    for i in range(25):
        f=i/24; cx=p0[0]+dx*f+nx*bow*math.sin(math.pi*f); cy=p0[1]+dy*f+ny*bow*math.sin(math.pi*f)
        ww=w*0.46*math.sin(math.pi*f)**0.62
        top2.append((cx+nx*ww/2,cy+ny*ww/2)); bot2.append((cx-nx*ww/2,cy-ny*ww/2))
    c.poly(top2+bot2[::-1], light, outline=None)
    c.line([(p0[0]+dx*f+nx*bow*math.sin(math.pi*f), p0[1]+dy*f+ny*bow*math.sin(math.pi*f)) for f in [i/12 for i in range(13)]], WHITE, width=9)

def fx_cross_slash(c, t=0.5):
    s,_=envelope(t); g=min(s,1.08); cx=cy=256; e=205*g
    slash_band(c,(cx-e,cy-e*0.92),(cx+e,cy+e*0.92),92*g,CYAN,CYAN_L,CYAN_D,bow=52)
    slash_band(c,(cx+e,cy-e*0.92),(cx-e,cy+e*0.92),92*g,GOLD,GOLD_L,GOLD_D,bow=-52)
    impact_burst_draw(c,cx,cy,96*g,CRIM,CRIM_L,CRIM_D,rot=t*40,seed=21)


def fx_electric_arc(c, t=0.5):
    rnd=random.Random(6)
    bolts=[(110,44,268,468,58,VIO),(268,468,420,116,42,VIO),(196,232,66,396,30,CYAN),
           (268,468,130,478,26,CYAN),(330,300,452,392,24,CYAN),(150,150,44,250,22,VIO_L)]
    for i,(x0,y0,x1,y1,w,col) in enumerate(bolts):
        c.poly(bolt_pts(x0,y0,x1,y1,w,seed=6+i),col,width=6)
        c.poly(bolt_pts(x0,y0,x1,y1,w*0.38,seed=6+i),WHITE,outline=None)
    spark4(c,268,300,56,WHITE)
    for i in range(9):
        spark4(c,rnd.uniform(60,460),rnd.uniform(60,460),rnd.uniform(14,30),VIO_L,rot=rnd.uniform(0,90))

def fx_fist_shock_cone(c, t=0.5):
    s,_=envelope(t); grow=min(s,1.1); apex=(52,192); reach=52+408*grow; spread=166*grow
    cone=[apex,(reach,192-spread),(reach-64,192),(reach,192+spread)]
    c.poly(cone,A(GOLD,215),width=8); halftone(c,cone,GOLD_D,spacing=24,r=4)
    for i,f in enumerate((0.3,0.55,0.8)):  # 冲击波人字纹
        x=52+408*grow*f; sp=spread*f
        pts=[(x-52,192-sp),(x+34,192),(x-52,192+sp)]
        c.line(pts,INK,width=24); c.line(pts,WHITE if i%2 else GOLD_L,width=14)
    for da,ln in [(-40,120),(-19,150),(0,165),(19,150),(40,120)]:
        taper_line(c,pol(apex[0],apex[1],64,da),pol(apex[0],apex[1],64+ln*grow*2.05,da),7,1,GOLD_D)
    spark4(c,apex[0]+10,192,50,WHITE)

def fx_fist_whirlwind(c, t=0.5):
    cx, cy = 256, 256; s, _ = envelope(t); R = 215*min(s, 1.08); rot = t*320
    for i, (rr, col, w) in enumerate([(1.0, CYAN, 44), (0.74, CYAN_L, 34), (0.5, CYAN, 28), (0.29, WHITE, 20)]):
        a0 = rot + i*95
        c.arc([cx-R*rr, cy-R*rr, cx+R*rr, cy+R*rr], a0, a0+235, INK, width=w+11)
        c.arc([cx-R*rr, cy-R*rr, cx+R*rr, cy+R*rr], a0, a0+235, col, width=w)
        tip = pol(cx, cy, R*rr, a0+235)
        shard(c, tip[0], tip[1], 52, a0+235+90, col)
    rnd = random.Random(8)
    for i in range(10):
        a = rot + rnd.uniform(0, 360); x, y = pol(cx, cy, R*rnd.uniform(0.8, 1.08), a)
        taper_line(c, (x, y), pol(cx, cy, R*1.16, a+14), 6, 1, CYAN_D)

def fx_flame_wisp(c, t=0.5):
    layers = [(430, 300, CRIM, 30), (372, 238, ORANGE, 16), (300, 176, GOLD, 6), (212, 112, GOLD_L, 0)]
    for h, w, col, lean in layers:
        pts = flame_pts(240, 462, h, w, lean=lean, wob=t*4)
        c.poly(pts, col, width=7 if col == CRIM else 0)
        if col == CRIM: halftone(c, pts, CRIM_D, spacing=26, r=4.5)
    c.poly(flame_pts(238, 452, 128, 62, lean=0), WHITE, outline=None)
    rnd = random.Random(3)
    for i in range(9):
        x, y = rnd.uniform(90, 430), rnd.uniform(60, 420)
        c.circle(x, y, rnd.uniform(5, 12), ORANGE if i % 2 else GOLD, width=4)


def fx_heal_aura(c, t=0.5):
    cx=256
    pillar=[(cx-104,472),(cx-72,120),(cx-30,66),(cx+30,66),(cx+72,120),(cx+104,472),(cx+44,444),(cx,462),(cx-44,444)]
    c.poly(pillar,A(JADE,105),outline=A(JADE_D,220),width=6)
    for dx,w,a in [(-46,20,120),(0,30,170),(46,20,120)]:
        taper_line(c,(cx+dx,458),(cx+dx*0.55,96),w,w*0.4,A(JADE_L,a))
    for i in range(3):
        f=(t+i/3)%1.0; y=452-f*330; rx=66+f*96
        ring(c,cx,y,rx,JADE if i%2 else JADE_L,width=13,ry=0.3)
    for i,(x,y,r) in enumerate([(140,150,30),(372,120,24),(338,300,20),(160,330,18)]):
        yy=y-((t*90+i*40)%70)
        c.poly([(x-r*0.32,yy-r),(x+r*0.32,yy-r),(x+r*0.32,yy-r*0.32),(x+r,yy-r*0.32),(x+r,yy+r*0.32),(x+r*0.32,yy+r*0.32),(x+r*0.32,yy+r),(x-r*0.32,yy+r),(x-r*0.32,yy+r*0.32),(x-r,yy+r*0.32),(x-r,yy-r*0.32),(x-r*0.32,yy-r*0.32)],JADE_L,width=5)
    ring(c,cx,462,152,JADE,width=15,ry=0.26)

def fx_hit_ring_sharp(c, t=0.5):
    cx = cy = 256
    for i in range(16):
        a = i*22.5 + t*20
        shard(c, *pol(cx, cy, 196, a), 58, a, GOLD if i % 2 else GOLD_L)
    ring(c, cx, cy, 178, WHITE, width=26)
    ring(c, cx, cy, 140, GOLD, width=10)
    spark4(c, cx, cy, 118, GOLD_L, rot=t*45, waist=0.2)

def impact_frame(main, light, dark):
    def draw(c, t=0.5):
        s, _ = envelope(t); R = 104*min(s, 1.12)
        if t < 0.2:
            spark4(c, 128, 128, R*1.25, WHITE, rot=10, waist=0.3)
            c.poly(star_pts(128, 128, R*0.85, R*0.42, 8, rot=-8, seed=5), main, width=6)
        else:
            impact_burst_draw(c, 128, 128, R, main, light, dark, rot=t*30, seed=13, t=t)
    return draw

def fx_impact_star(c, t=0.5):
    speed_lines(c, 256, 256, 196, 244, [i*30+12 for i in range(12)], fill=GOLD_D, w=7)
    spark4(c, 256, 256, 228, GOLD, rot=0, waist=0.2, width=8)
    spark4(c, 256, 256, 168, GOLD_L, rot=0, waist=0.2, outline=None)
    spark4(c, 256, 256, 104, WHITE, rot=0, waist=0.22, outline=None)
    for a in (45, 135, 225, 315):
        x, y = pol(256, 256, 176, a); spark4(c, x, y, 34, GOLD_L, rot=20)

def fx_luo_quake(c, t=0.5):
    cx, gy = 384, 292; s, _ = envelope(t); grow = min(s, 1.1)
    # 地面裂纹（横向锯齿主裂 + 分叉）
    rnd = random.Random(17)
    main = [(cx-330*grow, gy+34)]
    x = cx-330*grow
    while x < cx+330*grow:
        x += rnd.uniform(38, 66); main.append((x, gy+34+rnd.uniform(-16, 20)))
    c.line(main, INK, width=15); c.line(main, ORANGE, width=6)
    for sx, dx in [(-210, -120), (-90, -40), (60, 60), (190, 130), (0, 10)]:
        p0 = (cx+sx*grow, gy+36)
        p1 = (cx+(sx+dx*0.5)*grow, gy+78); p2 = (cx+(sx+dx)*grow, gy+66+rnd.uniform(0, 22))
        c.line([p0, p1, p2], INK, width=10); c.line([p0, p1, p2], GOLD, width=4)
    # 隆起岩块
    for i, (dx, h, w) in enumerate([(-250, 128, 104), (-140, 204, 126), (-24, 262, 142),
                                    (96, 186, 120), (212, 116, 100)]):
        lift = h*grow*(1-0.35*max(0, t-0.6)/0.4)
        bx = cx+dx*grow
        rock = [(bx-w/2, gy+30), (bx-w*0.28, gy+30-lift*0.72), (bx+6, gy+30-lift),
                (bx+w*0.34, gy+30-lift*0.6), (bx+w/2, gy+30)]
        c.poly(rock, GREY if i % 2 else DUST, width=7)
        c.poly([(bx+6, gy+30-lift), (bx+w*0.34, gy+30-lift*0.6), (bx+w/2, gy+30), (bx+10, gy+30)],
               GREY_D if i % 2 else DUST_D, outline=None)
        c.line([(bx-8, gy+30-lift*0.8), (bx+16, gy+30-lift*0.45), (bx+2, gy+22)], INK, width=5)
    # 冲击弧 + 尘
    for rr, col in [(300, GOLD), (238, GOLD_L)]:
        c.arc([cx-rr*grow, gy-rr*0.72*grow, cx+rr*grow, gy+rr*0.72*grow], 195, 345, INK, width=20)
        c.arc([cx-rr*grow, gy-rr*0.72*grow, cx+rr*grow, gy+rr*0.72*grow], 195, 345, col, width=11)
    for i, dx in enumerate([-320, -180, 180, 320]):
        cloud(c, cx+dx*grow, gy+18, 52*grow, DUST, DUST_D, seed=i+9)
    spark4(c, cx, gy-262*grow, 42, GOLD_L)


def fx_muzzle_flash(c, t=0.5):
    cx,cy=168,256; rnd=random.Random(2); pts=[]
    for i in range(18):
        a=i/18*360; r=(322 if math.cos(math.radians(a))>0.35 else 158)*(0.72+rnd.uniform(0,0.5))
        if i%2: r*=0.42
        pts.append(pol(cx,cy,r,a))
    c.poly(pts,ORANGE,width=8)
    c.poly(star_pts(cx,cy,205,86,9,rot=6,jitter=0.18,seed=4,ry=0.8),GOLD,width=6)
    spark4(c,cx+34,cy,124,GOLD_L,waist=0.24)
    c.circle(cx,cy,42,WHITE,width=6)
    cloud(c,432,168,44,GREY,GREY_D,seed=31); cloud(c,448,348,38,GREY,GREY_D,seed=32)

def fx_parry_star(c, t=0.5):
    ring(c, 256, 256, 196, CYAN, width=13, a0=-70, a1=150)
    ring(c, 256, 256, 196, CYAN_L, width=13, a0=170, a1=300)
    spark4(c, 256, 256, 216, WHITE, waist=0.15, width=8)
    spark4(c, 256, 256, 142, CYAN_L, waist=0.17, outline=None)
    spark4(c, 256, 256, 82, CYAN, waist=0.2, outline=None)
    speed_lines(c, 256, 256, 210, 248, [45, 135, 225, 315], fill=CYAN_D, w=7)

def fx_pickup_glint(c, t=0.5):
    cx = 128
    beam = [(cx, 26), (cx+44, 210), (cx+30, 430), (cx, 486), (cx-30, 430), (cx-44, 210)]
    c.poly(beam, A(GOLD, 205), outline=GOLD_D, width=6)
    c.poly([(cx, 70), (cx+18, 220), (cx+12, 420), (cx, 452), (cx-12, 420), (cx-18, 220)],
           A(WHITE, 230), outline=None)
    spark4(c, cx, 196, 86, GOLD_L, waist=0.18)
    spark4(c, cx, 196, 48, WHITE, waist=0.2, outline=None)
    ring(c, cx, 458, 92, GOLD, width=13, ry=0.28)
    for x, y, r in [(46, 120, 26), (214, 160, 20), (58, 330, 18), (206, 360, 24)]:
        spark4(c, x, y, r, GOLD_L, rot=15)

def fx_rock_chunk(c, t=0.5):
    rock = [(52, 176), (78, 84), (150, 40), (216, 78), (226, 168), (176, 222), (92, 224)]
    c.poly(rock, GREY, width=8)
    c.poly([(150, 40), (216, 78), (226, 168), (176, 222), (142, 150)], GREY_D, outline=None)
    c.poly([(78, 84), (150, 40), (142, 150), (92, 224), (52, 176)], A(WHITE, 90), outline=None)
    halftone(c, rock, GREY_D, spacing=22, r=3.6)
    c.line([(110, 96), (142, 150), (128, 202)], INK, width=6)
    c.line([(142, 150), (196, 132)], INK, width=5)
    taper_line(c, (86, 76), (138, 54), 10, 3, WHITE)

def fx_scorch_crack(c, t=0.5):
    cx = cy = 256; rnd = random.Random(23)
    blob = [pol(cx, cy, 196*(0.72+rnd.uniform(0, 0.36)), i/24*360) for i in range(24)]
    c.poly(blob, CHAR, width=7)
    halftone(c, blob, GREY_D, spacing=24, r=4)
    for i in range(9):
        a = i/9*360 + rnd.uniform(-12, 12)
        pts = [pol(cx, cy, r, a+rnd.uniform(-14, 14)) for r in (18, 78, 138, 196)]
        c.line(pts, INK, width=13); c.line(pts, ORANGE, width=5)
    c.poly(star_pts(cx, cy, 66, 34, 9, jitter=0.2, seed=8), CRIM_D, width=5)
    c.poly(star_pts(cx, cy, 38, 20, 8, seed=9), ORANGE, outline=None)
    for i in range(10):
        x, y = pol(cx, cy, rnd.uniform(120, 225), rnd.uniform(0, 360))
        c.circle(x, y, rnd.uniform(4, 9), GOLD, width=3)

def fx_shield_shard(c, t=0.5):
    shard_pts = [(128, 18), (196, 96), (172, 224), (104, 240), (58, 128), (82, 58)]
    c.poly(shard_pts, CYAN, width=7)
    c.poly([(128, 18), (196, 96), (172, 224), (128, 150)], CYAN_D, outline=None)
    c.poly([(82, 58), (128, 18), (128, 150), (104, 240), (58, 128)], A(CYAN_L, 200), outline=None)
    c.line([(128, 18), (128, 150), (172, 224)], INK, width=5)
    taper_line(c, (92, 74), (112, 150), 11, 3, WHITE)
    spark4(c, 188, 62, 26, CYAN_L)


def fx_shock_wave(c, t=0.5):
    cx=cy=256; s,_=envelope(t); g=min(s,1.1)
    for f,col,w in [(1.0,GOLD,30),(0.76,WHITE,20),(0.54,GOLD_L,15)]:
        r=214*f*g
        if r>26: ring(c,cx,cy,r,col,width=w)
    for i in range(12):
        a=i*30+t*18; shard(c,*pol(cx,cy,220*g,a),46*g,a,GOLD if i%2 else GOLD_L)
    speed_lines(c,cx,cy,196*g,244*g+8,[i*30+15 for i in range(12)],fill=GOLD_D,w=6)
    if t<0.55: spark4(c,cx,cy,58*(1-t*0.8),WHITE)

def fx_shuriken_aura(c, t=0.5):
    cx = cy = 256; rot = t*260
    for i, (rr, col, w, span) in enumerate([(218, VIO, 34, 250), (168, VIO_L, 24, 210), (122, CYAN, 18, 180)]):
        a0 = rot + i*110
        c.arc([cx-rr, cy-rr, cx+rr, cy+rr], a0, a0+span, INK, width=w+10)
        c.arc([cx-rr, cy-rr, cx+rr, cy+rr], a0, a0+span, col, width=w)
        tip = pol(cx, cy, rr, a0+span); shard(c, tip[0], tip[1], 54, a0+span+90, col)
    speed_lines(c, cx, cy, 226, 250, [rot+i*45 for i in range(8)], fill=VIO_D, w=6)


def fx_smoke_puff(c, t=0.5):
    cloud(c,256,268,198,GREY,GREY_D,seed=12)
    for rr,a0 in [(100,195),(60,165)]:
        c.arc([256-rr,268-rr*0.8,256+rr,268+rr*0.8],a0,a0+185,A(GREY_D,170),width=11)
    cloud(c,136,146,64,GREY,GREY_D,seed=13)
    cloud(c,390,124,50,GREY,GREY_D,seed=14)

def fx_soft_glow(c, t=0.5):
    """旧柔光的漫画版：网点渐隐 + 淡平涂环（仍可当发光底用）。"""
    cx=cy=256
    for r,a in [(248,22),(206,34),(164,50),(124,72),(86,104)]:
        c.circle(cx,cy,r,A(GOLD_L,a),outline=None)
    rnd=random.Random(1)
    for gy in range(24,490,24):
        for gx in range(24,490,24):
            d=math.hypot(gx-cx,gy-cy)
            if d<246 and rnd.random()<(1-d/262)*0.9:
                c.circle(gx,gy,5.0*(1-d/310)+1.2,A(GOLD,165),outline=None)
    c.circle(cx,cy,44,A(WHITE,215),outline=None)

def fx_spark_streak(c, t=0.5):
    taper_line(c, (52, 430), (448, 84), 7, 2, INK)
    body = [(70, 412), (356, 128), (462, 62), (398, 168), (150, 402)]
    c.poly(body, GOLD, width=7)
    c.poly([(120, 392), (356, 160), (430, 96), (368, 182), (190, 368)], GOLD_L, outline=None)
    c.poly([(196, 352), (360, 196), (404, 150), (356, 216), (250, 336)], WHITE, outline=None)
    for x, y, r in [(120, 300, 30), (250, 210, 24), (410, 250, 28), (180, 430, 20)]:
        spark4(c, x, y, r, GOLD_L, rot=18)
    speed_lines(c, 452, 66, 26, 84, [-120, -70, -20], fill=GOLD_D, w=6)

def fx_stun_stars(c, t=0.5):
    c.arc([28, 6, 228, 150], 185, 355, INK, width=13)
    c.arc([28, 6, 228, 150], 185, 355, CYAN_D, width=6)
    for x, y, r, rot in [(44, 62, 30, 12), (128, 34, 38, -8), (212, 62, 30, 20)]:
        spark4(c, x, y, r, GOLD, rot=rot, waist=0.42, width=5)
        spark4(c, x, y, r*0.55, GOLD_L, rot=rot, waist=0.42, outline=None)


def fx_wind_debuff(c, t=0.5):
    for i,(rr,col,w,cy) in enumerate([(52,CYAN,18,52),(34,CYAN_L,14,52),(18,WHITE,10,52)]):
        a0=205+i*75
        c.arc([58-rr,cy-rr,58+rr,cy+rr],a0,a0+245,INK,width=w+8)
        c.arc([58-rr,cy-rr,58+rr,cy+rr],a0,a0+245,col,width=w)
    shard(c,102,30,34,-30,JADE); shard(c,108,66,28,20,JADE_L)
    c.poly([(32,94),(96,94),(64,124)],CRIM,width=5)

def fx_wind_ribbon(c, t=0.5):
    def spine(f):
        return (30+f*452, 272+math.sin(f*math.pi*2.0+0.3)*104*(0.35+0.65*f)-f*86)
    top,bot=[],[]
    for i in range(31):
        f=i/30; x,y=spine(f); wdt=118*math.sin(math.pi*min(f*1.1,1))**0.55+4
        top.append((x,y-wdt/2)); bot.append((x,y+wdt/2))
    body=top+bot[::-1]; c.poly(body,CYAN,width=8); halftone(c,body,CYAN_D,spacing=24,r=4)
    top2,bot2=[],[]
    for i in range(31):
        f=i/30; x,y=spine(f); wdt=44*math.sin(math.pi*f)**0.6
        top2.append((x,y-wdt/2)); bot2.append((x,y+wdt/2))
    c.poly(top2+bot2[::-1],WHITE,outline=None)
    for y in (96,150,410,452):
        taper_line(c,(24,y),(210,y-18),8,1,CYAN_D)
    spark4(c,452,150,32,CYAN_L)


def fx_xia_wind_vortex(c, t=0.5):
    cx=256; s,_=envelope(t); grow=min(s,1.08)
    body=[(cx-196*grow,84),(cx+196*grow,84),(cx+58*grow,452),(cx-58*grow,452)]
    c.poly(body,A(CYAN,80),outline=None)
    for i in range(9):
        f=i/8; y=452-f*368*grow; rx=(54+f*164)*grow; ry=rx*0.3
        col=[CYAN_D,CYAN,CYAN_L,CYAN,CYAN_L,CYAN,CYAN_L,CYAN,WHITE][i]
        c.arc([cx-rx,y-ry,cx+rx,y+ry],0,360,INK,width=50)
        c.arc([cx-rx,y-ry,cx+rx,y+ry],0,360,col,width=38)
        off=(t*360+i*64)%360
        c.arc([cx-rx,y-ry,cx+rx,y+ry],off,off+125,WHITE,width=11)
    ring(c,cx,462,152*grow,CYAN,width=16,ry=0.26)
    rnd=random.Random(15)
    for i in range(9):
        a=t*360+rnd.uniform(0,360); f=rnd.uniform(0.15,1)
        x=cx+math.cos(math.radians(a))*(64+f*178)*grow
        y=452-f*380*grow+math.sin(math.radians(a))*26
        taper_line(c,(x-16,y+6),(x+18,y-8),13,2,JADE if i%3 else GOLD_L)

def proj_hellfire_orb(c, t=0.5):
    cx = cy = 192
    for i in range(9):  # 火焰尖角环
        a = i*40 + 12
        tip = pol(cx, cy, 182, a); b1 = pol(cx, cy, 128, a-17); b2 = pol(cx, cy, 128, a+17)
        c.poly([tip, b1, b2], ORANGE if i % 2 else CRIM, width=6)
    c.circle(cx, cy, 138, CRIM, width=8)
    halftone(c, [pol(cx, cy, 132, i/28*360) for i in range(28)], CRIM_D, spacing=24, r=4.4)
    c.circle(cx, cy, 102, ORANGE, outline=None)
    c.arc([cx-84, cy-84, cx+84, cy+84], 130, 400, GOLD, width=30)
    c.circle(cx, cy, 56, GOLD, width=6)
    c.circle(cx, cy, 32, WHITE, outline=None)
    taper_line(c, (cx-88, cy-70), (cx-40, cy-104), 13, 4, CRIM_L)

def proj_kunai(c, t=0.5):
    cy = 96
    for y in (34, 158):
        taper_line(c, (6, y), (150, y), 6, 1, STEEL_D)
    c.circle(52, cy, 34, STEEL, width=7)          # 尾环
    c.circle(52, cy, 18, (0, 0, 0, 0), outline=INK, width=6)
    handle = [(78, cy-24), (196, cy-20), (196, cy+20), (78, cy+24)]
    c.poly(handle, CRIM_D, width=6)
    for i in range(4):                              # 缠绳菱格
        x = 96+i*27
        c.poly([(x, cy), (x+13, cy-18), (x+26, cy), (x+13, cy+18)], CRIM, outline=INK, width=3)
    blade = [(196, cy-30), (330, cy-34), (496, cy), (330, cy+34), (196, cy+30)]
    c.poly(blade, STEEL, width=7)
    c.poly([(196, cy), (330, cy-34), (496, cy), (330, cy)], WHITE, outline=None)
    c.line([(210, cy), (470, cy)], STEEL_D, width=6)
    taper_line(c, (250, cy-22), (400, cy-8), 9, 2, WHITE)

def proj_nail(c, t=0.5):
    cy = 18
    c.poly([(4, 4), (16, 4), (16, 32), (4, 32)], STEEL_D, width=3)
    body = [(16, 11), (72, 14), (93, cy), (72, 22), (16, 25)]
    c.poly(body, STEEL, width=3)
    c.poly([(16, 11), (72, 14), (93, cy), (16, cy)], WHITE, outline=None)

def proj_rune_bolt(c, t=0.5):
    cy = 64
    for y, ln in [(22, 90), (106, 90), (cy, 60)]:
        taper_line(c, (4, y), (ln, y), 7, 1, VIO_D)
    body = [(52, cy), (128, 14), (246, cy), (128, 114)]
    c.poly(body, VIO, width=7)
    halftone(c, body, VIO_D, spacing=20, r=3.6)
    c.poly([(84, cy), (132, 38), (214, cy), (132, 90)], VIO_L, outline=None)
    c.poly([(118, cy), (140, 52), (186, cy), (140, 76)], WHITE, outline=None)
    for x, y in [(96, 34), (96, 94), (150, 26)]:
        spark4(c, x, y, 15, VIO_L, rot=12, width=3)

def proj_shuriken(c, t=0.5):
    cx = cy = 256
    for i in range(4):
        a = i*90 - 90
        tip = pol(cx, cy, 238, a)
        e1 = pol(cx, cy, 120, a+38); e2 = pol(cx, cy, 66, a+52)
        e3 = pol(cx, cy, 66, a-52); e4 = pol(cx, cy, 150, a-26)
        mid = pol(cx, cy, 150, a+6)
        c.poly([tip, e1, e2, e3, e4], STEEL, width=8)
        c.poly([tip, mid, e4], WHITE, outline=None)
        c.line([pol(cx, cy, 78, a), pol(cx, cy, 208, a+4)], STEEL_D, width=7)
    c.circle(cx, cy, 74, STEEL_D, width=8)
    c.circle(cx, cy, 48, CRIM, width=6)
    c.circle(cx, cy, 24, CHAR, width=5)
    for a in (30, 150, 210, 330):
        x, y = pol(cx, cy, 62, a); c.circle(x, y, 9, GOLD, width=4)

def proj_wind_blade(c, t=0.5):
    slash_draw(c, 240, 300, 232, 104, -152, 26, CYAN, CYAN_L, CYAN_D)
    c.poly(crescent_pts(240, 300, 128, 40, -130, 6), JADE, width=6)
    spark4(c, *pol(240, 300, 238, 22), 36, WHITE)

# ================= 注册表 =================
# name -> (w, h, draw_fn)
SINGLES = {
    "vfx_attack_alert": (128, 128, fx_attack_alert),
    "vfx_bleed_drop": (128, 128, fx_bleed_drop),
    "vfx_blink_beam": (1024, 256, fx_blink_beam),
    "vfx_blood_splat": (512, 512, fx_blood_splat),
    "vfx_boss_rune_circle": (512, 512, fx_boss_rune_circle),
    "vfx_comic_dust_ring": (512, 256, fx_dust_ring),
    "vfx_comic_impact_burst": (512, 512, fx_comic_impact_burst),
    "vfx_comic_slash_heavy": (512, 512, fx_slash_heavy),
    "vfx_comic_slash_light": (512, 512, fx_slash_light),
    "vfx_comic_slash_spin": (512, 512, fx_slash_spin),
    "vfx_cross_slash": (512, 512, fx_cross_slash),
    "vfx_electric_arc": (512, 512, fx_electric_arc),
    "vfx_fist_shock_cone": (512, 384, fx_fist_shock_cone),
    "vfx_fist_whirlwind": (512, 512, fx_fist_whirlwind),
    "vfx_flame_wisp": (512, 512, fx_flame_wisp),
    "vfx_heal_aura": (512, 512, fx_heal_aura),
    "vfx_hit_ring_sharp": (512, 512, fx_hit_ring_sharp),
    "vfx_impact_star": (512, 512, fx_impact_star),
    "vfx_luo_skill_quake": (768, 384, fx_luo_quake),
    "vfx_muzzle_flash": (512, 512, fx_muzzle_flash),
    "vfx_parry_star": (512, 512, fx_parry_star),
    "vfx_pickup_glint": (256, 512, fx_pickup_glint),
    "vfx_rock_chunk": (256, 256, fx_rock_chunk),
    "vfx_scorch_crack": (512, 512, fx_scorch_crack),
    "vfx_shield_shard": (256, 256, fx_shield_shard),
    "vfx_shock_wave": (512, 512, fx_shock_wave),
    "vfx_shuriken_aura": (512, 512, fx_shuriken_aura),
    "vfx_smoke_puff": (512, 512, fx_smoke_puff),
    "vfx_soft_glow": (512, 512, fx_soft_glow),
    "vfx_spark_streak": (512, 512, fx_spark_streak),
    "vfx_stun_stars": (256, 128, fx_stun_stars),
    "vfx_wind_debuff": (128, 128, fx_wind_debuff),
    "vfx_wind_ribbon": (512, 512, fx_wind_ribbon),
    "vfx_xia_wind_vortex": (512, 512, fx_xia_wind_vortex),
    "proj_hellfire_orb": (384, 384, proj_hellfire_orb),
    "proj_kunai": (512, 192, proj_kunai),
    "proj_nail": (96, 36, proj_nail),
    "proj_rune_bolt": (256, 128, proj_rune_bolt),
    "proj_shuriken": (512, 512, proj_shuriken),
    "proj_wind_blade": (512, 384, proj_wind_blade),
}
GOLD_FX = impact_frame(GOLD, GOLD_L, GOLD_D)
CRIM_FX = impact_frame(CRIM, CRIM_L, CRIM_D)

# 序列：name -> (w, h, fn, 帧数)
SEQUENCES = {
    "vfx_comic_slash_light": (512, 512, fx_slash_light, 6),
    "vfx_comic_slash_heavy": (512, 512, fx_slash_heavy, 6),
    "vfx_comic_slash_spin": (512, 512, fx_slash_spin, 6),
    "vfx_fist_shock_cone": (512, 384, fx_fist_shock_cone, 6),
    "vfx_fist_whirlwind": (512, 512, fx_fist_whirlwind, 6),
    "vfx_comic_impact_burst": (512, 512, fx_comic_impact_burst, 6),
    "vfx_comic_dust_ring": (512, 256, fx_dust_ring, 6),
    "vfx_shock_wave": (512, 512, fx_shock_wave, 6),
    "vfx_heal_aura": (512, 512, fx_heal_aura, 6),
    "vfx_luo_skill_quake": (768, 384, fx_luo_quake, 6),
    "vfx_xia_wind_vortex": (512, 512, fx_xia_wind_vortex, 6),
    "vfx_boss_rune_circle": (512, 512, fx_boss_rune_circle, 6),
    "vfx_cross_slash": (512, 512, fx_cross_slash, 6),
    "vfx_blink_beam": (1024, 256, fx_blink_beam, 6),
    "vfx_impact_gold": (256, 256, GOLD_FX, 5),
    "vfx_impact_crimson": (256, 256, CRIM_FX, 5),
}

def render(w, h, fn, t, fade=True):
    ss = 4 if max(w, h) <= 128 else (2 if max(w, h) > 768 else SS)
    c = C(w, h, ss=ss)
    fn(c, t)
    _, a = envelope(t)
    return c.finish(alpha=a if fade else 1.0)

def main():
    made = []
    for name, (w, h, fn) in SINGLES.items():
        render(w, h, fn, 0.5, fade=False).save(os.path.join(OUT, name + ".png"))
        made.append(name + ".png")
    # 原有金/绯红命中 0-4 同名重绘
    for base, fn in [("vfx_impact_gold", GOLD_FX), ("vfx_impact_crimson", CRIM_FX)]:
        for i in range(5):
            render(256, 256, fn, i/4).save(os.path.join(OUT, f"{base}_{i}.png"))
            made.append(f"{base}_{i}.png")
    seq_frames = 0
    for name, (w, h, fn, n) in SEQUENCES.items():
        for i in range(n):
            render(w, h, fn, i/(n-1)).save(os.path.join(OUT, f"{name}_seq{i}.png"))
            seq_frames += 1
    print(f"singles+impact = {len(made)}, sequences = {len(SEQUENCES)} sets / {seq_frames} frames")
    contact_sheet()

def contact_sheet():
    names = sorted(n for n in os.listdir(OUT) if n.endswith(".png") and n != "contact_sheet.png")
    cols, cell_w, cell_h, label_h = 8, 240, 200, 30
    rows = math.ceil(len(names)/cols)
    sheet = Image.new("RGB", (cols*cell_w, rows*(cell_h+label_h)), (24, 22, 34))
    d = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 14)
    except Exception:
        font = ImageFont.load_default()
    for idx, name in enumerate(names):
        im = Image.open(os.path.join(OUT, name)).convert("RGBA")
        im.thumbnail((cell_w-16, cell_h-16), Image.LANCZOS)
        x = (idx % cols)*cell_w; y = (idx//cols)*(cell_h+label_h)
        d.rectangle([x+2, y+2, x+cell_w-3, y+cell_h+label_h-3], outline=(70, 66, 92), width=1)
        sheet.paste(im, (x+(cell_w-im.width)//2, y+(cell_h-im.height)//2), im)
        d.text((x+8, y+cell_h+4), name.replace(".png", ""), fill=(225, 222, 240), font=font)
    sheet.save(os.path.join(OUT, "contact_sheet.png"))
    print(f"contact_sheet: {len(names)} imgs, {sheet.size}")

if __name__ == "__main__":
    main()
