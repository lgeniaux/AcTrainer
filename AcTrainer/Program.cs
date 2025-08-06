using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;


class Program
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
    private static extern bool CloseHandle(IntPtr hObject);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool ReadProcessMemory(
        IntPtr hProcess,
        IntPtr lpBaseAddress,
        [Out] byte[] lpBuffer,
        int dwSize,
        out int lpNumberOfBytesRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    public static extern bool WriteProcessMemory(
        IntPtr hProcess,
        IntPtr lpBaseAddress,
        byte[] lpBuffer,
        int dwSize,
        out int lpNumberOfBytesWritten);

    private static void ShowMenu(bool godMode)
    {
        Console.WriteLine($"[1] Read HP  [2] Set HP  [3] God Mode [{(godMode ? "ON" : "OFF")}]  [4] Quit");
        Console.Write("> ");
    }

    // Returns (handle, process) — process is needed for MainModule.BaseAddress (pointer chains)
    private static (IntPtr handle, Process? process) HookProcess(string processName)
    {
        Process[] processlist = Process.GetProcessesByName(processName);
        if (processlist.Length == 0)
        {
            Console.WriteLine($"{processName} not found. Start AssaultCube first.");
            return (IntPtr.Zero, null);
        }

        Process process = processlist[0];
        uint pid = (uint)process.Id;

        IntPtr processHandle = OpenProcess(PROCESS_VM_READ | PROCESS_VM_OPERATION | PROCESS_VM_WRITE, false, pid);
        if (processHandle == IntPtr.Zero)
        {
            Console.WriteLine($"OpenProcess failed, err={Marshal.GetLastWin32Error()}");
            return (IntPtr.Zero, null);
        }

        Console.WriteLine($"Connected to {processName}.exe | PID: {pid}");
        return (processHandle, process);
    }

    private static int? ReadIntFromMemory(IntPtr processHandle, IntPtr adress)
    {
        byte[] buffer = new byte[4]; // int = 4 octets
        if (ReadProcessMemory(processHandle, adress, buffer, 4, out int bytesRead) && bytesRead == buffer.Length)
            return BitConverter.ToInt32(buffer, 0);
        Console.WriteLine($"ReadProcessMemory failed, err={Marshal.GetLastWin32Error()}");
        return null;
    }

    private static bool WriteIntToMemory(IntPtr processHandle, IntPtr adress, int value)
    {
        byte[] buffer = BitConverter.GetBytes(value);
        if (WriteProcessMemory(processHandle, adress, buffer, 4, out int bytesWritten) && bytesWritten == buffer.Length)
            return true;
        Console.WriteLine($"WriteProcessMemory failed, err={Marshal.GetLastWin32Error()}");
        return false;
    }


    static void Main()
    {
        var (processHandle, game) = HookProcess("ac_client");
        if (processHandle == IntPtr.Zero || game == null)
        {
            Console.WriteLine("Failed to open process.");
            return;
        }

        IntPtr moduleBaseAddr = game.MainModule!.BaseAddress;
        IntPtr staticBasePtr = moduleBaseAddr + 0x17E0A8;
        int? raw = ReadIntFromMemory(processHandle, staticBasePtr);
        if (raw == null)
        {
            Console.WriteLine("Failed to resolve player pointer.");
            return;
        }
        IntPtr playerEntityAddr = (IntPtr)raw.Value;
        IntPtr healthAddr = playerEntityAddr + 0xEC;
        bool godMode = false;

        Thread godModeThread = new Thread(() =>
        {
            while (true)
            {
                if (godMode)
                    WriteIntToMemory(processHandle, (IntPtr)healthAddr, 1000);
                Thread.Sleep(100);
            }
        });
        godModeThread.IsBackground = true;
        godModeThread.Start();

        try
        {
            while (true)
            {

                ShowMenu(godMode);
                string? input = Console.ReadLine();
                switch (input)
                {
                    case "1":
                        int? healthValue = ReadIntFromMemory(processHandle, (IntPtr)healthAddr);
                        if (healthValue == null)
                            break;
                        Console.WriteLine($"HP @ 0x{healthAddr:X} = {healthValue}");
                        break;
                    case "2":
                        Console.WriteLine("New HP value:");
                        string? answer = Console.ReadLine();
                        if (int.TryParse(answer, out int newHealthValue))
                        {
                            if (WriteIntToMemory(processHandle, (IntPtr)healthAddr, newHealthValue))
                                Console.WriteLine($"HP set to {newHealthValue}");
                        }
                        else
                        {
                            Console.WriteLine("Invalid number.");
                        }
                        break;
                    case "3":
                        godMode = !godMode;
                        Console.WriteLine(godMode ? "God Mode ON" : "God Mode OFF");
                        break;
                    case "4":
                        return;
                    default:
                        Console.WriteLine("Invalid choice.");
                        break;
                }
            }
        }
        finally
        {
            if (processHandle != IntPtr.Zero)
                CloseHandle(processHandle);
        }
    }
}