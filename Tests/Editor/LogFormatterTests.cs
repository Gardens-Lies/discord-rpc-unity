using Lachee.Discord.Control;
using NUnit.Framework;

namespace Lachee.Discord.Tests
{
    public sealed class LogFormatterTests
    {
        [Test]
        public void Format_WithArguments_FormatsTheMessage()
        {
            string text = LogFormatter.Format("Read {0} bytes", new object[] { 3 });

            Assert.AreEqual("Read 3 bytes", text);
        }

        [Test]
        public void Format_WithoutArguments_KeepsBraces()
        {
            Assert.AreEqual("{\"v\":1}", LogFormatter.Format("{\"v\":1}", new object[0]));
        }

        [Test]
        public void Format_WithInvalidFormatString_ReturnsTheRawMessage()
        {
            Assert.AreEqual("Data: {oops", LogFormatter.Format("Data: {oops", new object[] { 1 }));
        }

        [Test]
        public void Format_WithNullMessage_ReturnsEmpty()
        {
            Assert.AreEqual(string.Empty, LogFormatter.Format(null, null));
        }
    }
}
