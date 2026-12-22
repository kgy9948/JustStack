# 보이지 않는 데스크톱에서 프로그램 실행 (사용자 화면 · 포커스를 건드리지 않음):  python tests/hidden.py <초> <명령 …> [-- <명령 …>]
import ctypes as C, sys, subprocess, time
from ctypes import wintypes as W
u, k = C.WinDLL('user32', use_last_error=True), C.WinDLL('kernel32', use_last_error=True)
class SI(C.Structure): _fields_ = [('cb', W.DWORD), ('r', W.LPWSTR), ('desk', W.LPWSTR), ('title', W.LPWSTR)] + [(n, W.DWORD) for n in 'x y xs ys xc yc fill flags'.split()] + [('show', W.WORD), ('cb2', W.WORD), ('r2', C.c_void_p), ('i', W.HANDLE), ('o', W.HANDLE), ('e', W.HANDLE)]
class PI(C.Structure): _fields_ = [('p', W.HANDLE), ('t', W.HANDLE), ('pid', W.DWORD), ('tid', W.DWORD)]
u.CreateDesktopW.restype = W.HANDLE; name = f'StackNowTest{k.GetCurrentProcessId()}'; h = u.CreateDesktopW(name, None, None, 0, 0x10000000, None); assert h, C.get_last_error()
sec = float(sys.argv[1]); cmds = [[]]
for a in sys.argv[2:]: cmds.append([]) if a == '--' else cmds[-1].append(a)
ps = []
for c in cmds:
    si = SI(cb=C.sizeof(SI), desk='winsta0\\' + name); pi = PI(); ok = k.CreateProcessW(None, C.create_unicode_buffer(subprocess.list2cmdline(c)), None, None, False, 0, None, None, C.byref(si), C.byref(pi)); assert ok, C.get_last_error(); ps.append(pi)
end = time.time() + sec; bad = 0
for p in ps:
    if k.WaitForSingleObject(p.p, max(0, int((end - time.time()) * 1000))): k.TerminateProcess(p.p, 9); bad += 1
print('끝', len(ps), '시간 초과', bad); u.CloseDesktop(h)
