# 영어 문구가 없는 한국어 글 찾기 (PC):  python -X utf8 tools/missing_en.py
import re, glob, os
R = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); keys = set()
for f in ('src/i18n_en.tsv', 'src/Kit/kit.i18n_en.tsv'): keys |= {l.split('\t')[0] for l in open(R + '/' + f, encoding='utf-8-sig').read().split('\n') if '\t' in l}
out = {}
for f in glob.glob(R + '/src/*.cs') + glob.glob(R + '/src/Core/*.cs'):
    if os.path.basename(f) in ('Program.cs', 'Audio.cs', 'Spec.cs', 'BootScene.cs'): continue
    for l in open(f, encoding='utf-8-sig'):
        l = re.sub(r'//.*', '', l) if 'http' not in l else l
        for m in re.finditer(r'"((?:[^"\\]|\\.)*[가-힣](?:[^"\\]|\\.)*)"', l):
            if m.group(1) not in keys and 'Kit.Log' not in l[:m.start()][-60:]: out[m.group(1)] = os.path.basename(f)
for k, v in out.items(): print(v, '|', k)
