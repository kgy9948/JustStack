// 대전 상대 찾기: 방 만들기 · 같은 네트워크의 방 · 주소로 들어가기 (PC 판과 같은 방식)
package com.namulabs.stacknow

import android.content.Context
import android.net.wifi.WifiManager
import com.namulabs.stacknow.core.*
import java.net.InetAddress
import java.net.InetSocketAddress
import kotlin.concurrent.thread
import kotlin.math.max

class LobbyScreen(a: App, private val c: Config, private val from: () -> Screen) : Screen(a) {
    @Volatile private var host: NetHost? = null; private var find: NetFinder? = null; private var msg: String? = null; @Volatile private var joined: NetLink? = null; @Volatile private var fail: String? = null; private var busy = false; private var match: NetMatch? = null; private var t = 0f; private var ips: List<String> = emptyList()
    // 폰은 화면이 켜져 있어도 방송 신호를 걸러 내므로 방을 찾는 동안만 받게 함
    private val lock = runCatching { (a.act.applicationContext.getSystemService(Context.WIFI_SERVICE) as WifiManager).createMulticastLock("JustStack").apply { setReferenceCounted(false); acquire() } }.getOrNull()
    init { find = runCatching { NetFinder() }.onFailure { msg = it.message }.getOrNull() }
    override val animating get() = true
    override fun leave() { val f = find; find = null; val h = host; host = null; thread { f?.close(); h?.close() }; if (match == null) joined?.close(); runCatching { lock?.release() } }
    override fun back(): Boolean { if (host != null) stop() else a.go(from()); return true }
    private fun stop() { host?.let { it.link?.close(); thread { it.close() } }; host = null }
    private fun my() = Opt.speeds(Config(previews = Opt.previews))
    private fun join(addr: String) {
        if (busy) return; busy = true; msg = "들어가는 중…"; fail = null; val me = Opt.nick
        thread { try { val s = addr.trim(); val i = s.lastIndexOf(':'); val port = if (i > 0) s.substring(i + 1).toIntOrNull() ?: 0 else NetLink.PORT; if (s.isEmpty() || port !in 1..65535) throw IllegalArgumentException("주소를 다시 확인해 주세요"); joined = NetLink.join(InetSocketAddress(InetAddress.getByName(if (i > 0) s.substring(0, i) else s), port), me) } catch (e: Exception) { fail = if (e is java.net.SocketTimeoutException) "상대가 응답하지 않습니다" else if (e is java.net.SocketException || e is java.net.UnknownHostException) "방을 찾지 못했습니다. 상대가 방을 열어 두었는지, 주소가 맞는지 확인해 주세요" else if (e is IllegalArgumentException) e.message else e.message ?: e.toString() } }
    }
    private fun start(m: NetMatch) { match = m; a.go(PlayScreen(a, m, from)) }
    override fun draw(dt: Float) {
        t += dt; host?.link?.let { l -> val m = NetMatch(l); m.open(c.copy(foe = 0, touch = false, seed = System.nanoTime() xor (System.currentTimeMillis() shl 20)), my()); start(m); return }
        fail?.let { msg = it; fail = null; busy = false }; joined?.let { l -> val m = match ?: NetMatch(l).also { match = it; msg = "시작을 기다리는 중…" }; if (m.pump(my())) { start(m); return }; l.flush(); if (m.lost) { msg = m.why; l.close(); joined = null; match = null; busy = false } }
        title("상대 찾기", Menu.famName(c.set) + " · " + T("대전")); val x = x0; val w = cw; var y = top; val h = host
        if (h == null) { if (u.button("host", x, y, w, 56f, T("방 만들기"), 1, 18f) && !busy) { msg = null; host = NetHost(Opt.nick, c.set); ips = NetHost.addresses() }; y += 72 }
        else { g.round(x, y, w, 150f, 16f, k.panel); g.frame(x, y, w, 150f, 16f, k.accent, 2f); g.arc(x + 34, y + 34, 13f, t * 220 % 360, 100f, k.accent, 3.5f); g.fit(T("상대를 기다리는 중…"), x + 60, y + 34, 16f, w - 160, k.text, Al.L, 700); if (u.button("stop", x + w - 86, y + 14, 72f, 38f, T("취소"), 0, 13f)) stop(); g.text(T("내 주소"), x + 18, y + 72, 12f, k.sub); ips.forEachIndexed { i, p -> g.text(p + (if (h.port == NetLink.PORT) "" else ":${h.port}"), x + 18, y + 94 + i * 21, 16f, k.accent, Al.L, 700) }; y += 166 }
        g.text(T("같은 네트워크의 방"), x, y + 8, 15f, k.text, Al.L, 700); y += 26; val rooms = find?.rooms.orEmpty().filter { !(h != null && it.at.port == h.port && it.name == Opt.nick) }.take(5)
        if (rooms.isEmpty()) { g.round(x, y, w, 76f, 12f, alpha(k.panel, .6f)); g.text(T("찾는 중") + ".".repeat(1 + (t * 2).toInt() % 3), g.left + x0 - g.left + w / 2, y + 28, 15f, k.text, Al.C, 600); g.fit(T("상대가 '방 만들기'를 누르면 여기에 나옵니다"), x + w / 2, y + 52, 12f, w - 24, k.sub, Al.C); y += 86 }
        for ((i, r) in rooms.withIndex()) { if (u.card("r$i", x, y, w, 54f) && !busy) join("${r.at.address.hostAddress}:${r.at.port}"); g.fit(r.name, x + 16, y + 19, 15.5f, w * .6f, k.text, Al.L, 700); g.text(Menu.famName(r.set) + "  ·  " + r.at.address.hostAddress, x + 16, y + 38, 12f, k.sub); g.text(T("들어가기 ›"), x + w - 16, y + 27, 14f, k.accent, Al.R, 700); y += 62 }
        y += 10; val hw = (w - 8) / 2; if (u.button("addr", x, y, hw, 46f, T("주소로 들어가기"), 0, 14f) && !busy) a.ask(T("주소로 들어가기"), Opt.sp.getString("net.last", "")!!, 60) { if (it.isNotEmpty()) { Opt.sp.edit().putString("net.last", it).apply(); join(it) } }
        if (u.button("nick", x + hw + 8, y, hw, 46f, T("내 이름") + ": " + Opt.nick, 0, 14f)) a.ask(T("내 이름"), Opt.nick, 16) { if (it.isNotEmpty()) { Opt.nick = it; Opt.save() } }; y += 58
        msg?.let { y += g.para(T(it), x, y, w, 14f, if (busy) k.accent else k.bad, 600) + 8 }; g.para(T("다른 집 · 다른 네트워크에 있는 사람과는 Tailscale 같은 VPN 으로 묶거나, 방을 만드는 쪽 공유기에서 TCP 47824 를 열어야 합니다. JustStack 은 중계 서버를 두지 않습니다."), x, y, w, 12f, k.sub)
    }
}
