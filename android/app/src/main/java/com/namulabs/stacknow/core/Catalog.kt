// 상점 물건 · 도전과제 표(PC 판과 같은 src/shop.tsv)와 코인 계산. PC 판 src/Core/Catalog.cs 와 같음
package com.namulabs.stacknow.core

import kotlin.math.min

class Item(val id: String, val kind: String, val price: Int, val name: String, val desc: String, private val p: Map<String, String>) {
    /** 도전과제로만 열리는 물건이면 그 도전과제 */
    val need get() = p["need"]; val level get() = num("level", 0.0).toInt()
    fun str(k: String) = p[k]; fun num(k: String, d: Double) = p[k]?.toDouble() ?: d; fun nums(k: String, d: DoubleArray) = p[k]?.split(',')?.map { it.toDouble() }?.toDoubleArray() ?: d; fun ints(k: String, d: IntArray) = p[k]?.split(',')?.map { it.toInt() }?.toIntArray() ?: d
    fun hex(k: String) = p[k]?.split(',')?.map { it.toInt(16) or (0xFF shl 24) }?.toIntArray(); fun mask(k: String, d: Int) = p[k]?.split(',')?.fold(0) { m, x -> m or (1 shl x.toInt()) } ?: d
}
class Ach(val id: String, val stat: String, val goal: Double, val reward: Int, val name: String, val desc: String, val group: String = "")

/** 어울리는 물건 묶음: 가지지 않은 것의 값을 더해 4분의 1 깎음 (5 코인 단위) */
class ItemSet(val id: String, val name: String, val desc: String, private val ids: List<String>) { val items get() = ids.mapNotNull { Catalog.get(it) }; fun price(owned: (Item) -> Boolean) = items.filter { !owned(it) }.sumOf { it.price } * 3 / 20 * 5 }

object Catalog {
    const val START = 300; const val PUZZLE = 15; const val LESSON = 10; val kinds = listOf("block", "theme", "back", "frame", "bgm", "sfx", "ghost", "fx", "drop", "num", "pad", "title"); val items = ArrayList<Item>(); val achs = ArrayList<Ach>(); val sets = ArrayList<ItemSet>()
    /** 화면 모습을 정하는 종류 (Skin 이 하나로 합침) */
    val look = listOf("theme", "block", "ghost", "fx", "frame", "drop", "num", "pad", "back")
    fun load(t: String) {
        items.clear(); achs.clear(); sets.clear()
        for (l in t.lineSequence()) { if (l.isEmpty() || l[0] == '#') continue; val f = l.split('\t'); if (f[0] == "ach") achs.add(Ach(f[1], f[2], f[3].toDouble(), f[4].toInt(), f[5], f[6], f[7])) else if (f[0] == "set") sets.add(ItemSet(f[1], f[2], f[3], f[4].split(','))) else items.add(Item(f[1], f[2], f[3].toInt(), f[4], f[5], (f.getOrNull(6) ?: "").split(';').filter { '=' in it }.associate { it.substringBefore('=') to it.substringAfter('=') })) }
    }
    fun get(id: String?) = items.firstOrNull { it.id == id }; fun ach(id: String?) = achs.firstOrNull { it.id == id }; fun of(kind: String) = items.filter { it.kind == kind }; fun gift(a: Ach) = items.firstOrNull { it.need == a.id }
    // 레벨: 통계에서 바로 계산해서 예전 기록도 그대로 쳐 줌 (PC 판과 같은 식)
    fun xp(s: (String) -> Double) = s("plays") * 20 + s("lines") * 5 + s("melted") + s("echoes") * 10 + s("wins") * 30 + s("uwins") * 50 + s("puzzle") * 40 + s("lesson") * 30
    fun xpAt(l: Int) = (l - 1) * 150.0 + (l - 1) * (l - 2) / 2.0 * 60; fun levelOf(xp: Double): Int { var l = 1; while (l < 999 && xpAt(l + 1) <= xp) l++; return l }; fun levelCoins(l: Int) = if (l % 5 == 0) 150 else 40
    /** 지운 줄 + 녹인 칸 12개마다 1 + 울림 2 + 말끔히 15 + 이기면 20 (최대 400) */
    fun coins(g: Game, win: Boolean) = min(400, g.halfLines / 2 + g.dissolved / 12 + g.echoes * 2 + g.cleans * 15 + (if (win) 20 else 0))
}
