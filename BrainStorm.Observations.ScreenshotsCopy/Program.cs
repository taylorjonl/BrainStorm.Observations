namespace BrainStorm.Observations.ScreenshotsCopy
{
    internal class Program
    {
        static void Main(string[] args)
        {
            if (args.Length < 2)
            {
                Console.WriteLine("Usage: BrainStorm.Observations.ScreenshotsCopy <source-path> <target-path>");
                Console.WriteLine("  source-path: The folder containing files to copy");
                Console.WriteLine("  target-path: The destination folder for renamed files");
                return;
            }

            string sourcePath = args[0];
            string targetPath = args[1];

            try
            {
                ProcessFiles(sourcePath, targetPath);
                Console.WriteLine("Files processed successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Environment.Exit(1);
            }
        }

        static void ProcessFiles(string sourcePath, string targetPath)
        {
            if (!Directory.Exists(sourcePath))
            {
                throw new DirectoryNotFoundException($"Source directory not found: {sourcePath}");
            }

            if (!Directory.Exists(targetPath))
            {
                Directory.CreateDirectory(targetPath);
                Console.WriteLine($"Created target directory: {targetPath}");
            }

            var files = Directory.GetFiles(sourcePath)
                .Select(f => new FileInfo(f))
                .OrderBy(f => f.CreationTime)
                .ToList();

            if (files.Count == 0)
            {
                Console.WriteLine("No files found in source directory.");
                return;
            }

            string framesFilePath = Path.Combine(targetPath, "frames.txt");
            
            using (StreamWriter writer = new StreamWriter(framesFilePath, append: false))
            {
                foreach (var file in files)
                {
                    var uuid = Guid.CreateVersion7(file.CreationTime);
                    string newFileName = $"{uuid}.jpg";
                    string targetFilePath = Path.Combine(targetPath, newFileName);

                    File.Move(file.FullName, targetFilePath);
                    writer.WriteLine(uuid);

                    Console.WriteLine($"Moved: {file.Name} -> {newFileName}");
                }
            }

            Console.WriteLine($"Processed {files.Count} file(s).");
            Console.WriteLine($"Frame list written to: {framesFilePath}");
        }
    }
}
