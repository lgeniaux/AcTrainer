using System;
using System.Runtime.InteropServices;

namespace AcTrainer
{
    class MemoryClient
    {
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
        private IntPtr _handle;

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