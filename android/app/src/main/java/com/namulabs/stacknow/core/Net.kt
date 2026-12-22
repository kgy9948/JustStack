// 사람끼리 대전 (src/Core/Net.cs 와 같은 형식). 자기 판은 기다림 없이 돌리고 누른 것만 보내면, 받는 쪽이 상대 판을 똑같이 되살린다
package com.namulabs.stacknow.core

import java.io.DataInputStream
import java.io.IOException
import java.net.*
import java.nio.ByteBuffer
import java.nio.ByteOrder
import java.util.concurrent.ConcurrentLinkedQueue
import java.util.concurrent.LinkedBlockingQueue
import kotlin.concurrent.thread
import kotlin.math.max
import kotlin.math.min

class NetRoom(val name: String, val at: InetSocketAddress, val set: SetKind, var seen: Long)
private fun clean(s: String) = s.filter { !it.isISOControl() }.take(24)

class NetLink private constructor(private val c: Socket, val host: Boolean, me: String) {
    class Msg(val t: Int) { var a = 0; var code = 0; var arg = 0; var l = 0L; var cfg: Config? = null; var d = 0; var v = 0; var s = 0 }
    companion object {
        const val PORT = 47824; const val FIND = 47825; const val INPUT = 1; const val TICK = 2; const val START = 3; const val READY = 4; const val BYE = 5; const val SPEED = 6; const val PING = 7; const val PONG = 8; const val HASH = 9
        fun join(at: InetSocketAddress, me: String, ms: Int = 5000): NetLink { val s = Socket(); try { s.connect(at, ms); return NetLink(s, false, me) } catch (e: Exception) { runCatching { s.close() }; throw e } }
        internal fun accept(s: Socket, me: String) = NetLink(s, true, me)
        fun now() = System.nanoTime() / 1_000_000
    }
    private val ins = DataInputStream(c.getInputStream().buffered()); private val outs = c.getOutputStream(); private val q = LinkedBlockingQueue<ByteArray>(); private val inq = ConcurrentLinkedQueue<Msg>(); @Volatile private var dead = false; private val buf = ByteBuffer.allocate(1 shl 16).order(ByteOrder.LITTLE_ENDIAN); @Volatile private var last = now()
    var peer = ""; private set; @Volatile var error: String? = null; val alive get() = !dead; val silence get() = (now() - last).toInt()
    init {
        c.tcpNoDelay = true; c.soTimeout = 5000; val n = me.take(24).toByteArray(); outs.write("SNV2".toByteArray() + byteArrayOf(n.size.toByte()) + n); outs.flush(); if (String(rd(4)) != "SNV2") throw IOException("StackNow 가 아니거나 판이 다릅니다"); peer = clean(String(rd(ins.readUnsignedByte()))); c.soTimeout = 0
        thread(isDaemon = true, name = "net-in") { read() }; thread(isDaemon = true, name = "net-out") { try { while (true) { val b = q.take(); if (b.isEmpty()) break; outs.write(b); outs.flush() } } catch (e: Exception) { if (!dead) error = e.message; dead = true } }
    }
    private fun rd(n: Int) = ByteArray(n).also { ins.readFully(it) }; private fun le(n: Int) = ByteBuffer.wrap(rd(n)).order(ByteOrder.LITTLE_ENDIAN)
    private fun read() {
        try {
            while (!dead) {
                val m = Msg(ins.readUnsignedByte())
                when (m.t) {
                    INPUT -> le(7).let { m.a = it.int; m.code = it.get().toInt() and 0xff; m.arg = it.short.toInt() and 0xffff }; TICK, PING, PONG -> m.a = le(4).int; SPEED -> le(12).let { m.d = it.int; m.v = it.int; m.s = it.int }; HASH -> m.l = le(8).long
                    START -> le(12).let { val seed = it.long; val w = it.get().toInt(); val set = it.get().toInt(); val f = it.get().toInt(); val g = it.get().toInt(); if (w != 8 && w != 12 && w != 16) throw IOException("판이 다릅니다"); m.cfg = Config(mode = Mode.Versus, foe = 0, seed = seed, width = w, set = SetKind.entries[set.coerceIn(0, 6)], gravity = Gravity.entries[g.coerceIn(0, 3)], grain = f and 1 != 0, rift = f and 2 != 0, mirror = f and 4 != 0, fade = f and 8 != 0, flow = f and 16 != 0, noHold = f and 32 != 0) }
                    READY, BYE -> {}; else -> throw IOException("알 수 없는 신호")
                }
                last = now(); if (m.t == PING) { put { it.put(PONG.toByte()); it.putInt(m.a) }; flush(); continue }
                if (inq.size > 200000) throw IOException("신호가 너무 많습니다"); inq.add(m); if (m.t == BYE) break
            }
        } catch (e: Exception) { if (!dead) error = e.message }
        dead = true; q.add(ByteArray(0))
    }
    private fun put(f: (ByteBuffer) -> Unit) { synchronized(buf) { if (buf.remaining() < 64) flush(); f(buf) } }
    fun flush() { synchronized(buf) { if (buf.position() == 0) return; val b = ByteArray(buf.position()); buf.flip(); buf.get(b); buf.clear(); if (!dead) q.add(b) } }
    fun poll(): Msg? = inq.poll()
    fun input(k: Key) = put { it.put(1); it.putInt(k.tick); it.put(k.code.toByte()); it.putShort(k.arg.toShort()) }
    fun tick(t: Int) = put { it.put(2); it.putInt(t) }
    fun speed(c: Config) = put { it.put(6); it.putInt(c.das100); it.putInt(c.move100); it.putInt(c.soft100) }
    private fun bit(v: Boolean, k: Int) = if (v) k else 0
    fun start(c: Config) = put { it.put(3); it.putLong(c.seed); it.put(c.width.toByte()); it.put(c.set.ordinal.toByte()); it.put((bit(c.grain, 1) or bit(c.rift, 2) or bit(c.mirror, 4) or bit(c.fade, 8) or bit(c.flow, 16) or bit(c.noHold, 32)).toByte()); it.put(c.gravity.ordinal.toByte()) }
    fun hash(h: Long) = put { it.put(9); it.putLong(h) }
    fun simple(t: Int, a: Int = 0) = put { it.put(t.toByte()); if (t == PING) it.putInt(a) }
    /** 화면 스레드를 막지 않게 뒤에서 닫음 */
    fun close() { if (!dead) { simple(BYE); flush() }; thread(isDaemon = true) { Thread.sleep(60); dead = true; q.add(ByteArray(0)); runCatching { c.close() } } }
}

class NetHost(me: String, set: SetKind, port: Int = NetLink.PORT, local: Boolean = false) {
    private val any: InetAddress? = if (local) InetAddress.getLoopbackAddress() else null; private val l: ServerSocket = try { ServerSocket().apply { reuseAddress = true; bind(InetSocketAddress(any, port), 1) } } catch (e: IOException) { ServerSocket(0, 1, any) }
    private var u: DatagramSocket? = null; @Volatile private var quit = false; @Volatile var link: NetLink? = null; @Volatile var error: String? = null; val port get() = l.localPort
    init {
        thread(isDaemon = true, name = "net-host") { while (!quit && link == null) try { val c = l.accept(); try { link = NetLink.accept(c, me) } catch (e: Exception) { runCatching { c.close() } } } catch (e: IOException) { break } }
        thread(isDaemon = true, name = "net-answer") { try { val s = DatagramSocket(null).apply { reuseAddress = true; bind(InetSocketAddress(any, NetLink.FIND)) }; u = s; val a = "SNA2|${l.localPort}|${set.ordinal}|${me.replace('|', ' ')}".toByteArray(); val b = ByteArray(64); while (!quit) { val p = DatagramPacket(b, b.size); s.receive(p); if (link == null && p.length == 4 && String(b, 0, 4) == "SNQ2") s.send(DatagramPacket(a, a.size, p.socketAddress)) } } catch (e: IOException) { if (!quit) error = e.toString() } }
    }
    fun close() { quit = true; runCatching { l.close() }; u?.close() }
    companion object { fun addresses(): List<String> = runCatching { NetworkInterface.getNetworkInterfaces().toList().filter { it.isUp && !it.isLoopback }.flatMap { it.inetAddresses.toList() }.filterIsInstance<Inet4Address>().filter { !it.isLinkLocalAddress }.map { it.hostAddress ?: "" }.filter { it.isNotEmpty() }.distinct().take(3) }.getOrDefault(emptyList()) }
}

class NetFinder(private val local: Boolean = false) {
    private val u = (if (local) DatagramSocket(0, InetAddress.getLoopbackAddress()) else DatagramSocket(0, InetAddress.getByName("0.0.0.0"))).apply { broadcast = true }; @Volatile private var quit = false; private val r = LinkedHashMap<String, NetRoom>()
    init {
        thread(isDaemon = true, name = "net-ask") { val q = "SNQ2".toByteArray(); while (!quit) { for (a in if (local) listOf(InetAddress.getLoopbackAddress()) else casts()) runCatching { u.send(DatagramPacket(q, 4, a, NetLink.FIND)) }; Thread.sleep(1000) } }
        thread(isDaemon = true, name = "net-hear") { val b = ByteArray(256); while (!quit) try { val p = DatagramPacket(b, b.size); u.receive(p); val f = String(b, 0, p.length).split('|', limit = 4); if (f.size < 4 || f[0] != "SNA2") continue; val port = f[1].toIntOrNull() ?: continue; val set = f[2].toIntOrNull() ?: continue; if (port !in 1..65535) continue; val k = "${p.address.hostAddress}:$port"; synchronized(r) { if (r.size < 50 || k in r) r[k] = NetRoom(clean(f[3]), InetSocketAddress(p.address, port), SetKind.entries[set.coerceIn(0, 6)], NetLink.now()) } } catch (e: IOException) { if (quit) break } }
    }
    private fun casts(): List<InetAddress> = (listOf(InetAddress.getByName("255.255.255.255")) + runCatching { NetworkInterface.getNetworkInterfaces().toList().filter { it.isUp }.flatMap { it.interfaceAddresses }.mapNotNull { it.broadcast } }.getOrDefault(emptyList())).distinct()
    val rooms get() = synchronized(r) { r.values.filter { NetLink.now() - it.seen < 4000 }.distinctBy { it.name + it.at.port }.sortedBy { it.name } }
    fun close() { quit = true; u.close() }
}

class NetMatch(val link: NetLink) {
    var s: Session? = null; private set; var lost = false; private set; var why = ""; var foeReady = false; var same: Boolean? = null; private set; var pingMs = -1; private set
    private val foe = ArrayDeque<Key>(); private var known = 0; private var sent = -1; private var speed: IntArray? = null; private var hashed = false; private var foeHash: Long? = null; private var pingAt = 0L
    fun open(c: Config, my: Config) { link.start(c); begin(c, my); link.flush() }
    private fun begin(c: Config, my: Config) {
        val m = c.copy(das100 = my.das100, move100 = my.move100, soft100 = my.soft100, previews = my.previews); val n = Session(m); n.remote = true; val f = c.copy(fade = false); speed?.let { f.das100 = it[0]; f.move100 = it[1]; f.soft100 = it[2] }
        n.foe = Game(f).also { it.begin() }; foe.clear(); known = 0; sent = -1; hashed = false; foeHash = null; same = null; foeReady = false; n.onInput = { link.input(it) }; s = n; link.speed(m)
    }
    fun pump(my: Config): Boolean {
        var began = false; val now = NetLink.now()
        while (true) { val m = link.poll() ?: break; when (m.t) {
            NetLink.START -> if (!link.host) { speed = null; begin(m.cfg!!, my); began = true }
            NetLink.SPEED -> { val c = { v: Int -> v.coerceIn(0, 60000) }; speed = intArrayOf(c(m.d), c(m.v), c(m.s)); s?.foe?.let { if (it.tick == 0) { it.cfg.das100 = c(m.d); it.cfg.move100 = c(m.v); it.cfg.soft100 = c(m.s) } } }
            NetLink.INPUT -> if (m.a >= 0) { foe.addLast(Key(m.a, m.code, m.arg)); known = max(known, m.a) }; NetLink.TICK -> if (m.a in 0..240 * 3600 * 4) known = max(known, m.a); NetLink.READY -> foeReady = true; NetLink.HASH -> foeHash = m.l; NetLink.PONG -> pingMs = (now.toInt() - m.a); NetLink.BYE -> lose("상대가 나갔습니다") } }
        if (!link.alive || link.silence > 9000) lose("연결이 끊겼습니다"); if (s != null) advance(); if (now - pingAt > 1000) { pingAt = now; link.simple(NetLink.PING, now.toInt()) }; return began
    }
    private fun lose(w: String) { if (lost) return; lost = true; why = w; s?.let { if (it.winner == 0) it.winner = 1 } }
    private fun advance() {
        val s = s!!; val g = s.foe!!; var guard = 0
        while (g.phase < Phase.Over && guard++ < 24000) { while (foe.isNotEmpty() && foe.first().tick <= g.tick) apply(g, foe.removeFirst()); if (g.tick >= known) break; g.step(); if (g.outAttack > 0) { s.garbage(g.outAttack); g.outAttack = 0 } }
        if (s.winner == 0) { val a = s.me.phase >= Phase.Over; val b = g.phase >= Phase.Over; val ta = s.me.tick; val tb = g.tick; if (a && b) s.winner = if (ta > tb) 1 else if (ta < tb) 2 else 3 else if (a && tb > ta) s.winner = 2 else if (b && ta > tb) s.winner = 1 }
        s.me.outAttack = 0; if (s.me.tick != sent) { sent = s.me.tick; link.tick(sent) }; if (s.me.phase >= Phase.Over && !hashed) { hashed = true; link.hash(s.me.hash()) }; foeHash?.let { if (same == null && g.phase >= Phase.Over) same = g.hash() == it }
    }
    private fun apply(g: Game, k: Key) { val c = k.code; when { c == 0x24 -> g.incoming.add(min(40, k.arg)); c == 0x25 -> g.cfg.das100 = k.arg; c == 0x26 -> g.cfg.move100 = k.arg; c == 0x27 -> g.cfg.soft100 = k.arg; c == 0x28 -> g.giveUp(); c == 0x20 -> g.rubStart(k.arg); c == 0x21 -> g.rubTo(k.arg); c == 0x22 -> g.rubEnd(); c == 0x23 -> g.facing = if (k.arg == 0) -1 else 1; (c and 0x7f) < 14 -> if (c and 0x80 != 0) g.press(Act.entries[c and 0x7f]) else g.release(Act.entries[c]) } }
    fun ready() { link.simple(NetLink.READY); link.flush() }
}
