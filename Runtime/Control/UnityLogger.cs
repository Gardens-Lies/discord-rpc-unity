using UnityEngine;
using DiscordRPC.Logging;

namespace Lachee.Discord.Control
{
    /// <summary>
    /// This is a bridge between the Discord IPC logging and Unity Logging. Useful for debugging errors within the pipe.
    /// </summary>
    public sealed class UnityLogger : DiscordRPC.Logging.ILogger
    {
        private const string PREFIX = "<IPC> ";
        private const string TRACE_PREFIX = "<IPC TRACE> ";

        public LogLevel Level { get; set; }

        public void Trace(string message, params object[] args)
        {
            if (Level > LogLevel.Trace) return;
            Debug.Log(TRACE_PREFIX + LogFormatter.Format(message, args));
        }

        public void Info(string message, params object[] args)
        {
            if (Level > LogLevel.Info) return;
            Debug.Log(PREFIX + LogFormatter.Format(message, args));
        }

        public void Warning(string message, params object[] args)
        {
            if (Level > LogLevel.Warning) return;
            Debug.LogWarning(PREFIX + LogFormatter.Format(message, args));
        }

        public void Error(string message, params object[] args)
        {
            if (Level > LogLevel.Error) return;
            Debug.LogError(PREFIX + LogFormatter.Format(message, args));
        }
    }
}
