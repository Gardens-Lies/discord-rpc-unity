#if (UNITY_WSA || UNITY_WSA_10_0 || UNITY_STANDALONE) && !DISABLE_DISCORD
using DiscordRPC.IO;
using DiscordRPC.Logging;
using System;
using Lachee.IO;
using Lachee.IO.Exceptions;

namespace Lachee.Discord.Control
{
    /// <summary>
    /// Pipe Client used to communicate with Discord.
    /// <para>No pipe failure escapes this class: a broken pipe is closed and reported as a failed
    /// read or write. The IPC thread then waits before reconnecting, instead of retrying at once
    /// and flooding the logs (issue #17).</para>
    /// </summary>
    public class UnityNamedPipe : INamedPipeClient
    {
        private const int MAX_PIPE = DiscordPipeLocator.PIPE_COUNT - 1;

        private readonly byte[] _buffer = new byte[PipeFrame.MAX_SIZE];
        private readonly PipeFrameBuffer _frames = new PipeFrameBuffer();
        private NamedPipeClientStream _stream;
        private bool _isNativeLibraryMissing;
        private volatile bool _isDisposed = false;

        public ILogger Logger { get; set; }
        public bool IsConnected { get { return _stream != null && _stream.IsConnected; } }
        public int ConnectedPipe { get; private set; }

        public UnityNamedPipe()
        {
            Logger = new NullLogger();
            ConnectedPipe = -1;
        }

        public bool Connect(int pipe)
        {
            ThrowIfDisposed();
            if (pipe > MAX_PIPE)
                throw new ArgumentOutOfRangeException("pipe", "Argument cannot be greater than 9");

            foreach (PipeCandidate candidate in DiscordPipeLocator.GetCandidates(pipe))
            {
                if (_isNativeLibraryMissing) return false;
                if (TryConnect(candidate)) return true;
            }

            Logger.Trace("No Discord pipe is open.");
            return false;
        }

        private bool TryConnect(PipeCandidate candidate)
        {
            Close();
            try
            {
                _stream = new NamedPipeClientStream(".", candidate.Path);
                _stream.Connect();
                ConnectedPipe = candidate.Index;
                Logger.Info("Connected to " + candidate.Path);
                return true;
            }
            catch (NamedPipeOpenException e)
            {
                // Expected while Discord is closed: nothing listens on this pipe.
                Logger.Trace("No pipe at {0} (error {1})", candidate.Path, e.ErrorCode);
            }
            catch (TypeLoadException e)
            {
                ReportMissingNativeLibrary(e);
            }
            catch (BadImageFormatException e)
            {
                ReportMissingNativeLibrary(e);
            }
            catch (Exception e)
            {
                Logger.Warning("Cannot connect to the Discord pipe: {0}", e.Message);
            }

            Close();
            ConnectedPipe = -1;
            return false;
        }

        // DllNotFoundException and EntryPointNotFoundException are TypeLoadExceptions;
        // BadImageFormatException means a library built for another architecture.
        private void ReportMissingNativeLibrary(Exception e)
        {
            _isNativeLibraryMissing = true;
            Logger.Error("The NativeNamedPipe library cannot be loaded ({0}): "
                + "Discord Rich Presence is unavailable on this platform.", e.GetType().Name);
        }

        public void Close()
        {
            _frames.Clear();
            if (_stream == null) return;

            Logger.Trace("Closing stream");
            _stream.Dispose();
            _stream = null;
        }

        public void Dispose()
        {
            if (_isDisposed) return;
            Logger.Trace("Disposing Stream");
            _isDisposed = true;
            Close();
        }

        public bool ReadFrame(out PipeFrame frame)
        {
            ThrowIfDisposed();
            frame = default(PipeFrame);
            if (!IsConnected) return false;

            try
            {
                if (_frames.TryRead(out frame)) return true;
                return Receive() && _frames.TryRead(out frame);
            }
            catch (Exception e)
            {
                ClosePipeAfterFailure("read from", e);
                return false;
            }
        }

        private bool Receive()
        {
            int length = _stream.Read(_buffer, 0, _buffer.Length);
            if (length <= 0) return false;

            Logger.Trace("Read {0} bytes", length);
            _frames.Append(_buffer, length);
            return true;
        }

        public bool WriteFrame(PipeFrame frame)
        {
            ThrowIfDisposed();
            if (!IsConnected)
            {
                Logger.Error("Failed to write frame because the stream is closed");
                return false;
            }

            try
            {
                Logger.Trace("Writing frame");
                frame.WriteStream(_stream);
                return true;
            }
            catch (Exception e)
            {
                ClosePipeAfterFailure("write to", e);
                return false;
            }
        }

        // Every exception is caught on purpose: one escaping to the IPC thread skips its
        // reconnection delay. Closing the pipe lets the thread reconnect after the delay.
        private void ClosePipeAfterFailure(string operation, Exception e)
        {
            Logger.Warning("Failed to {0} the Discord pipe, closing it. {1}: {2}",
                operation, e.GetType().Name, e.Message);
            Close();
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed) throw new ObjectDisposedException("NamedPipe");
        }
    }
}
#endif
