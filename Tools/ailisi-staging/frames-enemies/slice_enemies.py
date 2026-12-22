#!/usr/bin/env python3
"""敌人补帧切帧：白底 BFS 洪水抠图 + 512x512 对齐（中心 x=256、脚底 y=496）。
规范见 HANDOFF.md 6.1：lum>=234 且 sat<=20 从四边 BFS + 闭合白洞清理 + 边缘消白边；
缩放按躯干非透明像素面积与该角色 idle 原画归一化（整表共用一个缩放比，取 idle1 格计算，
保证同表 6 帧比例一致）。"""
import os
from collections import deque
import numpy as np
from PIL import Image

ROOT = os.path.expanduser("~/workspace/projects/luoxiang2-remake")
STAGE = os.path.join(ROOT, "Tools/ailisi-staging/frames-enemies")
NAMES = ["idle1", "run_mid_a", "run_mid_b", "atk1_mid", "atk2_mid", "hurt_mid"]
FORMS = {
    "Guard": "guard",
    "GuardBroken": "guardbroken",
    "GuardGrandpa": "guardgrandpa",
    "WuShurui": "wushurui",
}


def white_mask(rgb):
    a = rgb.astype(np.int16)
    lum = a.mean(axis=2)
    sat = a.max(axis=2) - a.min(axis=2)
    return (lum >= 234) & (sat <= 20)


def flood_bg(rgb):
    """从四边出发 BFS，只穿过近白像素，返回背景掩码。"""
    h, w = rgb.shape[:2]
    cand = white_mask(rgb)
    bg = np.zeros((h, w), bool)
    q = deque()
    for x in range(w):
        for y in (0, h - 1):
            if cand[y, x] and not bg[y, x]:
                bg[y, x] = True; q.append((y, x))
    for y in range(h):
        for x in (0, w - 1):
            if cand[y, x] and not bg[y, x]:
                bg[y, x] = True; q.append((y, x))
    while q:
        y, x = q.popleft()
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < h and 0 <= nx < w and cand[ny, nx] and not bg[ny, nx]:
                bg[ny, nx] = True; q.append((ny, nx))
    return bg


def clean_holes(rgb, bg, min_area=300):
    """闭合白洞清理：被人物围住的大块纯白（手臂与躯干之间等）也算背景；
    小块（眼白/牙齿/高光）保留。"""
    a = rgb.astype(np.int16)
    lum = a.mean(axis=2); sat = a.max(axis=2) - a.min(axis=2)
    cand = (lum >= 245) & (sat <= 12) & ~bg
    seen = np.zeros_like(cand)
    h, w = cand.shape
    ys, xs = np.where(cand)
    for sy, sx in zip(ys, xs):
        if seen[sy, sx]:
            continue
        comp = []; q = deque([(sy, sx)]); seen[sy, sx] = True
        while q:
            y, x = q.popleft(); comp.append((y, x))
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                ny, nx = y + dy, x + dx
                if 0 <= ny < h and 0 <= nx < w and cand[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True; q.append((ny, nx))
        if len(comp) >= min_area:
            for y, x in comp:
                bg[y, x] = True
    return bg


def decontaminate(rgba):
    """边缘消白边：与透明相邻的亮像素压暗 1px，并去掉近纯白残边。"""
    alpha = rgba[:, :, 3]
    solid = alpha > 0
    eroded = solid.copy()
    eroded[1:, :] &= solid[:-1, :]; eroded[:-1, :] &= solid[1:, :]
    eroded[:, 1:] &= solid[:, :-1]; eroded[:, :-1] &= solid[:, 1:]
    edge = solid & ~eroded
    rgb = rgba[:, :, :3].astype(np.float32)
    lum = rgb.mean(axis=2)
    kill = edge & (lum >= 248)
    rgba[kill, 3] = 0
    bright_edge = edge & (lum > 170) & ~kill
    rgb[bright_edge] *= 0.82
    rgba[:, :, :3] = np.clip(rgb, 0, 255).astype(np.uint8)
    return rgba


def drop_small_components(rgba, min_frac=0.01):
    """去掉邻格串入的小碎点：只保留面积 >= 最大连通域 1% 的前景块（盾/尾巴等大块保留）。"""
    solid = rgba[:, :, 3] > 10
    seen = np.zeros_like(solid); comps = []
    ys, xs = np.where(solid)
    H, W = solid.shape
    for sy, sx in zip(ys, xs):
        if seen[sy, sx]:
            continue
        comp = []; q = deque([(sy, sx)]); seen[sy, sx] = True
        while q:
            y, x = q.popleft(); comp.append((y, x))
            for dy, dx in ((1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)):
                ny, nx = y+dy, x+dx
                if 0 <= ny < H and 0 <= nx < W and solid[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True; q.append((ny, nx))
        comps.append(comp)
    if not comps:
        return rgba
    biggest = max(len(c) for c in comps)
    out = rgba.copy()
    for comp in comps:
        if len(comp) < max(200, biggest * min_frac):
            for y, x in comp:
                out[y, x, 3] = 0
    return out


def torso_area(alpha):
    ys, xs = np.where(alpha > 10)
    top, bot = ys.min(), ys.max()
    y0 = int(top + 0.18 * (bot - top)); y1 = int(top + 0.55 * (bot - top))
    return int((alpha[y0:y1, :] > 10).sum()), bot - top + 1


def main():
    for folder, prefix in FORMS.items():
        cands = [os.path.join(STAGE, folder, f)
                 for f in os.listdir(os.path.join(STAGE, folder))
                 if f.startswith("media-generation") and f.endswith((".webp", ".png"))]
        sheet_path = max(cands, key=os.path.getmtime)  # 重生时取最新一张
        img = Image.open(sheet_path).convert("RGB")
        rgb = np.array(img)
        bg = clean_holes(rgb, flood_bg(rgb))
        rgba = np.dstack([rgb, np.where(bg, 0, 255).astype(np.uint8)])
        rgba = decontaminate(rgba)
        H, W = bg.shape

        # 按 2 行 3 列格子归组前景像素
        cells = []
        for r in range(2):
            for c in range(3):
                sub = drop_small_components(
                    rgba[r * H // 2:(r + 1) * H // 2, c * W // 3:(c + 1) * W // 3])
                ys, xs = np.where(sub[:, :, 3] > 10)
                crop = sub[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
                cells.append(crop)

        ref = np.array(Image.open(
            f"{ROOT}/Assets/_Game/Art/Characters/{folder}/{prefix}_idle.png"
        ).convert("RGBA"))
        ref_torso, ref_h = torso_area(ref[:, :, 3])
        cell_torso, cell_h = torso_area(cells[0][:, :, 3])
        scale = float(np.sqrt(ref_torso / cell_torso))
        if folder == "GuardGrandpa":
            # 躯干法偏大 5%，与身高比取几何平均
            scale = float(np.sqrt(scale * (ref_h / cell_h)))
        if folder == "WuShurui":
            # 原画 idle 是正面宽袍、生成图是侧面，躯干面积不可比（会放大到溢出画布），改用身高比
            scale = ref_h / cell_h
        print(f"{folder}: ref torso={ref_torso} h={ref_h}; idle1 torso={cell_torso} "
              f"h={cell_h}; scale={scale:.3f} (height-ratio would be {ref_h/cell_h:.3f})")

        for name, crop in zip(NAMES, cells):
            im = Image.fromarray(crop, "RGBA")
            fit = min(1.0, 504 / (im.width * scale), 492 / (im.height * scale))
            nw = max(1, round(im.width * scale * fit))
            nh = max(1, round(im.height * scale * fit))
            im = im.resize((nw, nh), Image.LANCZOS)
            # 缩放后按 alpha 重新取 bbox，中心 x=256、脚底 y=496（底边 exclusive）
            a = np.array(im)[:, :, 3]
            ys, xs = np.where(a > 10)
            im = im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
            canvas = Image.new("RGBA", (512, 512), (0, 0, 0, 0))
            canvas.alpha_composite(im, (256 - im.width // 2, 496 - im.height))
            out = os.path.join(STAGE, folder, f"{prefix}_{name}.png")
            canvas.save(out)
            print(f"  {prefix}_{name}.png  pose {im.width}x{im.height}")


if __name__ == "__main__":
    main()
