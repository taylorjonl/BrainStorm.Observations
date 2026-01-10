using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;

namespace BrainStorm.Observations
{
    public interface IFrame : IDisposable
    {
        Guid Id { get; }
        TimeSpan Timestamp { get; }
    }

    public interface IFrameSource : IDisposable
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

        public abstract void Dispose();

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
                GC.SuppressFinalize(this);
            }
        }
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
        SourceClosed = -4,
        FramesFileNotFound = -5,
        InvalidFolderPath = -6,
        FrameFileNotFound = -7,
        InvalidGuidFormat = -8,
        UnknownError = -99
    }

    public enum ScreenId
    {
        Unknown = 0,
        Splash = 1,
        Loading = 2,
        CharacterSelect = 3
    }

    public sealed record ScreenClassifierResult(ScreenId Screen, float Confidence);

    public interface IScreenClassifier
    {
        ValueTask<ScreenClassifierResult> ClassifyAsync(IFrame frame, CancellationToken cancellationToken = default);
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
        internal IntPtr nativeHandle;
        private bool disposed = false;

        public ScreenshotFrameSource(string folderPath)
        {
            var result = NativeMethods.CreateScreenshotFrameSource(
                folderPath,
                out nativeHandle);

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

        protected override Guid GetNextFrameNative()
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(ScreenshotFrameSource));

            var result = NativeMethods.GetNextFrame(nativeHandle, out var nativeGuid);
            
            if (result == ResultCode.SourceClosed)
            {
                throw new InvalidOperationException("Frame source is no longer available");
            }

            if (result != ResultCode.Success)
            {
                throw new InvalidOperationException($"Failed to get next frame: {result}");
            }

            return nativeGuid.ToGuid();
        }

        protected override void DisposeFrameNative(Guid frameId)
        {
            if (!disposed && nativeHandle != IntPtr.Zero)
            {
                var nativeGuid = NativeGuid.FromGuid(frameId);
                NativeMethods.DisposeFrame(nativeHandle, ref nativeGuid);
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!disposed)
            {
                if (nativeHandle != IntPtr.Zero)
                {
                    NativeMethods.DestroyFrameSource(nativeHandle);
                    nativeHandle = IntPtr.Zero;
                }
                disposed = true;
            }
        }

        public override void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        ~ScreenshotFrameSource()
        {
            Dispose(false);
        }
    }

    public class ScreenClassifier : IScreenClassifier
    {
        private readonly IntPtr frameSourceHandle;

        public ScreenClassifier(ScreenshotFrameSource frameSource)
        {
            if (frameSource == null)
                throw new ArgumentNullException(nameof(frameSource));

            this.frameSourceHandle = frameSource.nativeHandle;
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

        public async ValueTask<ScreenClassifierResult> ClassifyAsync(IFrame frame, CancellationToken cancellationToken = default)
        {
            if (frame == null)
                throw new ArgumentNullException(nameof(frame));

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
}
