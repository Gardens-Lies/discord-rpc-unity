using Lachee.Discord.Control;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Lachee.Discord.Tests
{
    public sealed class DiscordPipeLocatorTests
    {
        private static bool IsUnix
        {
            get
            {
                PlatformID platform = Environment.OSVersion.Platform;
                return platform == PlatformID.Unix || platform == PlatformID.MacOSX;
            }
        }

        [Test]
        public void GetCandidates_ForEveryPipe_ListsIndexesZeroToNineInOrder()
        {
            List<int> indexes = DiscordPipeLocator.GetCandidates(-1)
                .Select(c => c.Index)
                .Distinct()
                .ToList();

            CollectionAssert.AreEqual(Enumerable.Range(0, DiscordPipeLocator.PIPE_COUNT), indexes);
        }

        [Test]
        public void GetCandidates_ForOnePipe_ListsOnlyThatPipe()
        {
            List<PipeCandidate> candidates = DiscordPipeLocator.GetCandidates(3).ToList();

            Assert.IsNotEmpty(candidates);
            Assert.IsTrue(candidates.All(c => c.Index == 3 && c.Path.EndsWith("discord-ipc-3")));
        }

        [Test]
        public void GetCandidates_OnWindows_UsesThePipeName()
        {
            if (IsUnix) Assert.Ignore("Windows only.");

            CollectionAssert.AreEqual(new[] { "discord-ipc-0" },
                DiscordPipeLocator.GetCandidates(0).Select(c => c.Path));
        }

        [Test]
        public void GetCandidates_OnUnix_IncludesFlatpakAndSnapInstalls()
        {
            if (!IsUnix) Assert.Ignore("Unix only.");

            List<string> paths = DiscordPipeLocator.GetCandidates(0).Select(c => c.Path).ToList();

            Assert.IsTrue(paths.Any(p => p.Contains("app/com.discordapp.Discord/discord-ipc-0")));
            Assert.IsTrue(paths.Any(p => p.Contains("snap.discord/discord-ipc-0")));
            Assert.Contains("/tmp/discord-ipc-0", paths);
            CollectionAssert.AllItemsAreUnique(paths);
        }
    }
}
