// JustStack 부팅 애니메이션 장면 (NowKit/Boot/gen_boot.py 가 만든 파일. 고치려면 거기서)
package com.namulabs.stacknow

internal object BootScene {
    const val LIGHT = 0xFFDDA662.toInt()
    const val DARK = 0xFF7C4720.toInt()
    const val MS = 980f
    val PARTS = arrayOf(
        "S|M37,49h6a3,3 0 0,1 3,3v5a3,3 0 0,0 3,3h10a3,3 0 0,0 3,-3v-5a3,3 0 0,1 3,-3h6a3,3 0 0,1 3,3v20a3,3 0 0,1 -3,3h-34a3,3 0 0,1 -3,-3v-20a3,3 0 0,1 3,-3z|p 54 78;s 60 300 0 1 b;sy 640 700 1 0.88;sy 700 860 1 1.1364 b",
        "F|M51,32h6a4,4 0 0,1 4,4v6a4,4 0 0,1 -4,4h-6a4,4 0 0,1 -4,-4v-6a4,4 0 0,1 4,-4z|a 320 380 0 1;y 320 640 -30 12 i;y 660 860 0 -12 b;r 320 640 -90 0 io;p 54 39",
        "W|650",
    )
}
