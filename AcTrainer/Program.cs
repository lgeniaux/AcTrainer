using System;

class Program
{
    static void ShowMenu()
    {
        Console.WriteLine("[1] Read HP  [2] Set HP  [3] Quit");
    }

    static void Main()
    {
        int healthAddr = 0x50C3E8;
        int healthValue = 100;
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
}