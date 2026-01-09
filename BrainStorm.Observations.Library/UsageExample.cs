using System;
using System.Threading.Tasks;
using BrainStorm.Observations;

namespace BrainStorm.Observations.Example
{
    class Program
    {
        static async Task Main(string[] args)
        {
            // Example 1: Single screenshot frame source
            await ProcessScreenshotSource();

            // Example 2: Multiple concurrent frame sources
            await ProcessMultipleSources();
        }

        static async Task ProcessScreenshotSource()
        {
            Console.WriteLine("Processing screenshot frame source...");

            using var frameSource = new ScreenshotFrameSource(@"C:\Screenshots");

            for (int i = 0; i < 10; i++)
            {
                try
                {
                    using var frame = await frameSource.GetNextFrameAsync();
                    Console.WriteLine($"Frame {i}: Id={frame.Id}, Timestamp={frame.Timestamp}");

                    var data = frameSource.GetFrameData(frame.Id, out var width, out var height, out var channels);
                    Console.WriteLine($"  Size: {width}x{height}x{channels}, Data Length: {data.Length} bytes");
                    
                    // Process the frame data here (e.g., run vision model)
                    // The frame.Id can be used to correlate results
                }
                catch (InvalidOperationException ex) when (ex.Message.Contains("No more frames"))
                {
                    Console.WriteLine("No more frames available");
                    break;
                }
            }
        }

        static async Task ProcessMultipleSources()
        {
            Console.WriteLine("\nProcessing multiple concurrent frame sources...");

            using var source1 = new ScreenshotFrameSource(@"C:\Screenshots\Camera1");
            using var source2 = new ScreenshotFrameSource(@"C:\Screenshots\Camera2");
            using var source3 = new ScreenshotFrameSource(@"C:\Screenshots\Camera3");

            var tasks = new[]
            {
                ProcessFramesFromSource(source1, "Camera1"),
                ProcessFramesFromSource(source2, "Camera2"),
                ProcessFramesFromSource(source3, "Camera3")
            };

            await Task.WhenAll(tasks);
        }

        static async Task ProcessFramesFromSource(IFrameSource frameSource, string sourceName)
        {
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    using var frame = await frameSource.GetNextFrameAsync();
                    Console.WriteLine($"[{sourceName}] Frame {i}: Id={frame.Id}, Timestamp={frame.Timestamp}");
                    
                    await Task.Delay(100);
                }
                catch (InvalidOperationException)
                {
                    break;
                }
            }
        }
    }
}
