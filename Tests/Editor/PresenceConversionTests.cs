using NUnit.Framework;

namespace Lachee.Discord.Tests
{
    public sealed class PresenceConversionTests
    {
        [TestCase("1301266483762036736", 1301266483762036736UL)]
        [TestCase("mp:external/abc/https/example.com/image.png", 0UL)]
        [TestCase(null, 0UL)]
        [TestCase("", 0UL)]
        public void ParseSnowflake_ReadsTheImageIdsOfDiscordRpc16(string imageId, ulong expected)
        {
            Assert.AreEqual(expected, Presence.ParseSnowflake(imageId));
        }

        [Test]
        public void ToRichPresence_WithMembersLeftNullByCode_DoesNotThrow()
        {
            var presence = new Presence
            {
                state = "In Game",
                largeAsset = new Asset { image = "logo", tooltip = "Garden's Lies" },
                smallAsset = null,
                buttons = null,
                party = null,
                startTime = null,
            };

            DiscordRPC.RichPresence rich = presence.ToRichPresence();

            Assert.AreEqual("logo", rich.Assets.LargeImageKey);
            Assert.IsNull(rich.Assets.SmallImageKey);
            Assert.IsNull(rich.Buttons);
            Assert.IsNull(rich.Party);
        }

        [Test]
        public void Constructor_FromRichPresenceWithAssets_KeepsKeysAndTooltips()
        {
            var rich = new DiscordRPC.RichPresence
            {
                Details = "Complexe printanier",
                Assets = new DiscordRPC.Assets
                {
                    LargeImageKey = "logo",
                    LargeImageText = "Garden's Lies"
                },
            };

            var presence = new Presence(rich);

            Assert.AreEqual("Complexe printanier", presence.details);
            Assert.AreEqual("logo", presence.largeAsset.image);
            Assert.AreEqual("Garden's Lies", presence.largeAsset.tooltip);
            Assert.AreEqual(0UL, presence.largeAsset.snowflake);
        }
    }
}
