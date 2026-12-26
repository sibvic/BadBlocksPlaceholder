using CommandLine;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace BadBlocksPlaceholder
{
    class Program
    {
        static int Main(string[] args)
        {
            // Show the list of commands when the tool is started without parameters
            if (args.Length == 0)
            {
                args = new[] { "help" };
            }

            // By default the library prints help to the error stream
            using var parser = new Parser(with => with.HelpWriter = Console.Out);
            return parser.ParseArguments<FillOptions, CleanOptions>(args)
                .MapResult(
                    (FillOptions opts) => Fill(opts),
                    (CleanOptions opts) => Clean(opts),
                    errs => errs.All(e => e is HelpRequestedError or HelpVerbRequestedError or VersionRequestedError)
                        ? 0
                        : 1);
        }

        private static int Fill(FillOptions opts)
        {
            var drive = FindDrive(opts.Drive);
            if (drive == null)
            {
                Console.WriteLine("Drive '" + opts.Drive + "' is not found");
                return 1;
            }
            if (opts.BlockSizeKb <= 0 || opts.BlockSizeKb > int.MaxValue / 1024)
            {
                Console.WriteLine("Block size must be from 1 to " + int.MaxValue / 1024 + " KB");
                return 1;
            }
            if (!ValidateMinReadSpeed(opts.MinReadSpeedMbps))
                return 1;
            Validate(CreateBlocks(drive, opts.BlockSizeKb * 1024), opts.MinReadSpeedMbps);
            Console.WriteLine("Done!");
            return 0;
        }

        private static int Clean(CleanOptions opts)
        {
            if (opts.Folder.IndexOf("BadBlockPlaceholders", StringComparison.OrdinalIgnoreCase) < 0)
            {
                Console.WriteLine("Only BadBlockPlaceholders folder is allowed to be cleaned");
                return 1;
            }
            if (!ValidateMinReadSpeed(opts.MinReadSpeedMbps))
                return 1;
            Validate(opts.Folder, opts.MinReadSpeedMbps);
            Console.WriteLine("Done!");
            return 0;
        }

        // DriveInfo accepts "e", "e:" and "e:\"
        private static DriveInfo FindDrive(string name)
        {
            try
            {
                var drive = new DriveInfo(name);
                return drive.IsReady ? drive : null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private static string CreateBlocks(DriveInfo drive, int blockSize)
        {
            var block = new byte[blockSize];
            var bbDir = Path.Combine(drive.RootDirectory.FullName, "BadBlockPlaceholders");
            if (!Directory.Exists(bbDir))
                Directory.CreateDirectory(bbDir);

            var targetDir = Path.Combine(bbDir, DateTime.Now.ToString("yyyyMMdd"));
            if (!Directory.Exists(targetDir))
                Directory.CreateDirectory(targetDir);

            int index = 0;
            while (drive.AvailableFreeSpace > blockSize)
            {
                Console.WriteLine("Creating block #" + index);
                var filename = Path.Combine(targetDir, index + ".bad");
                ++index;
                using (var filestream = File.OpenWrite(filename))
                {
                    filestream.Write(block, 0, blockSize);
                    filestream.Flush();
                    filestream.Close();
                }
            }
            return targetDir;
        }

        private static bool ValidateMinReadSpeed(double minReadSpeedMbps)
        {
            if (double.IsFinite(minReadSpeedMbps) && minReadSpeedMbps >= 0)
                return true;
            Console.WriteLine("Minimum read speed must be a non-negative number");
            return false;
        }

        private static void Validate(string targetDir, double minReadSpeedMbps)
        {
            Console.WriteLine("Validating blocks");
            foreach (var file in Directory.GetFiles(targetDir))
            {
                var start = Stopwatch.GetTimestamp();
                byte[] data;
                try
                {
                    data = File.ReadAllBytes(file);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                    continue;
                }
                var elapsed = Stopwatch.GetElapsedTime(start);
                if (minReadSpeedMbps > 0)
                {
                    var speedMbps = data.Length / 1024.0 / 1024.0 / elapsed.TotalSeconds;
                    if (speedMbps < minReadSpeedMbps)
                    {
                        Console.WriteLine("Keeping slow block " + file + ": " + speedMbps.ToString("0.##") + " MB/s");
                        continue;
                    }
                }
                File.Delete(file);
            }
        }
    }
}
