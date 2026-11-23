using System.Reflection;
using BlindDelivery.Services.Localization;
using NUnit.Framework;

namespace BlindDelivery.Tests.EditMode
{
    public sealed class LocalizationFormatTests
    {
        [Test]
        public void FormatDetection_UsesTheTextNotTheAssetName()
        {
            // Unity's TextAsset.name drops the extension, so "en.json" arrives as "en".
            MethodInfo detect = typeof(LocalizationService).GetMethod(
                "LooksLikeJson", BindingFlags.Public | BindingFlags.Static);
            Assert.That(detect, Is.Not.Null, "The service needs a content-based format check.");

            Assert.That(Detect(detect, " {\"greeting\":\"hello\"} "), Is.True);
            Assert.That(Detect(detect, "key,value\ngreeting,hello\n"), Is.False);
            Assert.That(Detect(detect, string.Empty), Is.False);
        }

        static bool Detect(MethodInfo method, string text) => (bool)method.Invoke(null, new object[] { text });
    }
}
