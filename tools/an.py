"""Chạy game thử trên một màn hình nền (desktop) ẩn của Windows: cửa sổ không hiện lên, không giành bàn phím, chuột của người đang xài máy.
Dòng lệnh:  python -X utf8 tools/an.py <giây tối đa> <file.exe> <tham số...>   -> mã thoát của game; quá giờ thì dừng đúng game vừa mở, trả về 124
Từ Python:  from an import chay; rc = chay([exe, '-shot', ...], 90)"""
import ctypes, os, subprocess, sys
from ctypes import wintypes as w

U = ctypes.WinDLL("user32", use_last_error=True)
K = ctypes.WinDLL("kernel32", use_last_error=True)


class SI(ctypes.Structure):
    _fields_ = [("cb", w.DWORD), ("lpReserved", w.LPWSTR), ("lpDesktop", w.LPWSTR), ("lpTitle", w.LPWSTR), ("dwX", w.DWORD), ("dwY", w.DWORD), ("dwXSize", w.DWORD), ("dwYSize", w.DWORD),
                ("dwXCountChars", w.DWORD), ("dwYCountChars", w.DWORD), ("dwFillAttribute", w.DWORD), ("dwFlags", w.DWORD), ("wShowWindow", w.WORD), ("cbReserved2", w.WORD), ("lpReserved2", ctypes.c_void_p),
                ("hStdInput", w.HANDLE), ("hStdOutput", w.HANDLE), ("hStdError", w.HANDLE)]


class PI(ctypes.Structure):
    _fields_ = [("hProcess", w.HANDLE), ("hThread", w.HANDLE), ("dwProcessId", w.DWORD), ("dwThreadId", w.DWORD)]


U.CreateDesktopW.restype = w.HANDLE
U.CreateDesktopW.argtypes = [w.LPCWSTR, w.LPCWSTR, ctypes.c_void_p, w.DWORD, w.DWORD, ctypes.c_void_p]
U.CloseDesktop.argtypes = [w.HANDLE]
K.CreateProcessW.argtypes = [w.LPCWSTR, w.LPWSTR, ctypes.c_void_p, ctypes.c_void_p, w.BOOL, w.DWORD, ctypes.c_void_p, w.LPCWSTR, ctypes.POINTER(SI), ctypes.POINTER(PI)]
K.WaitForSingleObject.argtypes = [w.HANDLE, w.DWORD]
K.WaitForSingleObject.restype = w.DWORD
K.TerminateProcess.argtypes = [w.HANDLE, w.UINT]
K.GetExitCodeProcess.argtypes = [w.HANDLE, ctypes.POINTER(w.DWORD)]
K.CloseHandle.argtypes = [w.HANDLE]
TEN = "ShipperThu"


def chay(args, to=90):
    args = [os.path.normpath(args[0])] + [str(a) for a in args[1:]]
    d = U.CreateDesktopW(TEN, None, None, 0, 0x10000000, None)  # đang có sẵn thì Windows mở lại đúng cái đó
    if not d:
        raise ctypes.WinError(ctypes.get_last_error())
    try:
        si, pi = SI(), PI()
        si.cb = ctypes.sizeof(SI)
        si.lpDesktop = TEN
        cmd = ctypes.create_unicode_buffer(subprocess.list2cmdline(args))
        if not K.CreateProcessW(None, cmd, None, None, False, 0, None, None, ctypes.byref(si), ctypes.byref(pi)):
            raise ctypes.WinError(ctypes.get_last_error())
        try:
            if K.WaitForSingleObject(pi.hProcess, int(to * 1000)) != 0:  # quá giờ
                K.TerminateProcess(pi.hProcess, 124)
                K.WaitForSingleObject(pi.hProcess, 5000)
                return 124
            rc = w.DWORD()
            K.GetExitCodeProcess(pi.hProcess, ctypes.byref(rc))
            return rc.value
        finally:
            K.CloseHandle(pi.hThread)
            K.CloseHandle(pi.hProcess)
    finally:
        U.CloseDesktop(d)


if __name__ == "__main__":
    sys.exit(chay(sys.argv[2:], float(sys.argv[1])))
