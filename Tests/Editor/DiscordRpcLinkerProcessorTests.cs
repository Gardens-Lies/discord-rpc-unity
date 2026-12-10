#if UNITY_2019_3_OR_NEWER
using DiscordRPC;
using Lachee.Discord.Editor;
using NUnit.Framework;
using System;
using System.IO;
using System.Xml;

namespace Lachee.Discord.Tests
{
    public sealed class DiscordRpcLinkerProcessorTests
    {
        private string _temporaryDirectory;
        private string _linkXmlPath;

        [SetUp]
        public void ChooseTemporaryPath()
        {
            _temporaryDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            _linkXmlPath = Path.Combine(_temporaryDirectory, "nested", "link.xml");
        }

        [TearDown]
        public void DeleteTemporaryDirectory()
        {
            if (Directory.Exists(_temporaryDirectory))
                Directory.Delete(_temporaryDirectory, true);
        }

        [Test]
        public void WriteLinkXml_CreatesMissingFoldersAndReturnsPath()
        {
            string path = DiscordRpcLinkerProcessor.WriteLinkXml(_linkXmlPath);

            Assert.AreEqual(_linkXmlPath, path);
            Assert.IsTrue(File.Exists(path));
        }

        [Test]
        public void WriteLinkXml_PreservesTheWholeDiscordRpcAssembly()
        {
            var document = new XmlDocument();
            document.Load(DiscordRpcLinkerProcessor.WriteLinkXml(_linkXmlPath));

            var assembly = (XmlElement)document.SelectSingleNode("/linker/assembly");
            string discordRpcName = typeof(DiscordRpcClient).Assembly.GetName().Name;
            Assert.AreEqual(discordRpcName, assembly.GetAttribute("fullname"));
            Assert.AreEqual("all", assembly.GetAttribute("preserve"));
        }

        [Test]
        public void WriteLinkXml_LeavesAnUpToDateFileUntouched()
        {
            DiscordRpcLinkerProcessor.WriteLinkXml(_linkXmlPath);
            var past = new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(_linkXmlPath, past);

            DiscordRpcLinkerProcessor.WriteLinkXml(_linkXmlPath);

            Assert.AreEqual(past, File.GetLastWriteTimeUtc(_linkXmlPath));
        }

        [Test]
        public void WriteLinkXml_RewritesAnOutdatedFile()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_linkXmlPath));
            File.WriteAllText(_linkXmlPath, "<linker />");

            DiscordRpcLinkerProcessor.WriteLinkXml(_linkXmlPath);

            string content = File.ReadAllText(_linkXmlPath);
            Assert.AreEqual(DiscordRpcLinkerProcessor.LINK_XML_CONTENT, content);
        }
    }
}
#endif
