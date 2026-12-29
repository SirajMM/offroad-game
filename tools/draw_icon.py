#!/usr/bin/env python3
"""Draws the app icon into Assets/Offroad/Art/Icon: a ridge with a tyre track climbing it, made of simple shapes. Needs rsvg-convert.

432 px is Android's adaptive size, of which only the middle circle of 264 px is safe from the masks of launchers.

Run from anywhere:  python3 tools/draw_icon.py
"""
import pathlib, subprocess

AMBER,LIGHT,DEEP,DARK,INK='#F2A93B','#FFC766','#A85F1C','#171B1A','#0D100F'
def chevrons():
    out=[]; n=5
    for i in range(n):
        t=i/(n-1)
        y=338-190*(t**0.80); w=66*(1-t)+13*t; h=29*(1-t)+7.5*t; d=25*(1-t)+6*t
        gap=5.5*(1-t)+1.6*t
        for s in (-1,1):
            x0=216+s*gap; x1=216+s*w
            out.append(f'M{x0:.1f} {y-d:.1f} L{x1:.1f} {y:.1f} L{x1:.1f} {y+h:.1f} L{x0:.1f} {y-d+h:.1f} Z')
    return ' '.join(out)
def back():
    return f'''<defs><linearGradient id="s" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2B322F"/><stop offset=".62" stop-color="{DARK}"/><stop offset="1" stop-color="{INK}"/></linearGradient>
<radialGradient id="g" cx=".5" cy=".50" r=".46"><stop offset="0" stop-color="#C9792A" stop-opacity=".55"/><stop offset="1" stop-color="#C9792A" stop-opacity="0"/></radialGradient></defs>
<rect width="432" height="432" fill="url(#s)"/><rect width="432" height="432" fill="url(#g)"/>
<path d="M0 262 L62 206 L104 236 L150 190 L216 250 L286 186 L330 232 L372 200 L432 258 V432 H0 Z" fill="#39413C"/>'''
def front(mono=False):
    a,l,d=(('#fff',)*3 if mono else (AMBER,LIGHT,DEEP))
    ridge='M216 92 L252 146 L272 138 L372 330 L400 372 V480 H32 V372 L60 330 L146 176 L164 184 Z'
    shade='M216 92 L252 146 L272 138 L372 330 L400 372 V480 H216 L238 330 L222 262 L240 200 Z'
    glint='M216 92 L164 184 L146 176 L128 208 L158 214 L186 180 L198 192 Z'
    lower='<g transform="translate(216 432) scale(.93 .90) translate(-216 -432)">'
    if mono:
        return lower+f'<mask id="m"><rect width="432" height="432" fill="#fff"/><path d="{chevrons()}" fill="#000"/></mask><path d="{ridge}" fill="#fff" mask="url(#m)"/></g>'
    return lower+f'<path d="{ridge}" fill="{a}"/><path d="{shade}" fill="{d}"/><path d="{glint}" fill="{l}"/><path d="{chevrons()}" fill="{INK}"/></g>'
def svg(body,box='0 0 432 432',size=432): return f'<svg xmlns="http://www.w3.org/2000/svg" width="{size}" height="{size}" viewBox="{box}">{body}</svg>'
def save(name, picture, size):
    folder = pathlib.Path(__file__).resolve().parent.parent / 'Assets/Offroad/Art/Icon'
    subprocess.run(['rsvg-convert', '-w', str(size), '-o', str(folder / f'Icon-{name}.png')], input=picture.encode(), check=True)


def cut(shape):
    return svg(f'<clipPath id="c">{shape}</clipPath><g clip-path="url(#c)">{back()}{front()}</g>', '72 72 288 288', 512)


save('background', svg(back()), 432)
save('foreground', svg(front()), 432)
save('monochrome', svg(front(True)), 432)
save('round', cut('<circle cx="216" cy="216" r="140"/>'), 512)
save('square', cut('<rect x="80" y="80" width="272" height="272" rx="60"/>'), 512)
