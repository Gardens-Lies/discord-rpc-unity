using DiscordRPC.Logging;
using Lachee.Discord.Control;
using NUnit.Framework;
using System;
using System.Collections.Generic;

namespace Lachee.Discord.Tests
{
    public sealed class RepeatFilterLoggerTests
    {
        private RecordingLogger _output;
        private RepeatFilterLogger _logger;

        [SetUp]
        public void SetUp()
        {
            _output = new RecordingLogger { Level = LogLevel.Trace };
            _logger = new RepeatFilterLogger(_output);
        }

        [Test]
        public void Error_RepeatedConsecutively_IsWrittenOnceThenCountedAtPowersOfTen()
        {
            for (int i = 0; i < 1 + 100; i++)
                _logger.Error("Failed to connect for some reason.");

            CollectionAssert.AreEqual(new[]
            {
                "E Failed to connect for some reason.",
                "E Failed to connect for some reason. (repeated 10 more times)",
                "E Failed to connect for some reason. (repeated 100 more times)",
            }, _output.Lines);
        }

        [Test]
        public void AnotherMessage_FlushesTheUnreportedRepeats()
        {
            for (int i = 0; i < 4; i++)
                _logger.Error("failure");
            _logger.Info("connected");

            CollectionAssert.AreEqual(new[]
            {
                "E failure",
                "E failure (repeated 3 more times)",
                "I connected",
            }, _output.Lines);
        }

        [Test]
        public void SameTextAtAnotherLevel_IsNotARepeat()
        {
            _logger.Warning("message");
            _logger.Error("message");

            CollectionAssert.AreEqual(new[] { "W message", "E message" }, _output.Lines);
        }

        [Test]
        public void MessagesBelowTheLevel_AreDroppedAndDoNotBreakTheRepeat()
        {
            _output.Level = LogLevel.Error;
            _logger.Error("failure");
            _logger.Trace("waiting {0} ms", 500);
            _logger.Error("failure");

            CollectionAssert.AreEqual(new[] { "E failure" }, _output.Lines);
        }

        [Test]
        public void Arguments_AreFormattedOnceAndBracesKept()
        {
            _logger.Info("Read {0} bytes: {1}", 12, "{\"cmd\":\"DISPATCH\"}");

            string expected = "I Read 12 bytes: {\"cmd\":\"DISPATCH\"}";
            CollectionAssert.AreEqual(new[] { expected }, _output.Lines);
        }

        [Test]
        public void FailingOutput_DoesNotThrow()
        {
            _output.ThrowOnWrite = true;

            Assert.DoesNotThrow(() => _logger.Error("disk full"));
        }

        [Test]
        public void Level_IsTheLevelOfTheDecoratedLogger()
        {
            _logger.Level = LogLevel.Warning;

            Assert.AreEqual(LogLevel.Warning, _output.Level);
        }

        private sealed class RecordingLogger : ILogger
        {
            public readonly List<string> Lines = new List<string>();
            public bool ThrowOnWrite;

            public LogLevel Level { get; set; }

            public void Trace(string message, params object[] args) => Record("T", message, args);
            public void Info(string message, params object[] args) => Record("I", message, args);
            public void Warning(string message, params object[] args) => Record("W", message, args);
            public void Error(string message, params object[] args) => Record("E", message, args);

            private void Record(string level, string message, object[] args)
            {
                if (ThrowOnWrite) throw new UnauthorizedAccessException("read-only log file");
                Assert.AreEqual(0, args.Length, "The decorator forwards formatted text only.");
                Lines.Add(level + " " + message);
            }
        }
    }
}
