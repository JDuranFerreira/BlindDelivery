using System.Collections.Generic;
using System.IO;
using BlindDelivery.Core.Audio;
using BlindDelivery.Core.Balance;
using BlindDelivery.Services.Audio;
using NUnit.Framework;
using UnityEngine;

namespace BlindDelivery.Tests.EditMode
{
    /// <summary>Keeps the gameplay key contract and the library data structure honest.</summary>
    public sealed class AudioCueTests
    {
        [Test]
        public void AllKeys_AreUniqueAndWellFormed()
        {
            var seen = new HashSet<string>();
            foreach (string key in AudioCueKeys.All)
            {
                Assert.That(key, Is.Not.Empty);
                Assert.That(key, Is.EqualTo(key.ToLowerInvariant()));
                Assert.That(key.Contains(" "), Is.False);
                Assert.That(seen.Add(key), Is.True, "Duplicate cue key: " + key);
            }

            Assert.That(seen.Count, Is.EqualTo(55));
        }

        [Test]
        public void EveryKey_HasAGeneratedWavFile()
        {
            var files = new HashSet<string>();
            string audioRoot = Path.Combine(Application.dataPath, "Audio");
            foreach (string path in Directory.GetFiles(audioRoot, "*.wav", SearchOption.AllDirectories))
            {
                files.Add(Path.GetFileNameWithoutExtension(path));
            }

            foreach (string key in AudioCueKeys.All)
            {
                Assert.That(files.Contains(key), Is.True, "No WAV file for cue: " + key);
            }
        }

        [Test]
        public void ComposedKeys_MatchTheGeneratedFileNames()
        {
            Assert.That(AudioCueKeys.Footstep("stone", "normal", "loaded"),
                Is.EqualTo("footstep_stone_normal_loaded"));
            Assert.That(AudioCueKeys.Place(ItemType.AudioBeacon), Is.EqualTo("place_audiobeacon"));
            Assert.That(AudioCueKeys.BeaconPing, Is.EqualTo("beacon_ping"));
            Assert.That(AudioCueKeys.LaunchJumpPad, Is.EqualTo("launch_jumppad"));
            Assert.That(AudioCueKeys.SpeedSlow, Is.EqualTo("speed_slow"));
            Assert.That(AudioCueKeys.PrepGo, Is.EqualTo("prep_go"));
        }

        [Test]
        public void Library_ResolvesRegisteredKeys()
        {
            AudioLibrary library = ScriptableObject.CreateInstance<AudioLibrary>();
            AudioClip clip = AudioClip.Create("cue", 64, 1, 22050, false);
            library.Add(AudioCueKeys.CrateLost, clip);

            Assert.That(library.TryGetClip(AudioCueKeys.CrateLost, out AudioClip resolved), Is.True);
            Assert.That(resolved, Is.SameAs(clip));
            Assert.That(library.TryGetClip("missing_cue", out _), Is.False);
        }

        [Test]
        public void Library_ReplaceAndClear_UpdateTheSameKey()
        {
            AudioLibrary library = ScriptableObject.CreateInstance<AudioLibrary>();
            AudioClip first = AudioClip.Create("first", 64, 1, 22050, false);
            AudioClip second = AudioClip.Create("second", 64, 1, 22050, false);
            library.Add(AudioCueKeys.EdgeWarning, first);
            library.Add(AudioCueKeys.EdgeWarning, second);

            Assert.That(library.TryGetClip(AudioCueKeys.EdgeWarning, out AudioClip resolved), Is.True);
            Assert.That(resolved, Is.SameAs(second));

            library.Clear();
            Assert.That(library.TryGetClip(AudioCueKeys.EdgeWarning, out _), Is.False);
        }
    }
}
