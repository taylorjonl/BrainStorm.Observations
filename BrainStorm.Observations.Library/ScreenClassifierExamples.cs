using System;
using System.Threading.Tasks;
using BrainStorm.Observations;

namespace BrainStorm.Observations.Examples
{
    /// <summary>
    /// Example program demonstrating screen classification usage
    /// </summary>
    class ScreenClassifierExample
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Screen Classifier Demo ===\n");

            // Configuration
            string referenceFolder = @"C:\ReferenceScreens";
            string screenshotsFolder = @"C:\GameScreenshots";

            try
            {
                // Step 1: Train the classifier
                Console.WriteLine($"Training classifier from: {referenceFolder}");
                ScreenClassifier.Train(referenceFolder);
                Console.WriteLine("? Training complete!\n");

                // Step 2: Open frame source
                Console.WriteLine($"Loading screenshots from: {screenshotsFolder}");
                using var frameSource = new ScreenshotFrameSource(screenshotsFolder);
                var classifier = new ScreenClassifier(frameSource);
                Console.WriteLine("? Frame source ready!\n");

                // Step 3: Process frames
                Console.WriteLine("Classifying frames...\n");
                int frameCount = 0;
                int splashCount = 0;
                int loginCount = 0;
                int unknownCount = 0;

                while (true)
                {
                    try
                    {
                        using var frame = await frameSource.GetNextFrameAsync();
                        var result = await classifier.ClassifyAsync(frame);

                        frameCount++;

                        // Count results
                        switch (result.Screen)
                        {
                            case ScreenId.Splash: splashCount++; break;
                            case ScreenId.Login: loginCount++; break;
                            case ScreenId.Unknown: unknownCount++; break;
                        }

                        // Display result
                        string confidenceBar = GetConfidenceBar(result.Confidence);
                        string emoji = GetScreenEmoji(result.Screen);
                        
                        Console.WriteLine($"Frame {frameCount,3}: {emoji} {result.Screen,-10} " +
                                        $"[{confidenceBar}] {result.Confidence:P0}");

                        // Warn on low confidence
                        if (result.Confidence < 0.5f && result.Screen != ScreenId.Unknown)
                        {
                            Console.WriteLine($"         ??  Low confidence - might be misclassified");
                        }
                    }
                    catch (InvalidOperationException ex) when (ex.Message.Contains("no longer available"))
                    {
                        // End of frames
                        break;
                    }
                }

                // Step 4: Display summary
                Console.WriteLine("\n=== Classification Summary ===");
                Console.WriteLine($"Total Frames:   {frameCount}");
                Console.WriteLine($"Splash Screens: {splashCount} ({GetPercentage(splashCount, frameCount)})");
                Console.WriteLine($"Login Screens:  {loginCount} ({GetPercentage(loginCount, frameCount)})");
                Console.WriteLine($"Unknown:        {unknownCount} ({GetPercentage(unknownCount, frameCount)})");
                Console.WriteLine("\n? Classification complete!");
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"\n? Error: {ex.Message}");
                Console.WriteLine("\nTroubleshooting:");
                Console.WriteLine("1. Ensure reference folder exists with splash.jpg and login.jpg");
                Console.WriteLine("2. Ensure screenshots folder exists with frames.txt");
                Console.WriteLine("3. Check that all referenced JPG files exist");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n? Unexpected error: {ex.Message}");
                Console.WriteLine(ex.StackTrace);
            }
        }

        static string GetConfidenceBar(float confidence)
        {
            int bars = (int)(confidence * 10);
            return new string('?', bars) + new string('?', 10 - bars);
        }

        static string GetScreenEmoji(ScreenId screen)
        {
            return screen switch
            {
                ScreenId.Splash => "??",
                ScreenId.Login => "??",
                ScreenId.Unknown => "?",
                _ => "  "
            };
        }

        static string GetPercentage(int count, int total)
        {
            if (total == 0) return "0%";
            return $"{(count * 100.0 / total):F1}%";
        }
    }

    /// <summary>
    /// Example showing how to use screen classification in a game automation context
    /// </summary>
    class GameAutomationExample
    {
        static async Task AutomateLogin()
        {
            Console.WriteLine("=== Game Login Automation ===\n");

            // Setup
            ScreenClassifier.Train(@"C:\GameReferences");
            using var frameSource = new ScreenshotFrameSource(@"C:\GameCapture");
            var classifier = new ScreenClassifier(frameSource);

            // State machine
            ScreenId currentScreen = ScreenId.Unknown;
            ScreenId previousScreen = ScreenId.Unknown;

            while (true)
            {
                using var frame = await frameSource.GetNextFrameAsync();
                var result = await classifier.ClassifyAsync(frame);

                // Only process on high confidence
                if (result.Confidence < 0.75f)
                {
                    Console.WriteLine($"[{frame.Timestamp:mm\\:ss\\.fff}] Low confidence, waiting...");
                    continue;
                }

                currentScreen = result.Screen;

                // Detect screen transitions
                if (currentScreen != previousScreen)
                {
                    Console.WriteLine($"[{frame.Timestamp:mm\\:ss\\.fff}] Screen changed: {previousScreen} ? {currentScreen}");

                    switch (currentScreen)
                    {
                        case ScreenId.Splash:
                            Console.WriteLine("  Action: Waiting for splash screen to finish...");
                            break;

                        case ScreenId.Login:
                            Console.WriteLine("  Action: Entering credentials...");
                            // Simulate automation
                            await Task.Delay(500);
                            Console.WriteLine("  Action: Clicking login button...");
                            await Task.Delay(500);
                            break;
                    }

                    previousScreen = currentScreen;
                }

                await Task.Delay(100); // Poll rate
            }
        }
    }

    /// <summary>
    /// Example showing screen classification metrics and analysis
    /// </summary>
    class ClassificationAnalysis
    {
        class FrameResult
        {
            public int FrameNumber { get; set; }
            public ScreenId Screen { get; set; }
            public float Confidence { get; set; }
            public TimeSpan Timestamp { get; set; }
        }

        static async Task AnalyzeClassificationQuality()
        {
            Console.WriteLine("=== Classification Quality Analysis ===\n");

            ScreenClassifier.Train(@"C:\References");
            using var frameSource = new ScreenshotFrameSource(@"C:\TestData");
            var classifier = new ScreenClassifier(frameSource);

            var results = new System.Collections.Generic.List<FrameResult>();

            // Collect all results
            int frameNum = 0;
            while (true)
            {
                try
                {
                    using var frame = await frameSource.GetNextFrameAsync();
                    var result = await classifier.ClassifyAsync(frame);

                    results.Add(new FrameResult
                    {
                        FrameNumber = ++frameNum,
                        Screen = result.Screen,
                        Confidence = result.Confidence,
                        Timestamp = frame.Timestamp
                    });
                }
                catch (InvalidOperationException) { break; }
            }

            // Analyze results
            Console.WriteLine($"Total frames analyzed: {results.Count}\n");

            // Confidence distribution
            var highConf = results.Where(r => r.Confidence >= 0.9f).Count();
            var medConf = results.Where(r => r.Confidence >= 0.75f && r.Confidence < 0.9f).Count();
            var lowConf = results.Where(r => r.Confidence < 0.75f).Count();

            Console.WriteLine("Confidence Distribution:");
            Console.WriteLine($"  High (?0.90): {highConf} ({GetPercentage(highConf, results.Count)})");
            Console.WriteLine($"  Med (0.75-0.90): {medConf} ({GetPercentage(medConf, results.Count)})");
            Console.WriteLine($"  Low (<0.75): {lowConf} ({GetPercentage(lowConf, results.Count)})");

            // Average confidence per screen
            Console.WriteLine("\nAverage Confidence by Screen:");
            foreach (ScreenId screen in Enum.GetValues(typeof(ScreenId)))
            {
                var screenResults = results.Where(r => r.Screen == screen).ToList();
                if (screenResults.Any())
                {
                    var avgConf = screenResults.Average(r => r.Confidence);
                    Console.WriteLine($"  {screen}: {avgConf:P1} ({screenResults.Count} frames)");
                }
            }

            // Identify problem frames
            Console.WriteLine("\nLow Confidence Frames (may need review):");
            var problemFrames = results.Where(r => r.Confidence < 0.75f).Take(10);
            foreach (var frame in problemFrames)
            {
                Console.WriteLine($"  Frame {frame.FrameNumber}: {frame.Screen} @ {frame.Confidence:P0}");
            }
        }

        static string GetPercentage(int count, int total)
        {
            if (total == 0) return "0%";
            return $"{(count * 100.0 / total):F1}%";
        }
    }
}
