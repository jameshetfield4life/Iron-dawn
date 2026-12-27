#!/usr/bin/env python3
"""Iron Dawn amblemi: celik kalkan, dogan gunes, celik migfer ve yildiz. Cikti: uygulama ikonu + menu logosu."""
import math, sys
from PIL import Image, ImageDraw, ImageFilter
S = 2048
def lerp(a, b, t): return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))
def vgrad(top, bot):
    g = Image.new('RGBA', (S, S))
    d = ImageDraw.Draw(g)
    for y in range(S): d.line([(0, y), (S, y)], fill=lerp(top, bot, y / (S - 1)) + (255,))
    return g
def mask(fn):
    m = Image.new('L', (S, S), 0); fn(ImageDraw.Draw(m)); return m
def P(pts): return [(x * S, y * S) for x, y in pts]
def shield(k):
    pts = [(0.5, 0.04), (0.91, 0.17), (0.88, 0.60), (0.73, 0.82), (0.5, 0.96), (0.27, 0.82), (0.12, 0.60), (0.09, 0.17)]
    return P([(0.5 + (x - 0.5) * k, 0.5 + (y - 0.5) * k) for x, y in pts])

def emblem():
    out = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    out.paste(vgrad((250, 214, 120), (138, 96, 34)), (0, 0), mask(lambda d: d.polygon(shield(1.0), fill=255)))
    out.paste(vgrad((40, 36, 36), (18, 18, 22)), (0, 0), mask(lambda d: d.polygon(shield(0.945), fill=255)))
    inner = mask(lambda d: d.polygon(shield(0.90), fill=255))
    sky = vgrad((28, 36, 58), (222, 120, 46))
    d = ImageDraw.Draw(sky)
    cx, cy = 0.5 * S, 0.64 * S
    for k in range(11):
        a = math.pi + math.pi * (k + 0.5) / 11
        d.polygon([(cx, cy), (cx + math.cos(a - 0.07) * S, cy + math.sin(a - 0.07) * S), (cx + math.cos(a + 0.07) * S, cy + math.sin(a + 0.07) * S)], fill=(255, 196, 92, 255))
    r = 0.25 * S
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=(255, 224, 138, 255))
    d.rectangle([0, cy, S, S], fill=(22, 24, 30, 255))
    for k, x in enumerate((0.16, 0.30, 0.70, 0.84)):   # cephe hatti: kazik ve teller
        d.line(P([(x - 0.03, 0.69), (x + 0.03, 0.60 + 0.01 * (k % 2))]), fill=(22, 24, 30, 255), width=int(S * 0.014))
        d.line(P([(x + 0.03, 0.69), (x - 0.03, 0.61)]), fill=(22, 24, 30, 255), width=int(S * 0.014))
    out.paste(sky, (0, 0), inner)
    # migfer
    def helm(dd, grow=0.0):
        dd.pieslice([(0.27 - grow) * S, (0.36 - grow) * S, (0.73 + grow) * S, (0.84 + grow) * S], 180, 360, fill=255)
        dd.polygon(P([(0.27 - grow, 0.59), (0.73 + grow, 0.59), (0.82 + grow, 0.69 + grow), (0.68, 0.665 + grow), (0.32, 0.665 + grow), (0.18 - grow, 0.69 + grow)]), fill=255)
    out.paste(Image.new('RGBA', (S, S), (12, 12, 14, 255)), (0, 0), mask(lambda dd: helm(dd, 0.018)))
    hm = mask(helm)
    steel = vgrad((150, 160, 160), (34, 40, 42))
    out.paste(steel, (0, 0), hm)
    hi = Image.new('L', (S, S), 0); ImageDraw.Draw(hi).arc([0.33 * S, 0.41 * S, 0.67 * S, 0.77 * S], 195, 262, fill=170, width=int(S * 0.022))
    out.paste(Image.new('RGBA', (S, S), (235, 240, 240, 255)), (0, 0), hi.filter(ImageFilter.GaussianBlur(S * 0.006)))
    d = ImageDraw.Draw(out)
    d.line(P([(0.285, 0.588), (0.715, 0.588)]), fill=(20, 24, 26, 255), width=int(S * 0.016))
    pts = []
    for k in range(10):
        a = math.radians(-90 + 36 * k); rr = (0.062 if k % 2 == 0 else 0.026) * S
        pts.append((0.5 * S + rr * math.cos(a), 0.505 * S + rr * math.sin(a)))
    d.polygon(pts, fill=(255, 210, 100, 255))
    # alt serit: uc rutbe cizgisi
    for k in range(3):
        y = 0.73 + k * 0.055; w = 0.17 - k * 0.04
        d.line(P([(0.5 - w, y), (0.5, y + 0.045), (0.5 + w, y)]), fill=(240, 196, 90, 255), width=int(S * 0.022), joint='curve')
    return out

e = emblem()
icon = vgrad((46, 40, 40), (12, 12, 16)); small = e.resize((int(S * 0.9), int(S * 0.9)), Image.LANCZOS)
icon.alpha_composite(small, (int(S * 0.05), int(S * 0.05)))
icon.resize((512, 512), Image.LANCZOS).save(sys.argv[1])
e.resize((384, 384), Image.LANCZOS).save(sys.argv[2], 'PNG')
