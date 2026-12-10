using DiscordRPC.IO;
using Lachee.Discord.Control;
using NUnit.Framework;
using System;
using System.IO;
using System.Text;

namespace Lachee.Discord.Tests
{
    public sealed class PipeFrameBufferTests
    {
        [Test]
        public void TryRead_WithoutCompleteHeader_ReturnsFalse()
        {
            var buffer = new PipeFrameBuffer();
            buffer.Append(new byte[] { 1, 0, 0 }, 3);

            PipeFrame frame;
            Assert.IsFalse(buffer.TryRead(out frame));
            Assert.AreEqual(3, buffer.Count);
        }

        [Test]
        public void TryRead_WithSeveralFramesInOneRead_ReturnsEachFrame()
        {
            var buffer = new PipeFrameBuffer();
            byte[] bytes = Concat(Encode(Opcode.Frame, "first"), Encode(Opcode.Ping, "second"));
            buffer.Append(bytes, bytes.Length);

            AssertNextFrame(buffer, Opcode.Frame, "first");
            AssertNextFrame(buffer, Opcode.Ping, "second");
            Assert.AreEqual(0, buffer.Count);
        }

        [Test]
        public void TryRead_WithFrameSplitAcrossReads_WaitsForTheWholeFrame()
        {
            var buffer = new PipeFrameBuffer();
            byte[] bytes = Encode(Opcode.Frame, "split payload");
            buffer.Append(bytes, 10);

            PipeFrame frame;
            Assert.IsFalse(buffer.TryRead(out frame));

            buffer.Append(Slice(bytes, 10), bytes.Length - 10);
            AssertNextFrame(buffer, Opcode.Frame, "split payload");
        }

        [Test]
        public void TryRead_WithFrameLargerThanInitialCapacity_ReturnsIt()
        {
            var buffer = new PipeFrameBuffer();
            string payload = new string('x', PipeFrame.MAX_SIZE * 2);
            byte[] bytes = Encode(Opcode.Frame, payload);
            buffer.Append(bytes, bytes.Length);

            AssertNextFrame(buffer, Opcode.Frame, payload);
        }

        [Test]
        public void TryRead_WithAbsurdLength_ThrowsInvalidDataException()
        {
            var buffer = new PipeFrameBuffer();
            byte[] header = Concat(BitConverter.GetBytes(1u), BitConverter.GetBytes(uint.MaxValue));
            buffer.Append(header, header.Length);

            PipeFrame frame;
            Assert.Throws<InvalidDataException>(() => buffer.TryRead(out frame));
        }

        [Test]
        public void Clear_DropsPendingBytes()
        {
            var buffer = new PipeFrameBuffer();
            byte[] bytes = Encode(Opcode.Frame, "dropped");
            buffer.Append(bytes, bytes.Length);

            buffer.Clear();

            PipeFrame frame;
            Assert.IsFalse(buffer.TryRead(out frame));
        }

        private static void AssertNextFrame(PipeFrameBuffer buffer, Opcode opcode, string message)
        {
            PipeFrame frame;
            Assert.IsTrue(buffer.TryRead(out frame));
            Assert.AreEqual(opcode, frame.Opcode);
            Assert.AreEqual(message, frame.Message);
        }

        private static byte[] Encode(Opcode opcode, string message)
        {
            var frame = new PipeFrame { Opcode = opcode, Data = Encoding.UTF8.GetBytes(message) };
            using (var stream = new MemoryStream())
            {
                frame.WriteStream(stream);
                return stream.ToArray();
            }
        }

        private static byte[] Concat(byte[] first, byte[] second)
        {
            var result = new byte[first.Length + second.Length];
            Buffer.BlockCopy(first, 0, result, 0, first.Length);
            Buffer.BlockCopy(second, 0, result, first.Length, second.Length);
            return result;
        }

        private static byte[] Slice(byte[] bytes, int start)
        {
            var result = new byte[bytes.Length - start];
            Buffer.BlockCopy(bytes, start, result, 0, result.Length);
            return result;
        }
    }
}
