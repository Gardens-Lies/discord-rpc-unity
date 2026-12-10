#if UNITY_2019_3_OR_NEWER
using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.UnityLinker;

namespace Lachee.Discord.Editor
{
	/// <summary>
	/// Keeps the whole DiscordRPC assembly in builds that strip managed code.
	/// </summary>
	/// <remarks>
	/// DiscordRPC reads and writes its payloads with Newtonsoft.Json, through reflection only:
	/// the linker cannot see those members and strips them, so the handshake is sent as <c>{}</c>
	/// and Discord never answers. <c>Runtime/Link.xml</c> cannot prevent it once the package is
	/// installed with the Package Manager: Unity only reads the link.xml files under Assets.
	/// </remarks>
	internal sealed class DiscordRpcLinkerProcessor : IUnityLinkerProcessor
	{
		internal const string LINK_XML_PATH = "Library/com.lachee.discordrpc/link.xml";

		internal const string LINK_XML_CONTENT =
			"<linker>\n" +
			"\t<assembly fullname=\"DiscordRPC\" preserve=\"all\" />\n" +
			"</linker>\n";

		public int callbackOrder => 0;

		public string GenerateAdditionalLinkXmlFile(
			BuildReport report, UnityLinkerBuildPipelineData data)
		{
			return WriteLinkXml(Path.GetFullPath(LINK_XML_PATH));
		}

		/// <summary>
		/// Writes the link.xml file at <paramref name="path"/> and returns that path. An up to date
		/// file is left untouched, so incremental builds do not see a changed linker input.
		/// </summary>
		internal static string WriteLinkXml(string path)
		{
			if (File.Exists(path) && File.ReadAllText(path) == LINK_XML_CONTENT)
				return path;

			Directory.CreateDirectory(Path.GetDirectoryName(path));
			File.WriteAllText(path, LINK_XML_CONTENT);
			return path;
		}

#if !UNITY_2021_2_OR_NEWER
		// Members of the interface up to Unity 2021.1.
		public void OnBeforeRun(BuildReport report, UnityLinkerBuildPipelineData data) { }

		public void OnAfterRun(BuildReport report, UnityLinkerBuildPipelineData data) { }
#endif
	}
}
#endif
