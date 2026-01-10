using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BrainStorm.Observations
{
    public record Observation(Guid Id, TimeSpan Timestamp);

    public record ScreenObservation(Guid Id, TimeSpan Timestamp, ScreenId screen, float Confidence) : Observation(Id, Timestamp);

    public record UserInterfaceObservation(Guid Id, TimeSpan Timestamp) : Observation(Id, Timestamp);

    public record ObservationResult(TimeSpan Timestamp, IEnumerable<Observation> Observations);

    [Flags]
    public enum ObservationKind
    {
        Screen        = 1 << 0, // coarse state: login, stash, menu, etc.
        UserInterface = 1 << 1, // buttons, lists, slots, tabs, sliders
        WorldObjects  = 1 << 2, // enemies, portals, items in world
    }

    public interface IObservationSource
    {
        ValueTask<ObservationResult> ObserveAsync(ObservationKind kinds, CancellationToken cancellationToken = default);
    }

    public class ObservationSource : IObservationSource
    {
        private readonly Stopwatch stopwatch = Stopwatch.StartNew();
        private readonly IObservationPipeline[] pipelines;
        private readonly IFrameSource frameSource;

        public ObservationSource(IFrameSource frameSource, IEnumerable<IObservationPipeline> pipelines)
        {
            this.frameSource = frameSource;
            this.pipelines = pipelines as IObservationPipeline[] ?? pipelines.ToArray();
        }

        public async ValueTask<ObservationResult> ObserveAsync(ObservationKind kinds, CancellationToken cancellationToken = default)
        {
            using (var frame = await this.frameSource.GetNextFrameAsync(cancellationToken))
            {
                if (frame == null)
                {
                    return new ObservationResult(stopwatch.Elapsed, []);
                }
                List<Observation> observations = new List<Observation>();
                foreach (var pipeline in this.pipelines.Where(x => kinds.HasFlag(x.Kind)))
                {
                    observations.Add(await pipeline.RunAsync(frame, cancellationToken));
                }
                return new ObservationResult(stopwatch.Elapsed, observations);
            }
        }
    }

    public interface IObservationPipeline
    {
        ObservationKind Kind { get; }

        ValueTask<Observation> RunAsync(IFrame frame, CancellationToken cancellationToken = default);
    }

    public interface IFrame : IDisposable
    {
        Guid Id { get; }
        TimeSpan Timestamp { get; }
    }

    public interface IFrameSource
    {
        ValueTask<IFrame> GetNextFrameAsync(CancellationToken cancellationToken = default);
    }

    public abstract class FrameSourceBase : IFrameSource
    {
        private readonly Stopwatch stopwatch = Stopwatch.StartNew();

        public async ValueTask<IFrame> GetNextFrameAsync(CancellationToken cancellationToken = default)
        {
            return new Frame(this)
            {
                Id = GetNextNativeFrame(),
                Timestamp = stopwatch.Elapsed
            };
        }

        protected abstract Guid GetNextNativeFrame();
        protected abstract void DisposeNativeFrame(Guid frameId);

        private sealed class Frame : IFrame
        {
            private readonly FrameSourceBase frameSource;

            public Frame(FrameSourceBase frameSource)
            {
                this.frameSource = frameSource;
            }

            ~Frame()
            {
                Dispose();
            }

            public Guid Id { get; init; } = Guid.CreateVersion7();
            public TimeSpan Timestamp { get; init; }

            public void Dispose()
            {
                this.frameSource.DisposeNativeFrame(this.Id);
            }
        }
    }

    public class DummyFrameSource : FrameSourceBase
    {
        protected override Guid GetNextNativeFrame() => Guid.CreateVersion7();
        protected override void DisposeNativeFrame(Guid frameId) { }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeGuid
    {
        public uint Data1;
        public ushort Data2;
        public ushort Data3;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] Data4;

        public static NativeGuid FromGuid(Guid guid)
        {
            var bytes = guid.ToByteArray();
            var nativeGuid = new NativeGuid
            {
                Data1 = BitConverter.ToUInt32(bytes, 0),
                Data2 = BitConverter.ToUInt16(bytes, 4),
                Data3 = BitConverter.ToUInt16(bytes, 6),
                Data4 = new byte[8]
            };
            Array.Copy(bytes, 8, nativeGuid.Data4, 0, 8);
            return nativeGuid;
        }

        public Guid ToGuid()
        {
            var bytes = new byte[16];
            BitConverter.GetBytes(Data1).CopyTo(bytes, 0);
            BitConverter.GetBytes(Data2).CopyTo(bytes, 4);
            BitConverter.GetBytes(Data3).CopyTo(bytes, 6);
            Data4.CopyTo(bytes, 8);
            return new Guid(bytes);
        }
    }

    internal enum ResultCode : int
    {
        Success = 0,
        InvalidHandle = -1,
        InvalidParameter = -2,
        FrameNotFound = -3,
        FramesSourceClosed = -4,
        FramesFileNotFound = -5,
        InvalidFolderPath = -6,
        FrameFileNotFound = -7,
        InvalidGuidFormat = -8,
        UnknownError = -99
    }

    internal static class NativeMethods
    {
        private const string DllName = "BrainStorm.Observations.Library.dll";

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern ResultCode CreateScreenshotFrameSource(
            [MarshalAs(UnmanagedType.LPStr)] string folderPath,
            out IntPtr outHandle);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern ResultCode DestroyFrameSource(IntPtr handle);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern ResultCode GetNextFrame(
            IntPtr sourceHandle,
            out NativeGuid outFrameId);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern ResultCode DisposeFrame(
            IntPtr sourceHandle,
            ref NativeGuid frameId);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern ResultCode TrainScreenClassifier(
            [MarshalAs(UnmanagedType.LPStr)] string referenceFolder);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern ResultCode ClassifyScreen(
            IntPtr sourceHandle,
            ref NativeGuid frameId,
            out ScreenId outScreenId,
            out float outConfidence);

        [DllImport(DllName, CallingConvention = CallingConvention.StdCall)]
        public static extern void ClearScreenClassifierTraining();
    }

    public class ScreenshotFrameSource : FrameSourceBase
    {
        internal readonly IntPtr nativeHandle;

        public ScreenshotFrameSource(string folderPath)
        {
            var result = NativeMethods.CreateScreenshotFrameSource(folderPath, out nativeHandle);
            if (result != ResultCode.Success)
            {
                var message = result switch
                {
                    ResultCode.InvalidFolderPath => $"Folder path does not exist or is not a directory: {folderPath}",
                    ResultCode.FramesFileNotFound => $"frames.txt file not found in folder: {folderPath}",
                    ResultCode.FrameFileNotFound => "One or more JPG files listed in frames.txt are missing",
                    ResultCode.InvalidGuidFormat => "frames.txt contains invalid GUID format",
                    ResultCode.InvalidParameter => "Invalid parameter provided",
                    _ => $"Failed to create screenshot frame source: {result}"
                };
                throw new InvalidOperationException(message);
            }
        }

        protected override Guid GetNextNativeFrame()
        {
            var result = NativeMethods.GetNextFrame(nativeHandle, out var nativeGuid);
            if (result != ResultCode.Success)
            {
                throw new InvalidOperationException($"Failed to get next frame: {result}");
            }
            return nativeGuid.ToGuid();
        }

        protected override void DisposeNativeFrame(Guid frameId)
        {
            var nativeGuid = NativeGuid.FromGuid(frameId);
            NativeMethods.DisposeFrame(nativeHandle, ref nativeGuid);
        }
    }

    public enum ModelId
    {
        ScreenClassifier,
        UserInterfaceElementDetector,
        WorldObjectDetector,
    }

    public interface IModelRunner<TOutput>
    {
        ValueTask<TOutput> RunAsync(IFrame frame, CancellationToken cancellationToken = default);
    }

    public enum ScreenId
    {
        Unknown,
        Splash,
        Loading,
        CharacterSelect,
    }

    public sealed record ScreenClassifierResult(ScreenId Screen, float Confidence);

    public interface IScreenClassifier
    {
        ValueTask<ScreenClassifierResult> RunAsync(IFrame frame, CancellationToken cancellationToken = default);
    }


    public class ScreenClassifier : IScreenClassifier
    {
        private readonly IntPtr frameSourceHandle;

        public ScreenClassifier(IFrameSource frameSource)
        {
            ArgumentNullException.ThrowIfNull(frameSource);

            var screenshotFrameSource = frameSource as ScreenshotFrameSource;
            if (screenshotFrameSource == null)
            {
                throw new ArgumentException("Frame source must be of type ScreenshotFrameSource", nameof(frameSource));
            }
            this.frameSourceHandle = screenshotFrameSource.nativeHandle;
        }

        public static void Train(string referenceFolder)
        {
            var result = NativeMethods.TrainScreenClassifier(referenceFolder);

            if (result != ResultCode.Success)
            {
                var message = result switch
                {
                    ResultCode.InvalidFolderPath => $"Reference folder does not exist or is not a directory: {referenceFolder}",
                    ResultCode.FrameFileNotFound => "No valid reference images found (splash.jpg, login.jpg)",
                    ResultCode.InvalidParameter => "Invalid parameter provided",
                    _ => $"Failed to train screen classifier: {result}"
                };
                throw new InvalidOperationException(message);
            }
        }

        public static void ClearTraining()
        {
            NativeMethods.ClearScreenClassifierTraining();
        }

        public async ValueTask<ScreenClassifierResult> RunAsync(IFrame frame, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(frame);

            cancellationToken.ThrowIfCancellationRequested();

            return await Task.Run(() =>
            {
                var nativeGuid = NativeGuid.FromGuid(frame.Id);
                var result = NativeMethods.ClassifyScreen(
                    frameSourceHandle,
                    ref nativeGuid,
                    out var screenId,
                    out var confidence);

                if (result != ResultCode.Success)
                {
                    throw new InvalidOperationException($"Failed to classify screen: {result}");
                }

                return new ScreenClassifierResult(screenId, confidence);
            }, cancellationToken);
        }
    }

    public class ScreenObservationPipeline : IObservationPipeline
    {
        private readonly IScreenClassifier screenClassifier;
        public ScreenObservationPipeline(IScreenClassifier screenClassifier)
        {
            this.screenClassifier = screenClassifier;
        }
        public ObservationKind Kind => ObservationKind.Screen;
        public async ValueTask<Observation> RunAsync(IFrame frame, CancellationToken cancellationToken = default)
        {
            var result = await this.screenClassifier.RunAsync(frame, cancellationToken);
            return new ScreenObservation(frame.Id, frame.Timestamp, result.Screen, result.Confidence);
        }
    }

    public enum UserInterfaceElementType
    {
        Button,
        List,
        Slot,
        Tab,
        Slider,
    }

    public sealed record Rectangle(float X, float Y, float Width, float Height);
    public sealed record UserInterfaceElement(UserInterfaceElementType Type, Rectangle Bounds, float Confidence);

    public sealed record UserInterfaceElementDetectorResult(UserInterfaceElement[] Elements);

    public class UserInterfaceElementDetector : IModelRunner<UserInterfaceElementDetectorResult>
    {
        public ValueTask<UserInterfaceElementDetectorResult> RunAsync(IFrame frame, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }

    public class ApplicationHostedService : BackgroundService
    {
        private readonly IObservationSource observationSource;
        private readonly IScreenClassifier screenClassifier;

        public ApplicationHostedService(IObservationSource observationSource, IScreenClassifier screenClassifier)
        {
            this.observationSource = observationSource;
            this.screenClassifier = screenClassifier;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Console.WriteLine("Application started with dependency injection!");

            ScreenClassifier.Train(@"C:\Temp\Screens");

            var observations = await this.observationSource.ObserveAsync(ObservationKind.Screen, stoppingToken);
            while (observations != null)
            {
                observations = await this.observationSource.ObserveAsync(ObservationKind.Screen, stoppingToken);
                //await Task.Delay(1000, stoppingToken);
            }

            await Task.CompletedTask;
        }
    }

    internal class Program
    {
        static async Task Main(string[] args)
        {
            var host = Host.CreateDefaultBuilder(args)
                .ConfigureServices((context, services) =>
                {
                    services.AddSingleton<IFrameSource>(new ScreenshotFrameSource(@"C:\Temp\Screenshots"));
                    services.AddSingleton<IObservationPipeline, ScreenObservationPipeline>();
                    services.AddSingleton<IObservationSource, ObservationSource>();
                    services.AddSingleton<IScreenClassifier, ScreenClassifier>();
                    services.AddSingleton<IModelRunner<UserInterfaceElementDetectorResult>, UserInterfaceElementDetector>();
                    services.AddHostedService<ApplicationHostedService>();
                })
                .Build();

            await host.RunAsync();
        }
    }
}
