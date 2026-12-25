using System;
using System.IO;
using System.Runtime.InteropServices;
using PD2.GameSave;

namespace PD2
{
	static class Program
	{
		[DllImport("kernel32.dll")]
		private static extern bool AttachConsole(int dwProcessId);

		private const int ATTACH_PARENT_PROCESS = -1;

		[STAThread]
		public static void Main(string[] args)
		{
			// Single positional .sav path (e.g. Open With / drag onto exe) opens directly in GUI
			if (args.Length == 1 && !args[0].StartsWith("-") && File.Exists(args[0]))
			{
				LaunchGui(args[0]);
				return;
			}

			// CLI flags preserve 100% compatibility with original PD2SE usage
			if (args.Length > 0)
			{
				AttachConsole(ATTACH_PARENT_PROCESS);
				RunCli(args);
				return;
			}

			LaunchGui(null);
		}

		private static void LaunchGui(string? initialFile)
		{
			var app = new App { InitialFilePath = initialFile };
			app.InitializeComponent();
			app.Run();
		}

		private static void RunCli(string[] args)
		{
			string? inputPath = null;
			string outputPath = "output.sav";
			bool encryptOutput = false;
			bool showHelp = false;

			for (int i = 0; i < args.Length; i++)
			{
				string arg = args[i];
				switch (arg)
				{
					case "-h":
					case "--help":
						showHelp = true;
						break;

					case "-i":
					case "--inputPath":
						if (i + 1 < args.Length) inputPath = args[++i];
						break;

					case "-o":
					case "--outputPath":
						if (i + 1 < args.Length) outputPath = args[++i];
						break;

					case "-e":
					case "--encryptFile":
						if (i + 1 < args.Length && bool.TryParse(args[i + 1], out bool parsedBool))
						{
							encryptOutput = parsedBool;
							i++;
						}
						else
						{
							encryptOutput = true;
						}
						break;
				}
			}

			if (showHelp || string.IsNullOrWhiteSpace(inputPath))
			{
				PrintCliHelp();
				return;
			}

			if (!File.Exists(inputPath))
			{
				Console.WriteLine("Input file doesn't exist. Are you sure you typed the filepath right?");
				return;
			}

			try
			{
				var file = new SaveFile(inputPath, !encryptOutput);
				file.Save(outputPath, encryptOutput);
				Console.WriteLine("Success: {0} -> {1} (Encrypted={2})", inputPath, outputPath, encryptOutput);
			}
			catch (Exception e)
			{
				Console.WriteLine("An unknown error has occured: {0}", e.Message);
			}
		}

		private static void PrintCliHelp()
		{
			Console.WriteLine("PAYDAY 2 Save Editor (PD2SE)");
			Console.WriteLine("Usage:");
			Console.WriteLine("  PD2SE.exe                                  Launch glassmorphic GUI");
			Console.WriteLine("  PD2SE.exe <savefile.sav>                   Open save file in GUI");
			Console.WriteLine("  PD2SE.exe -i save000.sav -o output.sav     Decrypt save file");
			Console.WriteLine("  PD2SE.exe -i output.sav -e true -o out.sav Re-encrypt save file");
		}
	}
}
