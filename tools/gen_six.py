# 여섯 칸 조각 60가지(뒤집은 모양은 따로)를 만들어 두 엔진의 규격 파일에 넣음:  python -X utf8 tools/gen_six.py
import re, os
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
norm = lambda c: tuple(sorted((x - min(a for a, _ in c), y - min(b for _, b in c)) for x, y in c))
rot = lambda c: norm([(-y, x) for x, y in c])
def one(c):
    r = [norm(c)]
    for _ in range(3): r.append(rot(r[-1]))
    return min(r, key=lambda s: (max(y for _, y in s), s))      # 가장 납작하게 누운 방향
s = {((0, 0),)}
for _ in range(5): s = {one(list(c) + [(x + dx, y + dy)]) for c in s for x, y in c for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)) if (x + dx, y + dy) not in c}
s = sorted(s, key=lambda c: (max(y for _, y in c), c)); assert len(s) == 60
art = []
for c in s:
    w, h = max(x for x, _ in c) + 1, max(y for _, y in c) + 1; n = max(w, h); t = (n - h) // 2; l = (n - w) // 2
    art.append('/'.join(''.join('#' if (x - l, y - t) in c else '.' for x in range(n)) for y in range(n)))
q = lambda ind: ',\n'.join(ind + ', '.join(f'"{a}"' for a in art[i:i + 4]) for i in range(0, 60, 4)) + ',\n'
for f, ind in (('src/Core/Spec.cs', ' ' * 12), ('android/app/src/main/java/com/namulabs/stacknow/core/Spec.kt', ' ' * 8)):
    p = R + '/' + f; t = open(p, encoding='utf-8', newline='').read(); nl = '\r\n' if '\r\n' in t else '\n'; t = t.replace('\r\n', '\n')
    a, b = ind + '// <six>\n', ind + '// </six>\n'
    if a not in t: i = t.index('"##./.#./.##", ".##/.#./##.",\n') + len('"##./.#./.##", ".##/.#./##.",\n'); t = t[:i] + a + b + t[i:]
    i = t.index(a) + len(a); j = t.index(b); t = t[:i] + q(ind) + t[j:]; open(p, 'w', encoding='utf-8', newline='').write(t.replace('\n', nl))
print('ok', len(art))
