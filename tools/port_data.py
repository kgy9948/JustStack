# 퍼즐 · 배우기 자료를 C# 원본(src/Core)에서 안드로이드용 Kotlin 으로 바꿔 씀:  python -X utf8 tools/port_data.py
import re, os
root = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); out = root + '/android/app/src/main/java/com/namulabs/stacknow/core/Data.kt'
P = open(root + '/src/Core/PuzzleList.cs', encoding='utf-8').read(); L = open(root + '/src/Core/Lessons.cs', encoding='utf-8').read()
low = lambda s: s[0].lower() + s[1:]
def args(body):
    r = []
    for m in re.finditer(r'(\w+) = ("(?:[^"\\]|\\.)*"|g => [^,}]+|[^,}]+)', body):
        k, v = m.group(1), m.group(2).strip()
        if v.startswith('g => '): v = '{ g -> ' + re.sub(r'g\.(\w)', lambda x: 'g.' + x.group(1).lower(), v[5:]).strip() + ' }'
        elif v.startswith('"'): v = v.replace('$', '\\$')
        r.append(low(k) + ' = ' + v)
    return ', '.join(r)
o = ['// tools/port_data.py 가 src/Core 에서 만듦 — 직접 고치지 말 것', 'package com.namulabs.stacknow.core', '',
 '''class Puzzle(val kind: String, val w: Int, val board: String, val pieces: String, val answer: String, val c1: Int = 0, val c2: Int = 0, val c3: Int = 0, val rift: Boolean = false, val set: SetKind = SetKind.Full) {
    fun config(i: Int) = Config(set = set, mode = Mode.Puzzle, index = i, width = w, gravity = Gravity.None, rift = false, grain = kind != "plain", previews = 6)
    fun apply(g: Game) { Setup.apply(g, board, pieces, c1, c2, c3, rift); g.begin() }
    companion object { fun solved(g: Game) = g.phase != Phase.Clearing && g.topRow() < 0 }
}
class Lesson(val title: String, val text: String, val pieces: String, val answer: String, val goalText: String, val goal: (Game) -> Boolean, val board: String = "", val c1: Int = 0, val c2: Int = 0, val c3: Int = 0, val age: Int = 0, val rift: Boolean = false, val grain: Boolean = true) {
    fun config(i: Int) = Config(mode = Mode.Lesson, index = i, gravity = Gravity.None, rift = false, grain = grain, previews = 5)
    fun apply(g: Game) { Setup.apply(g, board, pieces, c1, c2, c3, rift); if (age > 0) g.slots[0] = Slot(Setup.parse("Os"), age); g.begin() }
}
object Setup {
    fun parse(t: String) = Piece(if (t[0] == '#') t.substring(1, t.length - 1).toInt() else "23vIOTSZPQVU".indexOf(t[0]), " wts*o".indexOf(t.last()))
    fun apply(g: Game, board: String, pieces: String, c1: Int, c2: Int, c3: Int, rift: Boolean) { g.fixedQueue = true; g.hasPiece = false; g.queue.clear(); pieces.split(' ').forEach { g.queue.add(parse(it)) }; g.load(board); g.charge[1] = c1; g.charge[2] = c2; g.charge[3] = c3; g.riftOn = rift; g.riftCount = 99 }
}
object Data {
    val puzzles = arrayOf(''']
n = 0
for m in re.finditer(r'new Puzzle \{ (.+?) \}', P): o.append('        Puzzle(' + args(m.group(1)) + '),'); n += 1
o.append('    )\n    val lessons = arrayOf('); k = 0
for m in re.finditer(r'new Lesson \{ (Title.+?) \},', L, re.S): o.append('        Lesson(' + args(m.group(1).replace('\n', ' ')) + '),'); k += 1
o.append('    )\n}\n'); open(out, 'w', encoding='utf-8', newline='\n').write('\n'.join(o)); print(n, '퍼즐', k, '배우기')
