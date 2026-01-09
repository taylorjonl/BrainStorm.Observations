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
        NoMoreFrames = -4,
        UnknownError = -5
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
        public static extern ResultCode GetFrameData(
            IntPtr sourceHandle,
            ref NativeGuid frameId,
            out IntPtr outData,
            out int outWidth,
            out int outHeight,
            out int outChannels);
    }

    public class ScreenshotFrameSource : FrameSourceBase
    {
        private IntPtr nativeHandle;
        private bool disposed = false;

        public ScreenshotFrameSource(string folderPath)
        {
            var result = NativeMethods.CreateScreenshotFrameSource(
                folderPath,
                out nativeHandle);

            if (result != ResultCode.Success)
            {
                throw new InvalidOperationException($"Failed to create screenshot frame source: {result}");
            }
        }

        protected override Guid GetNextFrameNative()
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(ScreenshotFrameSource));

            var result = NativeMethods.GetNextFrame(nativeHandle, out var nativeGuid);
            
            if (result == ResultCode.NoMoreFrames)
            {
                throw new InvalidOperationException("No more frames available");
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

        public byte[] GetFrameData(Guid frameId, out int width, out int height, out int channels)
        {
            if (disposed)
                throw new ObjectDisposedException(nameof(ScreenshotFrameSource));

            var nativeGuid = NativeGuid.FromGuid(frameId);
            var result = NativeMethods.GetFrameData(
                nativeHandle,
                ref nativeGuid,
                out var dataPtr,
                out width,
                out height,
                out channels);

            if (result != ResultCode.Success)
            {
                throw new InvalidOperationException($"Failed to get frame data: {result}");
            }

            var dataSize = width * height * channels;
            var data = new byte[dataSize];
            Marshal.Copy(dataPtr, data, 0, dataSize);
            return data;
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
}
