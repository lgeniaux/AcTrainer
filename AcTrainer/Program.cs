using System;
using System.Diagnostics;
using System.Runtime.InteropServices;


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

    private static void ShowMenu()
    {
        Console.WriteLine("[1] Read HP  [2] Set HP  [3] Quit");
        Console.Write("> ");
    }

    private static IntPtr HookProcess(string processName)
    {
        Process[] processlist = Process.GetProcessesByName(processName);
        if (processlist.Length == 0)
        {
            Console.WriteLine($"{processName} non trouvé");
            return IntPtr.Zero;
        }

        Process process = processlist[0];
        uint pid = (uint)process.Id;

        IntPtr processHandle = OpenProcess(PROCESS_VM_READ | PROCESS_VM_OPERATION | PROCESS_VM_WRITE, false, pid);
        if (processHandle == IntPtr.Zero)
        {
            Console.WriteLine("Echec lors de l'ouverture du processus");
            return IntPtr.Zero;
        }

        Console.WriteLine($"Connecté au processus: {processName}.exe | PID: {pid}");
        return processHandle;
    }

    static void Main()
    {
        IntPtr processHandle = HookProcess("ac_client");
        if (processHandle == IntPtr.Zero)
        {
            Console.WriteLine("Erreur lors de l'ouverture du processus");
            return;
        }

        int healthAddr = 0x50C3E8;
        int healthValue = 100;

        try
        {
            while (true)
            {
                ShowMenu();
                string? input = Console.ReadLine();
                switch (input)
                {
                    case "1":
                        Console.WriteLine($"HP at 0x{healthAddr:X} = {healthValue}");
                        break;
                    case "2":
                        Console.WriteLine("New health Value:");
                        string? answer = Console.ReadLine();
                        if (int.TryParse(answer, out int newHealthValue))
                        {
                            healthValue = newHealthValue;
                        }
                        else
                        {
                            Console.WriteLine("Nombre invalide");
                        }
                        break;
                    case "3":
                        return;
                    default:
                        Console.WriteLine("Choix invalide");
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