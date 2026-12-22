# 보이지 않는 데스크톱에서 게임을 자동 조작해 봄 (사용자 화면 · 포커스 · 소리를 건드리지 않음)
#   python tests/hidden.py <exe> <결과 폴더> [초]      → exe --drive <결과 폴더> 를 돌리고 log.txt 를 보여 줌
#   python tests/hidden.py <exe> --open <png> [초]     → 그냥 켜서 몇 초 뒤 창을 찍고 닫음 (포터블 확인용, --mute)
import ctypes as C, sys, os, time
from ctypes import wintypes as W
u=C.windll.user32; k=C.windll.kernel32; g=C.windll.gdi32; u.SetProcessDpiAwarenessContext(C.c_void_p(-4))
u.CreateDesktopW.restype=C.c_void_p; u.CreateDesktopW.argtypes=[W.LPCWSTR,C.c_void_p,C.c_void_p,W.DWORD,W.DWORD,C.c_void_p]; u.SetThreadDesktop.argtypes=[C.c_void_p]
name='nowgame%d'%os.getpid(); D=u.CreateDesktopW(name,None,None,0,0x10000000,None); assert D and u.SetThreadDesktop(D)
class SI(C.Structure): _fields_=[('cb',W.DWORD),('a',W.LPWSTR),('desk',W.LPWSTR),('t',W.LPWSTR),('n',W.DWORD*7),('fl',W.DWORD),('sw',W.WORD),('c2',W.WORD),('r2',C.c_void_p),('h',C.c_void_p*3)]
class PI(C.Structure): _fields_=[('hp',W.HANDLE),('ht',W.HANDLE),('pid',W.DWORD),('tid',W.DWORD)]
exe=os.path.abspath(sys.argv[1]); op=sys.argv[2]=='--open'; out=os.path.abspath(sys.argv[3] if op else sys.argv[2]); sec=float(sys.argv[4 if op else 3]) if len(sys.argv)>(4 if op else 3) else (7 if op else 110)
si=SI(); si.cb=C.sizeof(SI); si.desk=name; pi=PI(); cmd=C.create_unicode_buffer(f'"{exe}" --mute' if op else f'"{exe}" --drive "{out}"')
assert k.CreateProcessW(exe,cmd,None,None,False,0,None,os.path.dirname(exe),C.byref(si),C.byref(pi)); P=C.WINFUNCTYPE(W.BOOL,W.HWND,W.LPARAM)
if op:
    from PIL import Image
    time.sleep(sec); wins=[]
    def f(h,_):
        d=W.DWORD(); u.GetWindowThreadProcessId(h,C.byref(d))
        if d.value==pi.pid and u.IsWindowVisible(h): wins.append(h)
        return True
    u.EnumWindows(P(f),0); print('창',len(wins))
    for i,h in enumerate(wins):
        r=W.RECT(); u.GetWindowRect(h,C.byref(r)); w,hh=r.right-r.left,r.bottom-r.top
        if w<200: continue
        b=C.create_unicode_buffer(200); u.GetWindowTextW(h,b,200); print(b.value,w,hh); dc=u.GetDC(0); m=g.CreateCompatibleDC(dc); bm=g.CreateCompatibleBitmap(dc,w,hh); g.SelectObject(m,bm); u.PrintWindow(h,m,2)
        class BI(C.Structure): _fields_=[('s',W.DWORD),('w',W.LONG),('h',W.LONG),('p',W.WORD),('b',W.WORD),('c',W.DWORD),('z',W.DWORD*5)]
        bi=BI(40,w,-hh,1,32); buf=C.create_string_buffer(w*hh*4); g.GetDIBits(m,bm,0,hh,buf,C.byref(bi),0); Image.frombuffer('RGB',(w,hh),buf,'raw','BGRX',0,1).save(out if i==0 else out[:-4]+str(i)+'.png'); u.PostMessageW(h,0x10,0,0)
    r=k.WaitForSingleObject(pi.hp,8000)
else: r=k.WaitForSingleObject(pi.hp,int(sec*1000))
c=W.DWORD(); k.GetExitCodeProcess(pi.hp,C.byref(c)); print('끝' if r==0 else '시간 초과', c.value)
if r: k.TerminateProcess(pi.hp,1)
if not op and os.path.exists(out+'/log.txt'): print(open(out+'/log.txt',encoding='utf8').read())
