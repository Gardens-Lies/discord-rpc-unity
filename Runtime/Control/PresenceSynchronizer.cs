using DiscordRPC;

namespace Lachee.Discord.Control
{
    /// <summary>
    /// Sends the presence of a client again after it reconnected to Discord.
    /// </summary>
    internal static class PresenceSynchronizer
    {
        /// <summary>
        /// Discord forgets the presence of a closed connection, while the client skips a presence
        /// identical to its last one: on READY, it does not send it again by itself.
        /// </summary>
        public static void ResendCurrentPresence(DiscordRpcClient client)
        {
            bool skipIdenticalPresence = client.SkipIdenticalPresence;
            client.SkipIdenticalPresence = false;
            try
            {
                client.SetPresence(client.CurrentPresence);
            }
            finally
            {
                client.SkipIdenticalPresence = skipIdenticalPresence;
            }
        }
    }
}
