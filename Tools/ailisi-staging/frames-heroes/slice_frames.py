#!/usr/bin/env python3
"""艾莉丝版主角补帧切帧：白底动作表 -> 512x512 RGBA 单帧。

规范（HANDOFF 6.1）：面朝右、水平中心 x=256、脚底基线 y=496（alpha 底边=496，
与现有帧一致）、按躯干非透明像素面积与该形态 idle 帧归一化缩放、
白底抠图用四边 BFS 洪水填充（lum>=234 且 sat<=20）+ 闭合白洞清理 + 边缘消白边。
缩放按每张动作表内各图躯干面积中位数统一计算，避免同表内逐帧缩放抖动。
"""
import os
from collections import deque

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.expanduser("~/workspace/projects/luoxiang2-remake")
STAGE = os.path.join(ROOT, "Tools/ailisi-staging/frames-heroes")
CHARS = os.path.join(ROOT, "Assets/_Game/Art/Characters")

MOVE = ["idle1", "run_mid_a", "run_mid_b", "jump_mid_a",
        "jump_mid_b", "dodge_mid_a", "dodge_mid_b", "hurt_mid"]
JOBS = {
    "LuoHammer": ("luohammer", [
        ("luohammer_move_v1.webp", MOVE),
        ("luohammer_combat_v1.webp",
         ["atk1_mid", "atk2_mid", "atk3_mid", "skill_mid_a", "skill_mid_b"]),
    ]),
    "Xia": ("xia", [
        ("xia_move_v1.webp", MOVE),
        ("xia_combat_v2.webp",
         ["atk1_mid", "atk2_mid", "atk3_mid",
          "skill0", "skill1", "skill2", "skill3"]),
    ]),
    "XiaWind": ("xiawind", [
        ("xiawind_move_v1.webp", MOVE),
        ("xiawind_combat_v1.webp",
         ["atk1_mid", "atk2_mid", "atk3_mid", "skill_mid_a", "skill_mid_b"]),
    ]),
    "ZhuoNinja": ("zhuoninja", [
        ("zhuoninja_move_v1.webp", MOVE),
        ("zhuoninja_combat_v2.webp",
         ["atk1_mid", "atk2_mid", "atk3_mid", "skill_mid", "skill_recast_mid"]),
    ]),
}


def white_mask(rgb):
    f = rgb.astype(np.float32)
    lum = 0.299 * f[:, :, 0] + 0.587 * f[:, :, 1] + 0.114 * f[:, :, 2]
    sat = f.max(axis=2) - f.min(axis=2)
    return (lum >= 234) & (sat <= 20)


def flood_background(white):
    """从四边出发 BFS，只吃与边缘连通的白像素。"""
    h, w = white.shape
    bg = np.zeros((h, w), bool)
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            if white[y, x] and not bg[y, x]:
                bg[y, x] = True
                q.append((y, x))
    for y in range(h):
        for x in (0, w - 1):
            if white[y, x] and not bg[y, x]:
                bg[y, x] = True
                q.append((y, x))
    while q:
        y, x = q.popleft()
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < h and 0 <= nx < w and white[ny, nx] and not bg[ny, nx]:
                bg[ny, nx] = True
                q.append((ny, nx))
    return bg


def cutout(path):
    """返回 RGBA 数组：抠白底、清闭合白洞、边缘消白边。"""
    rgb = np.array(Image.open(path).convert("RGB"))
    white = white_mask(rgb)
    bg = flood_background(white)
    # 闭合白洞清理：未与边缘连通的白区，面积够大才算洞（保眼白/牙/高光）
    holes, n = ndimage.label(white & ~bg)
    if n:
        sizes = ndimage.sum_labels(np.ones_like(holes), holes, range(1, n + 1))
        big = np.isin(holes, np.where(sizes >= 300)[0] + 1)
        bg |= big
    alpha = np.where(bg, 0, 255).astype(np.uint8)
    # 边缘消白边：紧贴背景的亮色低饱和像素直接去掉一圈，其余边缘压暗
    near_bg = ndimage.binary_dilation(bg) & ~bg
    f = rgb.astype(np.float32)
    lum = 0.299 * f[:, :, 0] + 0.587 * f[:, :, 1] + 0.114 * f[:, :, 2]
    sat = f.max(axis=2) - f.min(axis=2)
    fringe = near_bg & (lum >= 200) & (sat <= 32)
    alpha[fringe] = 0
    edge = ndimage.binary_dilation(alpha == 0) & (alpha > 0)
    rgb = rgb.copy()
    rgb[edge] = (rgb[edge].astype(np.float32) * 0.90).astype(np.uint8)
    return np.dstack([rgb, alpha])


def torso_area(alpha):
    ys = np.where(alpha.any(axis=1))[0]
    if len(ys) == 0:
        return 0
    top, h = ys.min(), ys.max() - ys.min() + 1
    band = alpha[top + int(0.30 * h): top + int(0.62 * h)]
    return int(band.sum())


def figures(rgba, expect):
    """连通域分图：大块是人物，小块归到最近的人物；按行、列排序。"""
    alpha = rgba[:, :, 3] > 0
    lab, n = ndimage.label(alpha, structure=np.ones((3, 3)))
    sizes = ndimage.sum_labels(np.ones_like(lab), lab, range(1, n + 1))
    order = np.argsort(sizes)[::-1]
    main = sorted(order[:expect] + 1)
    cents = {i: np.array(ndimage.center_of_mass(alpha, lab, i)) for i in main}
    assign = {}
    for i in range(1, n + 1):
        if i in main:
            assign[i] = i
        elif sizes[i - 1] >= 20:  # 丢弃噪点，余下碎片归最近人物
            c = np.array(ndimage.center_of_mass(alpha, lab, i))
            assign[i] = min(main, key=lambda m: np.linalg.norm(cents[m] - c))
    figs = []
    for m in main:
        mask = np.isin(lab, [i for i, a in assign.items() if a == m])
        ys, xs = np.where(mask)
        crop = rgba[ys.min():ys.max() + 1, xs.min():xs.max() + 1].copy()
        crop[~mask[ys.min():ys.max() + 1, xs.min():xs.max() + 1], 3] = 0
        figs.append({"img": crop, "cx": xs.mean(), "cy": ys.mean(),
                     "torso": torso_area(crop[:, :, 3] > 0)})
    # 分行：cy 间距大者断行，行内按 cx 排
    figs.sort(key=lambda f: f["cy"])
    rows, cur = [], [figs[0]]
    for f in figs[1:]:
        if f["cy"] - cur[-1]["cy"] > 120:
            rows.append(cur)
            cur = [f]
        else:
            cur.append(f)
    rows.append(cur)
    return [f for row in rows for f in sorted(row, key=lambda f: f["cx"])]


def place(fig, scale):
    """缩放后贴到 512 画布：alpha 质心 x=256、底边 y=496。"""
    im = Image.fromarray(fig["img"], "RGBA")
    nw = max(1, round(im.width * scale))
    nh = max(1, round(im.height * scale))
    im = im.resize((nw, nh), Image.LANCZOS)
    a = np.array(im)[:, :, 3] > 10
    ys, xs = np.where(a)
    # 中心锚点用躯干带质心，长武器伸出时身体不漂移
    top, hh = ys.min(), ys.max() - ys.min() + 1
    band = a[top + int(0.30 * hh): top + int(0.62 * hh)]
    anchor_x = np.where(band)[1].mean()
    canvas = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
    px = round(256 - anchor_x)
    px = min(max(px, 2 - xs.min()), 510 - xs.max())  # 防贴边裁切，质心让位
    canvas.alpha_composite(im, (px, 496 - (ys.max() + 1)))
    return canvas


def main():
    for char, (prefix, sheets) in JOBS.items():
        idle = np.array(Image.open(
            os.path.join(CHARS, char, f"{prefix}_idle.png")).convert("RGBA"))
        idle_torso = torso_area(idle[:, :, 3] > 10)
        outdir = os.path.join(STAGE, char)
        os.makedirs(outdir, exist_ok=True)
        for sheet, names in sheets:
            rgba = cutout(os.path.join(STAGE, "sheets", sheet))
            figs = figures(rgba, len(names))
            assert len(figs) == len(names), (sheet, len(figs), len(names))
            med = float(np.median([f["torso"] for f in figs]))
            sheet_scale = (idle_torso / med) ** 0.5
            print(f"{sheet}: figures={len(figs)} idle_torso={idle_torso} "
                  f"sheet_torso_median={med:.0f} sheet_scale={sheet_scale:.3f}")
            for fig, name in zip(figs, names):
                # 逐图躯干归一化，钳制在整表缩放 ±5% 内防姿势偏差放大
                scale = (idle_torso / fig["torso"]) ** 0.5
                scale = min(max(scale, sheet_scale * 0.95), sheet_scale * 1.05)
                h, w = fig["img"].shape[:2]
                if name == "idle1":
                    # 呼吸帧与原 idle 等高，避免循环时身高跳变
                    ys = np.where(idle[:, :, 3] > 10)[0]
                    scale = (ys.max() - ys.min() + 1) / h
                # 适配画布：宽姿势（刀尖/锤头）不许裁切，必要时整体缩小
                scale = min(scale, 500 / w, 488 / h)
                out = place(fig, scale)
                path = os.path.join(outdir, f"{prefix}_{name}.png")
                out.save(path)
                a = np.array(out)[:, :, 3] > 10
                ys, xs = np.where(a)
                print(f"  {prefix}_{name}.png torso={fig['torso']} "
                      f"bbox=({xs.min()},{ys.min()},{xs.max()},{ys.max()}) "
                      f"centroid_x={xs.mean():.0f}")


if __name__ == "__main__":
    main()
