# confronta i risultati .NET 8 e .NET 10. esce con errore se la 10 fa peggio o diverso, o se manca qualcosa
import json, sys, os, glob, re
A, B = sys.argv[1], sys.argv[2]
def norm(n, r):
    r = re.sub(r'clip-[\dN-]+\.png', 'clip.png', re.sub(r'(oggi|domani) alle \d\d:\d\d', 'ORA', r))
    if n == 'voce': r = re.sub(r'sentito=\[[^\]]*close the door\]', 'sentito=[...close the door]', r)
    return r
from PIL import Image, ImageChops, ImageStat
def esc(s): return s.replace('%','%25').replace('\r','').replace('\n','%0A')
def note(kind, title, text):
    for i in range(0, max(len(text),1), 3500): print(f"::{kind} title={title} {A}-{B} {i//3500+1}::{esc(text[i:i+3500])}")
def load(p):
    try: return {r['name']: r for r in json.load(open(p, encoding='utf-8-sig'))}
    except Exception as e: return {'FILE': dict(name='FILE', ok=False, result=f'{p}: {e}', swallowed=[], ms=0)}
bad = []; same = []
for mode in (sys.argv[3].split(',') if len(sys.argv) > 3 else ('all', 'read')):
    a, b = load(f'{A}/{mode}.json'), load(f'{B}/{mode}.json')
    for n in dict.fromkeys(list(a) + list(b)):
        x, y = a.get(n), b.get(n)
        if n == 'ambiente': same.append(f"{n}: {x and x['result']} / {y and y['result']}"); continue
        if x and y and x['ok'] and y['ok'] and norm(n, x['result']) == norm(n, y['result']): same.append(f"{n}: {y['result'][:200]}" + (f" [nascosti {y['swallowed']}]" if y['swallowed'] != x['swallowed'] else ''))
        else: bad.append(f"{n}\n  8: {x and (x['ok'], x['result'][:500], x['swallowed'][:4])}\n  10: {y and (y['ok'], y['result'][:500], y['swallowed'][:4])}")
img = []
for f in sorted(glob.glob(A + '/shots/*.png')):
    g = f.replace(A, B, 1)
    if not os.path.exists(g): img.append(os.path.basename(f) + ' MANCA'); continue
    p, q = Image.open(f).convert('RGB'), Image.open(g).convert('RGB')
    if p.size != q.size: img.append(f'{os.path.basename(f)} {p.size}->{q.size}'); continue
    d = ImageChops.difference(p, q); m = sum(ImageStat.Stat(d).mean) / 3
    big = sum(c for i, c in enumerate(d.convert('L').histogram()) if i > 40) / (p.size[0] * p.size[1]) * 100
    img.append(f'{os.path.basename(f)} media {m:.2f} pixel diversi {big:.2f}%')
note('notice', 'uguali', '\n'.join(same)); note('notice', 'immagini', '\n'.join(img))
for v in (A[1:], B[1:]):
    for k in ('bloccate.txt',):
        if os.path.exists(f'r{v}/{k}'): note('warning', f'{k} {v}', open(f'r{v}/{k}', encoding='utf8').read()[:3000])
    if os.path.exists(f'r{v}/crash.txt'): note('warning', f'errori {v}', open(f'r{v}/crash.txt', encoding='utf8').read()[:3000])
if bad: note('error', 'diversi', '\n'.join(bad)); sys.exit(1)
