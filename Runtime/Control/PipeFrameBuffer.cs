using DiscordRPC.IO;
using System;
using System.IO;

namespace Lachee.Discord.Control
{
    /// <summary>
    /// Accumulates the bytes read from the pipe and cuts them into frames.
    /// <para>A single read can hold several frames, or only part of one: each frame is
    /// returned once complete, none is lost.</para>
    /// </summary>
    internal sealed class PipeFrameBuffer
    {
        // Opcode (uint32) followed by the length of the payload (uint32).
        private const int HEADER_SIZE = 8;

        // Far above any Discord payload: a larger length means the stream is corrupted.
        private const uint MAX_PAYLOAD_SIZE = 1024 * 1024;

        private byte[] _bytes = new byte[PipeFrame.MAX_SIZE];
        private int _count;

        /// <summary>
        /// Number of bytes waiting to be read.
        /// </summary>
        public int Count { get { return _count; } }

        /// <summary>
        /// Adds bytes read from the pipe.
        /// </summary>
        public void Append(byte[] source, int length)
        {
            EnsureCapacity(_count + length);
            Buffer.BlockCopy(source, 0, _bytes, _count, length);
            _count += length;
        }

        /// <summary>
        /// Extracts the next complete frame, if any.
        /// </summary>
        /// <exception cref="InvalidDataException">The bytes are not a valid frame.</exception>
        public bool TryRead(out PipeFrame frame)
        {
            frame = default(PipeFrame);
            if (_count < HEADER_SIZE)
                return false;

            uint payloadSize = BitConverter.ToUInt32(_bytes, 4);
            if (payloadSize > MAX_PAYLOAD_SIZE)
                throw new InvalidDataException("Invalid frame length: " + payloadSize);

            int frameSize = HEADER_SIZE + (int)payloadSize;
            if (_count < frameSize)
                return false;

            frame = CreateFrame((int)payloadSize);
            Consume(frameSize);
            return true;
        }

        /// <summary>
        /// Drops every pending byte, for instance when the pipe is closed.
        /// </summary>
        public void Clear()
        {
            _count = 0;
        }

        private PipeFrame CreateFrame(int payloadSize)
        {
            var payload = new byte[payloadSize];
            Buffer.BlockCopy(_bytes, HEADER_SIZE, payload, 0, payloadSize);
            return new PipeFrame
            {
                Opcode = (Opcode)BitConverter.ToUInt32(_bytes, 0),
                Data = payload
            };
        }

        private void Consume(int length)
        {
            _count -= length;
            Buffer.BlockCopy(_bytes, length, _bytes, 0, _count);
        }

        private void EnsureCapacity(int capacity)
        {
            if (capacity <= _bytes.Length)
                return;

            Array.Resize(ref _bytes, Math.Max(capacity, _bytes.Length * 2));
        }
    }
}
