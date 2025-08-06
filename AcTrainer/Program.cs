using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace AcTrainer
{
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

        private static void ShowMenu(CheatToggle health, CheatToggle armor, CheatToggle ammo, CheatToggle grenades)
        {
            Console.WriteLine($"[1] God Mode  [{(health.IsEnabled   ? "ON" : "OFF")}]");
            Console.WriteLine($"[2] Armor     [{(armor.IsEnabled    ? "ON" : "OFF")}]");
            Console.WriteLine($"[3] Ammo      [{(ammo.IsEnabled     ? "ON" : "OFF")}]");
            Console.WriteLine($"[4] Grenades  [{(grenades.IsEnabled ? "ON" : "OFF")}]");
            Console.WriteLine($"[0] Quit");
            Console.Write("> ");
        }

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

        static void Main()
        {
            var (processHandle, game) = HookProcess("ac_client");
            if (processHandle == IntPtr.Zero || game == null)
            {
                Console.WriteLine("Failed to open process.");
                return;
            }

            var memory = new MemoryClient(processHandle);

            IntPtr moduleBaseAddr = game.MainModule!.BaseAddress;
            IntPtr playerBasePtr = moduleBaseAddr + 0x17E0A8;
            int? playerEntityAddr = memory.ReadInt(playerBasePtr);
            if (playerEntityAddr == null)
            {
                Console.WriteLine("Failed to resolve player pointer.");
                return;
            }

            var player = new PlayerAddresses((IntPtr)playerEntityAddr.Value);
            var healthToggle = new CheatToggle(player.Health, 1000, memory);
            var armorToggle = new CheatToggle(player.Armor, 200, memory);
            var ammoToggle = new CheatToggle(player.Ammo, 100, memory);
            var grenadesToggle = new CheatToggle(player.Grenades, 50, memory);

            try
            {
                while (true)
                {
                    ShowMenu(healthToggle, armorToggle, ammoToggle, grenadesToggle);
                    string? input = Console.ReadLine();
                    switch (input)
                    {
                        case "1":
                            healthToggle.Toggle();
                            Console.WriteLine($"God Mode {(healthToggle.IsEnabled ? "ON" : "OFF")}");
                            break;
                        case "2":
                            armorToggle.Toggle();
                            Console.WriteLine($"Armor {(armorToggle.IsEnabled ? "ON" : "OFF")}");
                            break;
                        case "3":
                            ammoToggle.Toggle();
                            Console.WriteLine($"Ammo {(ammoToggle.IsEnabled ? "ON" : "OFF")}");
                            break;
                        case "4":
                            grenadesToggle.Toggle();
                            Console.WriteLine($"Grenades {(grenadesToggle.IsEnabled ? "ON" : "OFF")}");
                            break;
                        case "0":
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
}
