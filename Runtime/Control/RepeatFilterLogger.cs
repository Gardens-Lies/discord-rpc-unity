using DiscordRPC.Logging;
using System;

namespace Lachee.Discord.Control
{
    /// <summary>
    /// Logger decorator that collapses consecutive identical messages and never throws.
    /// <para>While Discord is closed, the IPC thread retries forever and logs the same failure
    /// each time. Only the first occurrence is written, then a count at 10, 100, 1000... repeats
    /// and when another message arrives.</para>
    /// </summary>
    internal sealed class RepeatFilterLogger : ILogger
    {
        private const int SUMMARY_FACTOR = 10;

        private readonly ILogger _inner;
        private readonly object _sync = new object();

        private LogLevel _lastLevel;
        private string _lastMessage;
        private int _repeats;
        private int _reportedRepeats;
        private int _nextSummary = SUMMARY_FACTOR;

        public RepeatFilterLogger(ILogger inner)
        {
            if (inner == null) throw new ArgumentNullException("inner");
            _inner = inner;
        }

        public LogLevel Level
        {
            get { return _inner.Level; }
            set { _inner.Level = value; }
        }

        public void Trace(string message, params object[] args)
        {
            Log(LogLevel.Trace, message, args);
        }

        public void Info(string message, params object[] args)
        {
            Log(LogLevel.Info, message, args);
        }

        public void Warning(string message, params object[] args)
        {
            Log(LogLevel.Warning, message, args);
        }

        public void Error(string message, params object[] args)
        {
            Log(LogLevel.Error, message, args);
        }

        private void Log(LogLevel level, string message, object[] args)
        {
            if (level < Level)
                return;

            string text = LogFormatter.Format(message, args);
            lock (_sync)
            {
                if (level == _lastLevel && text == _lastMessage)
                {
                    CountRepeat();
                    return;
                }

                FlushRepeats();
                StartSequence(level, text);
                Write(level, text);
            }
        }

        private void CountRepeat()
        {
            _repeats++;
            if (_repeats < _nextSummary)
                return;

            WriteRepeatSummary();
            _nextSummary *= SUMMARY_FACTOR;
        }

        private void FlushRepeats()
        {
            if (_repeats > _reportedRepeats)
                WriteRepeatSummary();
        }

        private void StartSequence(LogLevel level, string text)
        {
            _lastLevel = level;
            _lastMessage = text;
            _repeats = 0;
            _reportedRepeats = 0;
            _nextSummary = SUMMARY_FACTOR;
        }

        private void WriteRepeatSummary()
        {
            _reportedRepeats = _repeats;
            Write(_lastLevel, _lastMessage + " (repeated " + _repeats + " more times)");
        }

        // The text is already formatted: it goes out without arguments, so braces stay as is.
        private void Write(LogLevel level, string text)
        {
            try
            {
                WriteToInner(level, text);
            }
            catch (Exception)
            {
                // A failing output (locked or read-only log file...) must not kill the IPC thread.
            }
        }

        private void WriteToInner(LogLevel level, string text)
        {
            switch (level)
            {
                case LogLevel.Trace: _inner.Trace(text); break;
                case LogLevel.Info: _inner.Info(text); break;
                case LogLevel.Warning: _inner.Warning(text); break;
                default: _inner.Error(text); break;
            }
        }
    }
}
