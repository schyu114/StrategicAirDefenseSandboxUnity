using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Round55.ProcessControl
{
    [StructLayout(LayoutKind.Sequential)]
    public struct ProcessInformation
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public uint processId;
        public uint threadId;
        public IntPtr hJob;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct StartupInformation
    {
        public int cb;
        public string lpReserved;
        public string lpDesktop;
        public string lpTitle;
        public int dwX;
        public int dwY;
        public int dwXSize;
        public int dwYSize;
        public int dwXCountChars;
        public int dwYCountChars;
        public int dwFillAttribute;
        public int dwFlags;
        public ushort wShowWindow;
        public ushort cbReserved2;
        public IntPtr lpReserved2;
        public IntPtr hStdInput;
        public IntPtr hStdOutput;
        public IntPtr hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeProcessInformation
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public uint processId;
        public uint threadId;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct JobBasicLimitInformation
    {
        public long perProcessUserTimeLimit;
        public long perJobUserTimeLimit;
        public uint limitFlags;
        public UIntPtr minimumWorkingSetSize;
        public UIntPtr maximumWorkingSetSize;
        public uint activeProcessLimit;
        public UIntPtr affinity;
        public uint priorityClass;
        public uint schedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct JobIoCounters
    {
        public ulong readOperationCount;
        public ulong writeOperationCount;
        public ulong otherOperationCount;
        public ulong readTransferCount;
        public ulong writeTransferCount;
        public ulong otherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct JobBasicAccountingInformation
    {
        public long totalUserTime;
        public long totalKernelTime;
        public long thisPeriodTotalUserTime;
        public long thisPeriodTotalKernelTime;
        public uint totalPageFaultCount;
        public uint totalProcesses;
        public uint activeProcesses;
        public uint totalTerminatedProcesses;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct JobExtendedLimitInformation
    {
        public JobBasicLimitInformation basicLimitInformation;
        public JobIoCounters ioInfo;
        public UIntPtr processMemoryLimit;
        public UIntPtr jobMemoryLimit;
        public UIntPtr peakProcessMemoryUsed;
        public UIntPtr peakJobMemoryUsed;
    }

    public static class NativeProcess
    {
        private const uint CreateSuspended = 0x00000004;
        private const uint CreateNoWindow = 0x08000000;
        private const int StartfUseShowWindow = 0x00000001;
        private const int JobObjectExtendedLimitInformation = 9;
        private const int JobObjectBasicAccountingInformation = 1;
        private const int JobObjectBasicProcessIdList = 3;
        private const int ErrorInsufficientBuffer = 122;
        private const int ErrorMoreData = 234;
        private const uint JobObjectLimitAffinity = 0x00000010;
        private const uint JobObjectLimitKillOnJobClose = 0x00002000;

        [DllImport("kernel32.dll", EntryPoint = "CreateJobObjectW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateJobObject(IntPtr jobAttributes, string name);

        [DllImport("kernel32.dll", EntryPoint = "SetInformationJobObject", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetInformationJobObject(IntPtr job, int informationClass,
            ref JobExtendedLimitInformation information, uint informationLength);

        [DllImport("kernel32.dll", EntryPoint = "QueryInformationJobObject", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryJobAccountingInformation(IntPtr job, int informationClass,
            ref JobBasicAccountingInformation information, uint informationLength, out uint returnLength);

        [DllImport("kernel32.dll", EntryPoint = "QueryInformationJobObject", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryJobProcessIdList(IntPtr job, int informationClass,
            IntPtr information, uint informationLength, out uint returnLength);

        [DllImport("kernel32.dll", EntryPoint = "AssignProcessToJobObject", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

        [DllImport("kernel32.dll", EntryPoint = "CreateProcessW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CreateProcess(string applicationName, StringBuilder commandLine,
            IntPtr processAttributes, IntPtr threadAttributes, bool inheritHandles, uint creationFlags,
            IntPtr environment, string currentDirectory, ref StartupInformation startupInformation,
            out NativeProcessInformation processInformation);

        [DllImport("kernel32.dll", EntryPoint = "SetProcessAffinityMask", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetProcessAffinityMask(IntPtr process, UIntPtr processAffinityMask);

        [DllImport("kernel32.dll", EntryPoint = "GetProcessAffinityMask", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetProcessAffinityMask(IntPtr process, out UIntPtr processAffinityMask,
            out UIntPtr systemAffinityMask);

        [DllImport("kernel32.dll", EntryPoint = "ResumeThread", SetLastError = true)]
        private static extern uint ResumeThread(IntPtr thread);

        [DllImport("kernel32.dll", EntryPoint = "WaitForSingleObject", SetLastError = true)]
        public static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

        [DllImport("kernel32.dll", EntryPoint = "GetExitCodeProcess", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetExitCodeProcess(IntPtr process, out uint exitCode);

        [DllImport("kernel32.dll", EntryPoint = "TerminateProcess", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool TerminateProcess(IntPtr process, uint exitCode);

        [DllImport("kernel32.dll", EntryPoint = "TerminateJobObject", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool TerminateJobObject(IntPtr job, uint exitCode);

        [DllImport("kernel32.dll", EntryPoint = "CloseHandle", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr handle);

        public static ProcessInformation LaunchInAffinityJob(string executable, string arguments,
            string workingDirectory, ulong affinityMask)
        {
            if (string.IsNullOrWhiteSpace(executable) || string.IsNullOrWhiteSpace(workingDirectory) || affinityMask == 0)
                throw new ArgumentException("Executable, working directory and nonzero affinity mask are required.");

            IntPtr job = CreateJobObject(IntPtr.Zero, null);
            if (job == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not create the isolated affinity job.");

            NativeProcessInformation nativeInformation = default(NativeProcessInformation);
            bool processCreated = false;
            try
            {
                JobExtendedLimitInformation jobLimits = default(JobExtendedLimitInformation);
                jobLimits.basicLimitInformation.limitFlags = JobObjectLimitAffinity | JobObjectLimitKillOnJobClose;
                jobLimits.basicLimitInformation.affinity = new UIntPtr(affinityMask);
                if (!SetInformationJobObject(job, JobObjectExtendedLimitInformation, ref jobLimits,
                    (uint)Marshal.SizeOf(typeof(JobExtendedLimitInformation))))
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not apply the hard affinity limit to the isolated job.");

                StartupInformation startup = default(StartupInformation);
                startup.cb = Marshal.SizeOf(typeof(StartupInformation));
                startup.dwFlags = StartfUseShowWindow;
                startup.wShowWindow = 0;
                var commandLine = new StringBuilder("\"" + executable + "\" " + (arguments ?? string.Empty));
                if (!CreateProcess(executable, commandLine, IntPtr.Zero, IntPtr.Zero, false,
                    CreateSuspended | CreateNoWindow, IntPtr.Zero, workingDirectory, ref startup,
                    out nativeInformation))
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not create the hidden process suspended.");
                processCreated = true;

                if (!SetProcessAffinityMask(nativeInformation.hProcess, new UIntPtr(affinityMask)))
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not set the process affinity before resume.");
                if (!AssignProcessToJobObject(job, nativeInformation.hProcess))
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not attach the suspended process to the hard-affinity job.");
                if (ResumeThread(nativeInformation.hThread) == uint.MaxValue)
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not resume the affinity-limited process.");

                return new ProcessInformation
                {
                    hProcess = nativeInformation.hProcess,
                    hThread = nativeInformation.hThread,
                    processId = nativeInformation.processId,
                    threadId = nativeInformation.threadId,
                    hJob = job
                };
            }
            catch
            {
                if (processCreated)
                {
                    TerminateProcess(nativeInformation.hProcess, 1);
                    WaitForSingleObject(nativeInformation.hProcess, 5000);
                    CloseHandle(nativeInformation.hThread);
                    CloseHandle(nativeInformation.hProcess);
                }
                CloseHandle(job);
                throw;
            }
        }

        public static ulong GetAffinityMask(IntPtr process)
        {
            UIntPtr processMask;
            UIntPtr systemAffinityMask;
            if (!GetProcessAffinityMask(process, out processMask, out systemAffinityMask))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read the process affinity mask.");
            return processMask.ToUInt64();
        }

        public static uint GetActiveProcessCount(IntPtr job)
        {
            JobBasicAccountingInformation information = default(JobBasicAccountingInformation);
            uint returnLength;
            if (!QueryJobAccountingInformation(job, JobObjectBasicAccountingInformation, ref information,
                (uint)Marshal.SizeOf(typeof(JobBasicAccountingInformation)), out returnLength))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read isolated job process accounting.");
            return information.activeProcesses;
        }

        public static int[] GetJobProcessIds(IntPtr job)
        {
            if (job == IntPtr.Zero)
                throw new ArgumentException("A live isolated job handle is required.", "job");

            uint activeProcesses = GetActiveProcessCount(job);
            if (activeProcesses > int.MaxValue)
                throw new InvalidOperationException("The isolated job process count exceeds the supported range.");

            int capacity = Math.Max(1, (int)activeProcesses);
            int lastError = 0;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                int bufferLength = checked(8 + capacity * IntPtr.Size);
                IntPtr buffer = Marshal.AllocHGlobal(bufferLength);
                try
                {
                    uint returnLength;
                    if (!QueryJobProcessIdList(job, JobObjectBasicProcessIdList, buffer,
                        (uint)bufferLength, out returnLength))
                    {
                        lastError = Marshal.GetLastWin32Error();
                        if (lastError != ErrorInsufficientBuffer && lastError != ErrorMoreData)
                            throw new Win32Exception(lastError, "Could not read process IDs from the isolated job.");

                        uint reportedEntries = returnLength > 8U
                            ? (returnLength - 8U) / (uint)IntPtr.Size
                            : 0U;
                        if (reportedEntries > int.MaxValue)
                            throw new InvalidOperationException("The isolated job process list exceeds the supported range.");
                        int nextCapacity = Math.Max(checked(capacity + 1), checked(capacity * 2));
                        nextCapacity = Math.Max(nextCapacity, (int)reportedEntries);
                        capacity = nextCapacity;
                        continue;
                    }

                    uint assignedCount = unchecked((uint)Marshal.ReadInt32(buffer, 0));
                    uint listedCount = unchecked((uint)Marshal.ReadInt32(buffer, 4));
                    if (listedCount > capacity || listedCount < assignedCount)
                    {
                        uint requiredEntries = Math.Max(assignedCount, listedCount);
                        if (requiredEntries > int.MaxValue)
                            throw new InvalidOperationException("The isolated job process list exceeds the supported range.");
                        int nextCapacity = Math.Max(checked(capacity + 1), checked(capacity * 2));
                        capacity = Math.Max(nextCapacity, (int)requiredEntries);
                        continue;
                    }

                    int[] processIds = new int[(int)listedCount];
                    for (int index = 0; index < processIds.Length; index++)
                    {
                        int offset = checked(8 + index * IntPtr.Size);
                        long processId = IntPtr.Size == 8
                            ? Marshal.ReadInt64(buffer, offset)
                            : Marshal.ReadInt32(buffer, offset);
                        if (processId <= 0 || processId > int.MaxValue)
                            throw new InvalidOperationException("The isolated job returned an invalid process ID.");
                        processIds[index] = (int)processId;
                    }
                    return processIds;
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }

            throw new Win32Exception(lastError,
                "The isolated job process list kept changing and could not be read safely.");
        }

        public static uint WaitForJobEmpty(IntPtr job, uint milliseconds)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            do
            {
                if (GetActiveProcessCount(job) == 0)
                    return 0;
                if (stopwatch.ElapsedMilliseconds >= milliseconds)
                    return 258;
                Thread.Sleep((int)Math.Min(50U, Math.Max(1U, milliseconds - (uint)stopwatch.ElapsedMilliseconds)));
            }
            while (true);
        }

        public static uint GetExitCode(IntPtr process)
        {
            uint exitCode;
            if (!GetExitCodeProcess(process, out exitCode))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not read the process exit code.");
            return exitCode;
        }

        public static void Terminate(IntPtr process, uint exitCode)
        {
            if (!TerminateProcess(process, exitCode) && WaitForSingleObject(process, 0) != 0)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not stop the isolated process.");
        }

        public static void Close(IntPtr handle)
        {
            if (handle != IntPtr.Zero)
                CloseHandle(handle);
        }
    }
}
