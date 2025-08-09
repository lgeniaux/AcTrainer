# 🎯 AcTrainer - CLI Trainer and ESP for AssaultCube 1.3.0.2

<div align="center">

![Project Demo](header.gif)

*Solo learning project to practice P/Invoke and game hacking basics in C#.*

[![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Platform-Windows_x86-0078D6?style=for-the-badge&logo=windows&logoColor=white)](https://learn.microsoft.com/windows/win32/)

</div>

## About

I built this project on my own to learn how native Windows interop works on a fun environment.
It focuses on process memory read/write, pointer chains, and a simple ESP overlay implementation.

## Project Scope

This repository contains a small C# trainer for AssaultCube.
The goal is educational: understand how a Windows process can be inspected, reversed and updated safely from managed code.

Current scope:
- Open process handles with P/Invoke
- Read and write game memory values
- Follow pointer chains and entity lists
- Render a basic transparent ESP overlay in WinForms

## Quick Start

1. Launch AssaultCube 1.3.0.2 and start a local bot match.
2. Build and run the trainer:
   ```bash
   cd AcTrainer
   dotnet build
   dotnet run
   ```
3. Use the menu to connect and toggle features (including ESP).

## Notes

- This is a personal learning project on a singleplayer game, do not repoduce or re-use this code to cheat in online games.
