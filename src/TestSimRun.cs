using System;
using System.IO;
using System.Threading;
using SimDemo.Core;
using SimDemo.Domain;

namespace SimDemo;

public class TestSimRun
{
    private static bool IsKeyAvailable()
    {
        try
        {
            return !Console.IsInputRedirected && Console.KeyAvailable;
        }
        catch
        {
            return false;
        }
    }

    public static void Main(string[] args)
    {
        Console.WriteLine("===============================================================");
        Console.WriteLine("  SIMDEMO C# CONSTRUCTIVE ENGINE CORE - SIMULATION MANAGER");
        Console.WriteLine("===============================================================");

        string scenarioPath = "scenarios/red_sea_uss_carney_intercept.json";
        if (args.Length > 0 && File.Exists(args[0]))
        {
            scenarioPath = args[0];
        }

        using var sim = new SimulationManager(disPort: 3000, controlPort: 3002);
        
        try
        {
            var scenario = ScenarioLoader.LoadScenarioFromJson(scenarioPath);
            if (scenario != null)
            {
                sim.SetActiveScenario(scenario);
                ScenarioLoader.PopulateSimulationFromScenario(sim, scenario);
                Console.WriteLine($"[Sim Main] Successfully loaded scenario: {scenario.ScenarioName}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Sim Main] Warning: Could not load scenario from {scenarioPath} ({ex.Message}), running empty simulation.");
        }

        Console.WriteLine("===============================================================");
        Console.WriteLine("  Hotkeys: [1] 1x | [2] 2x | [4] 4x | [8] 8x | [6] 16x | [0] 20x | [P] Pause | [Shift+R] Reset");
        Console.WriteLine("===============================================================");

        var simThread = new Thread(() =>
        {
            const double tickIntervalSeconds = 0.01; // 100Hz tick
            while (sim.IsRunning)
            {
                var startTime = DateTime.UtcNow;
                sim.StepSimulation(tickIntervalSeconds);
                var elapsed = (DateTime.UtcNow - startTime).TotalSeconds;
                double sleepMs = (tickIntervalSeconds - elapsed) * 1000.0;
                if (sleepMs > 0)
                {
                    Thread.Sleep((int)sleepMs);
                }
            }
        })
        {
            IsBackground = true
        };

        simThread.Start();

        while (sim.IsRunning)
        {
            if (IsKeyAvailable())
            {
                var keyInfo = Console.ReadKey(intercept: true);
                if (keyInfo.Key == ConsoleKey.D1 || keyInfo.Key == ConsoleKey.NumPad1)
                {
                    sim.TimeScale = 1.0;
                    sim.IsPaused = false;
                    Console.WriteLine("\n[Sim Engine] Speed: 1.0x Real-Time");
                }
                else if (keyInfo.Key == ConsoleKey.D2 || keyInfo.Key == ConsoleKey.NumPad2)
                {
                    sim.TimeScale = 2.0;
                    sim.IsPaused = false;
                    Console.WriteLine("\n[Sim Engine] Speed: 2.0x Accelerated");
                }
                else if (keyInfo.Key == ConsoleKey.D4 || keyInfo.Key == ConsoleKey.NumPad4)
                {
                    sim.TimeScale = 4.0;
                    sim.IsPaused = false;
                    Console.WriteLine("\n[Sim Engine] Speed: 4.0x Accelerated");
                }
                else if (keyInfo.Key == ConsoleKey.D8 || keyInfo.Key == ConsoleKey.NumPad8)
                {
                    sim.TimeScale = 8.0;
                    sim.IsPaused = false;
                    Console.WriteLine("\n[Sim Engine] Speed: 8.0x Accelerated");
                }
                else if (keyInfo.Key == ConsoleKey.D6 || keyInfo.Key == ConsoleKey.NumPad6)
                {
                    sim.TimeScale = 16.0;
                    sim.IsPaused = false;
                    Console.WriteLine("\n[Sim Engine] Speed: 16.0x High Acceleration");
                }
                else if (keyInfo.Key == ConsoleKey.D0 || keyInfo.Key == ConsoleKey.NumPad0)
                {
                    sim.TimeScale = 20.0;
                    sim.IsPaused = false;
                    Console.WriteLine("\n[Sim Engine] Speed: 20.0x High Acceleration");
                }
                else if (keyInfo.Key == ConsoleKey.P)
                {
                    sim.IsPaused = !sim.IsPaused;
                    Console.WriteLine($"\n[Sim Engine] {(sim.IsPaused ? "PAUSED" : "RESUMED")}");
                }
                else if (keyInfo.Key == ConsoleKey.R && (keyInfo.Modifiers & ConsoleModifiers.Shift) != 0)
                {
                    sim.ResetScenario();
                    Console.WriteLine("\n[Sim Engine] Scenario RESET triggered via Shift+R");
                }
                else if (keyInfo.Key == ConsoleKey.Q)
                {
                    Console.WriteLine("\n[Sim Engine] Shutting down simulation...");
                    break;
                }
            }

            Thread.Sleep(100);
        }
    }
}
