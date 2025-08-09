using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace AcTrainer
{
    class MemoryClient
    {
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint PROCESS_VM_WRITE = 0x0020;
        private const uint PROCESS_VM_OPERATION = 0x0008;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(
            uint dwDesiredAccess,
            bool bInheritHandle,
            uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        internal static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool ReadProcessMemory(
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            [Out] byte[] lpBuffer,
            int dwSize,
            out int lpNumberOfBytesRead);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool WriteProcessMemory(
            IntPtr hProcess,
            IntPtr lpBaseAddress,
            byte[] lpBuffer,
            int dwSize,
            out int lpNumberOfBytesWritten);

        public static (MemoryClient memory, Process process)? Connect(string processName)
        {
            Process[] processlist = Process.GetProcessesByName(processName);
            if (processlist.Length == 0)
            {
                Console.WriteLine($"{processName} not found. Start AssaultCube first.");
                return null;
            }

            Process process = processlist[0];
            uint pid = (uint)process.Id;

            IntPtr processHandle = OpenProcess(PROCESS_VM_READ | PROCESS_VM_OPERATION | PROCESS_VM_WRITE, false, pid);
            if (processHandle == IntPtr.Zero)
            {
                Console.WriteLine($"OpenProcess failed, err={Marshal.GetLastWin32Error()}");
                return null;
            }

            Console.WriteLine($"Connected to {processName}.exe | PID: {pid}");
            return (new MemoryClient(processHandle), process);
        }
        
        private IntPtr _handle;

        public IntPtr Handle => _handle;

        public MemoryClient(IntPtr handle)
        {
            _handle = handle;
        }

        public int? ReadInt(IntPtr address)
        {
            byte[] buffer = new byte[4]; // int = 4 octets
            if (ReadProcessMemory(_handle, address, buffer, 4, out int bytesRead) && bytesRead == buffer.Length)
                return BitConverter.ToInt32(buffer, 0);
            Console.WriteLine($"ReadProcessMemory failed, err={Marshal.GetLastWin32Error()}");
            return null;
        }

        public float? ReadFloat(IntPtr address)
        {
            byte[] buffer = new byte[4]; // float = 4 octets
            if (ReadProcessMemory(_handle, address, buffer, 4, out int bytesRead) && bytesRead == buffer.Length)
                return BitConverter.ToSingle(buffer, 0);
            Console.WriteLine($"ReadProcessMemory failed, err={Marshal.GetLastWin32Error()}");
            return null;
        }

        public float[]? ReadFloatArray(IntPtr address, int count)
        {
            byte[] buffer = new byte[count * 4];
            if (ReadProcessMemory(_handle, address, buffer, buffer.Length, out int bytesRead) && bytesRead == buffer.Length)
            {
                float[] result = new float[count];
                for (int i = 0; i < count; i++)
                    result[i] = BitConverter.ToSingle(buffer, i * 4);
                return result;
            }
            return null;
        }

        public bool WriteInt(IntPtr address, int value)
        {
            byte[] buffer = BitConverter.GetBytes(value);
            if (WriteProcessMemory(_handle, address, buffer, 4, out int bytesWritten) && bytesWritten == buffer.Length)
                return true;
            Console.WriteLine($"WriteProcessMemory failed, err={Marshal.GetLastWin32Error()}");
            return false;
        }

    }
}
