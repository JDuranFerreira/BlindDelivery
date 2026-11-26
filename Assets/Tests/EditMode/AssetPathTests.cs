using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>Asset paths in tests must survive reorganisations of the Assets folder.</summary>
    public sealed class AssetPathTests
    {
        [Test]
        public void LiteralAssetPaths_InEditModeTests_Resolve()
        {
            var missing = new List<string>();
            string[] files = Directory.GetFiles("Assets/Tests/EditMode", "*.cs", SearchOption.AllDirectories);
            var pattern = new Regex(
                @"LoadAssetAtPath(?:<[^>]+>)?\s*\(\s*""(Assets/[^""]+)""",
                RegexOptions.Compiled);

            foreach (string file in files)
            {
                string source = File.ReadAllText(file);
                foreach (Match match in pattern.Matches(source))
                {
                    string path = match.Groups[1].Value;
                    if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                    {
                        missing.Add(file.Replace('\\', '/') + " -> " + path);
                    }
                }
            }

            Assert.That(missing, Is.Empty, "unresolved test asset paths: " + string.Join(", ", missing.ToArray()));
        }
    }
}
