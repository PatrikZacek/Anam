"""Windows job accounting and PID/birth-time validation, using only Python's stdlib."""
import ctypes as c
from ctypes import wintypes as w
import _winapi
import msvcrt
import os
import shutil
import subprocess


kernel = c.WinDLL("kernel32", use_last_error=True)
psapi = c.WinDLL("psapi", use_last_error=True)
size = c.c_size_t
i64 = c.c_int64


def api(dll, name, result, *arguments):
    function = getattr(dll, name)
    function.argtypes = arguments
    function.restype = result
    return function


def checked(value):
    if not value:
        raise c.WinError(c.get_last_error())
    return value


create_job = api(kernel, "CreateJobObjectW", w.HANDLE, w.LPVOID, w.LPCWSTR)
set_info = api(kernel, "SetInformationJobObject", w.BOOL, w.HANDLE, c.c_int, w.LPVOID, w.DWORD)
query_info = api(kernel, "QueryInformationJobObject", w.BOOL, w.HANDLE, c.c_int, w.LPVOID, w.DWORD, w.LPVOID)
assign = api(kernel, "AssignProcessToJobObject", w.BOOL, w.HANDLE, w.HANDLE)
contains = api(kernel, "IsProcessInJob", w.BOOL, w.HANDLE, w.HANDLE, c.POINTER(w.BOOL))
terminate_job = api(kernel, "TerminateJobObject", w.BOOL, w.HANDLE, w.UINT)
resume_thread = api(kernel, "ResumeThread", w.DWORD, w.HANDLE)
open_process = api(kernel, "OpenProcess", w.HANDLE, w.DWORD, w.BOOL, w.DWORD)
close = api(kernel, "CloseHandle", w.BOOL, w.HANDLE)
times = api(kernel, "GetProcessTimes", w.BOOL, w.HANDLE, w.LPVOID, w.LPVOID, w.LPVOID, w.LPVOID)
memory = api(psapi, "GetProcessMemoryInfo", w.BOOL, w.HANDLE, w.LPVOID, w.DWORD)
affinity = api(kernel, "GetProcessAffinityMask", w.BOOL, w.HANDLE, c.POINTER(size), c.POINTER(size))


class Limits(c.Structure):
    _fields_ = [("per_process_user_time", i64), ("job_user_time", i64), ("flags", w.DWORD),
                ("min_ws", size), ("max_ws", size), ("active_process_limit", w.DWORD),
                ("affinity", size), ("priority", w.DWORD), ("scheduling", w.DWORD)]


class ExtendedLimits(c.Structure):
    _fields_ = [("basic", Limits), ("io", c.c_uint64 * 6), ("process_memory", size),
                ("job_memory", size), ("peak_process_memory", size), ("peak_job_memory", size)]


class JobAccounting(c.Structure):
    _fields_ = [("user", i64), ("kernel", i64), ("period_user", i64), ("period_kernel", i64),
                ("faults", w.DWORD), ("total", w.DWORD), ("active", w.DWORD),
                ("terminated_by_limits", w.DWORD)]


class ProcessMemory(c.Structure):
    _fields_ = [("cb", w.DWORD), ("faults", w.DWORD), ("peak", size), ("current", size),
                ("remaining", size * 6)]


def snapshot(handle):
    birth, death, system, user = (c.c_uint64() for _ in range(4))
    checked(times(handle, c.byref(birth), c.byref(death), c.byref(system), c.byref(user)))
    mem = ProcessMemory()
    mem.cb = c.sizeof(mem)
    checked(memory(handle, c.byref(mem), mem.cb))
    return birth.value, mem.current, mem.peak


class Job:
    def __init__(self):
        self.handle = checked(create_job(None, None))
        self.process = None
        self.pid = None
        self.birth = None
        try:
            allowed, system = size(), size()
            checked(affinity(_winapi.GetCurrentProcess(), c.byref(allowed), c.byref(system)))
            limits = ExtendedLimits()
            # KILL_ON_JOB_CLOSE, AFFINITY, ACTIVE_PROCESS. No breakaway flags.
            limits.basic.flags = 0x2000 | 0x10 | 0x8
            limits.basic.affinity = allowed.value & -allowed.value
            limits.basic.active_process_limit = 128
            checked(set_info(self.handle, 9, c.byref(limits), c.sizeof(limits)))
        except BaseException:
            self.dispose()
            raise

    def launch(self, args, stdin, stdout, stderr):
        exe = shutil.which(args[0])
        if not exe:
            raise FileNotFoundError(args[0])
        handles = [msvcrt.get_osfhandle(f.fileno()) for f in (stdin, stdout, stderr)]
        info = subprocess.STARTUPINFO()
        info.dwFlags = subprocess.STARTF_USESTDHANDLES
        info.hStdInput, info.hStdOutput, info.hStdError = handles
        info.lpAttributeList = {"handle_list": handles}
        for handle in handles:
            os.set_handle_inheritable(handle, True)
        try:
            self.process, thread, self.pid, _ = _winapi.CreateProcess(
                exe, subprocess.list2cmdline([exe, *args[1:]]), None, None, True,
                subprocess.CREATE_NO_WINDOW | 0x4, None, None, info)
        finally:
            for handle in handles:
                os.set_handle_inheritable(handle, False)
        try:
            checked(assign(self.handle, self.process))
            self.birth, _, _ = snapshot(self.process)
            if resume_thread(thread) == 0xffffffff:
                raise c.WinError(c.get_last_error())
        except BaseException:
            _winapi.TerminateProcess(self.process, 1)
            raise
        finally:
            _winapi.CloseHandle(thread)

    def accounting(self):
        account = JobAccounting()
        checked(query_info(self.handle, 1, c.byref(account), c.sizeof(account), None))
        return account

    def pids(self):
        class ProcessList(c.Structure):
            _fields_ = [("assigned", w.DWORD), ("count", w.DWORD), ("ids", size * 128)]
        rows = ProcessList()
        checked(query_info(self.handle, 3, c.byref(rows), c.sizeof(rows), None))
        if rows.assigned > 128 or rows.count != rows.assigned:
            raise RuntimeError("Incomplete job membership list")
        return rows.ids[:rows.count]

    def sample_generation(self, pid):
        # An open handle pins one generation. Kernel membership is stronger than
        # inference from a stale parent PID, and stays valid for orphan descendants.
        handle = open_process(0x100000 | 0x0400 | 0x0010, False, pid)
        if not handle:
            error = c.get_last_error()
            if error == 87 or (error == 5 and pid not in self.pids()):
                return None
            raise c.WinError(error)
        try:
            member = w.BOOL()
            checked(contains(handle, self.handle, c.byref(member)))
            if not member:
                return None
            try:
                birth, current, peak = snapshot(handle)
            except OSError:
                if _winapi.WaitForSingleObject(handle, 0) == 0:
                    return None
                raise
            if pid == self.pid and birth != self.birth:
                # Same numeric PID may legitimately be allocated to a *descendant*
                # only after the root's retained process handle is closed.
                raise RuntimeError("Worker generation changed")
            return birth, current, peak
        finally:
            close(handle)

    def kill(self):
        checked(terminate_job(self.handle, 1))

    def dispose(self):
        if self.handle:
            close(self.handle)
            self.handle = None
        if self.process:
            _winapi.CloseHandle(self.process)
            self.process = None
