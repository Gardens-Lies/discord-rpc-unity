using System;

namespace Lachee.Discord.Control
{
    /// <summary>
    /// Formats the messages of <see cref="DiscordRPC.Logging.ILogger"/> without ever throwing.
    /// </summary>
    internal static class LogFormatter
    {
        /// <summary>
        /// Formats the message with its arguments. Keeps the raw message if it is not a valid
        /// format string: logging must not take the IPC thread down.
        /// </summary>
        public static string Format(string message, object[] args)
        {
            if (message == null)
                return string.Empty;

            if (args == null || args.Length == 0)
                return message;

            try
            {
                return string.Format(message, args);
            }
            catch (FormatException)
            {
                return message;
            }
        }
    }
}
