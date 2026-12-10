using System;
using System.Collections.Generic;
using System.IO;

namespace Lachee.Discord.Control
{
    /// <summary>
    /// A pipe that Discord may be listening on.
    /// </summary>
    internal struct PipeCandidate
    {
        public readonly int Index;
        public readonly string Path;

        public PipeCandidate(int index, string path)
        {
            Index = index;
            Path = path;
        }
    }

    /// <summary>
    /// Lists the pipes Discord may be listening on, in the order they should be tried.
    /// <para>On Unix, the socket lives in a temporary directory, possibly inside the folder of a
    /// sandboxed install (Flatpak, Snap), like <c>DiscordRPC.IO.PipeLocation</c> does.</para>
    /// </summary>
    internal static class DiscordPipeLocator
    {
        public const int PIPE_COUNT = 10;

        private const string PIPE_PREFIX = "discord-ipc-";
        private const string DEFAULT_TEMP_DIRECTORY = "/tmp";

        private static readonly string[] TempDirectoryVariables =
        {
            "XDG_RUNTIME_DIR", "TMPDIR", "TMP", "TEMP"
        };

        private static readonly string[] UnixInstallFolders =
        {
            "",                         // Regular install
            "app/com.discordapp.Discord", // Flatpak
            "snap.discord",             // Snap
        };

        /// <summary>
        /// Gets the candidate pipes for the given pipe index.
        /// </summary>
        /// <param name="pipe">Index of the pipe, or a negative value for every pipe.</param>
        public static IEnumerable<PipeCandidate> GetCandidates(int pipe)
        {
            int first = pipe < 0 ? 0 : pipe;
            int last = pipe < 0 ? PIPE_COUNT - 1 : pipe;

            for (int index = first; index <= last; index++)
            {
                foreach (string path in GetPaths(index))
                    yield return new PipeCandidate(index, path);
            }
        }

        private static IEnumerable<string> GetPaths(int index)
        {
            string name = PIPE_PREFIX + index;
            if (!IsUnix())
                return new[] { name };

            return GetUnixPaths(name);
        }

        private static IEnumerable<string> GetUnixPaths(string name)
        {
            foreach (string directory in GetTempDirectories())
            {
                foreach (string installFolder in UnixInstallFolders)
                    yield return Path.Combine(Path.Combine(directory, installFolder), name);
            }
        }

        private static IEnumerable<string> GetTempDirectories()
        {
            var directories = new List<string>();
            foreach (string variable in TempDirectoryVariables)
                AddDistinct(directories, Environment.GetEnvironmentVariable(variable));

            AddDistinct(directories, DEFAULT_TEMP_DIRECTORY);
            return directories;
        }

        private static void AddDistinct(List<string> directories, string directory)
        {
            if (!string.IsNullOrEmpty(directory) && !directories.Contains(directory))
                directories.Add(directory);
        }

        private static bool IsUnix()
        {
            PlatformID platform = Environment.OSVersion.Platform;
            return platform == PlatformID.Unix || platform == PlatformID.MacOSX;
        }
    }
}
