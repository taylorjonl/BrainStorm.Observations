using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BrainStorm.Observations
{
    public record Observation(Guid Id, TimeSpan Timestamp);

    public record ScreenObservation(Guid Id, TimeSpan Timestamp) : Observation(Id, Timestamp);

    public record UserInterfaceObservation(Guid Id, TimeSpan Timestamp) : Observation(Id, Timestamp);

    public record ObservationResult(Guid Id, TimeSpan Timestamp, IEnumerable<Observation> Observations);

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
                List<Observation> observations = new List<Observation>();
                foreach (var pipeline in this.pipelines.Where(x => kinds.HasFlag(x.Kind)))
                {
                    observations.Add(await pipeline.RunAsync(frame, cancellationToken));
                }
                return new ObservationResult(frame.Id, frame.Timestamp, observations);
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
                Id = GetNextFrameNative(),
                Timestamp = stopwatch.Elapsed
            };
        }

        protected abstract Guid GetNextFrameNative();
        protected abstract void DisposeFrameNative(Guid frameId);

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
                this.frameSource.DisposeFrameNative(this.Id);
            }
        }
    }

    public class DummyFrameSource : FrameSourceBase
    {
        protected override Guid GetNextFrameNative() =>Guid.CreateVersion7();
        protected override void DisposeFrameNative(Guid frameId) { }
    }

    //public class FolderReplayFrameSource : IFrameSource
    //{
    //
    //}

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
        Login,
        MainMenu,
        Stash,
        Inventory,
        Map,
        InGame,
    }

    public sealed record ScreenClassifierResult(ScreenId Screen, float Confidence);

    public class ScreenClassifier : IModelRunner<ScreenClassifierResult>
    {
        public ValueTask<ScreenClassifierResult> RunAsync(IFrame frame, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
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

        public ApplicationHostedService(IObservationSource observationSource)
        {
            this.observationSource = observationSource;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Console.WriteLine("Application started with dependency injection!");

            var observations = await this.observationSource.ObserveAsync(ObservationKind.Screen, stoppingToken);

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
                    services.AddSingleton<IFrameSource, DummyFrameSource>();
                    services.AddSingleton<IObservationSource, ObservationSource>();
                    services.AddSingleton<IModelRunner<ScreenClassifierResult>, ScreenClassifier>();
                    services.AddSingleton<IModelRunner<UserInterfaceElementDetectorResult>, UserInterfaceElementDetector>();
                    services.AddHostedService<ApplicationHostedService>();
                })
                .Build();

            await host.RunAsync();
        }
    }
}
