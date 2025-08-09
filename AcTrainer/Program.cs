using System;

namespace AcTrainer
{
    class Program
    {

        private static void ShowMenu(CheatToggle health, CheatToggle armor, CheatToggle ammo, CheatToggle grenades, Esp esp)
        {
            Console.WriteLine($"[1] God Mode  [{(health.IsEnabled   ? "ON" : "OFF")}]");
            Console.WriteLine($"[2] Armor     [{(armor.IsEnabled    ? "ON" : "OFF")}]");
            Console.WriteLine($"[3] Ammo      [{(ammo.IsEnabled     ? "ON" : "OFF")}]");
            Console.WriteLine($"[4] Grenades  [{(grenades.IsEnabled ? "ON" : "OFF")}]");
            Console.WriteLine($"[5] Read Bots Infos");
            Console.WriteLine($"[6] ESP       [{(esp.IsEnabled      ? "ON" : "OFF")}]");
            Console.WriteLine($"[0] Quit");
            Console.Write("> ");
        }

        static void Main()
        {
            var connection = MemoryClient.Connect("ac_client");
            if (connection == null)
            {
                Console.WriteLine("Failed to open process.");
                return;
            }

            var (memory, game) = connection.Value;

            IntPtr moduleBaseAddr = game.MainModule!.BaseAddress;
            IntPtr playerBasePtr = moduleBaseAddr + GameOffsets.PlayerPtr;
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
            var esp = new Esp(memory, moduleBaseAddr, game.MainWindowHandle);

            try
            {
                while (true)
                {
                    int? numEntities =  memory.ReadInt(moduleBaseAddr + GameOffsets.EntityCount);
                    int? entityListAddr = memory.ReadInt(moduleBaseAddr + GameOffsets.EntityList);
                    ShowMenu(healthToggle, armorToggle, ammoToggle, grenadesToggle, esp);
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
                        case "5":
                            for (int i = 0; i < numEntities; i++)
                            {
                                var bot = new PlayerAddresses((IntPtr)memory.ReadInt(entityListAddr.Value + (i * 4)));
                                Console.WriteLine($"Bot {i}: HP = {memory.ReadInt(bot.Health)} | X = {memory.ReadFloat(bot.X)} | Y = {memory.ReadFloat(bot.Y)} | Z = {memory.ReadFloat(bot.Z)}");
                            }
                            break;
                        case "6":
                            esp.Toggle();
                            Console.WriteLine($"ESP {(esp.IsEnabled ? "ON" : "OFF")}");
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
                if (memory.Handle != IntPtr.Zero)
                    MemoryClient.CloseHandle(memory.Handle);
            }
        }
    }
}
