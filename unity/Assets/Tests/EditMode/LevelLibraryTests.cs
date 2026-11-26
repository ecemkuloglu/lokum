using System.Linq;
using LokumJam.Core.Data;
using NUnit.Framework;

namespace LokumJam.Game.Tests.EditMode
{
    public class LevelLibraryTests
    {
        [Test]
        public void ResourcesFolder_ContainsLevelsInFileNameOrder()
        {
            var names = LevelLibrary.LoadAssets().Select(a => a.name).ToList();

            Assert.That(names, Is.Not.Empty);
            Assert.That(names, Is.Ordered.Using((System.Collections.Generic.IComparer<string>)System.StringComparer.Ordinal));
        }

        [Test]
        public void EveryLevel_ParsesWithJsonUtilityAndHasNoErrors()
        {
            foreach (var asset in LevelLibrary.LoadAssets())
            {
                var data = LevelLibrary.Parse(asset.text);
                Assert.That(LevelEditing.Check(data).Errors, Is.Empty, asset.name);
                Assert.That(data.id, Is.EqualTo(asset.name), asset.name);
            }
        }

        [Test]
        public void JsonUtility_RoundTripsLevelData()
        {
            var data = LevelLibrary.Parse(LevelLibrary.LoadAssets()[0].text);
            var json = LevelLibrary.ToJson(data);

            Assert.That(LevelLibrary.ToJson(LevelLibrary.Parse(json)), Is.EqualTo(json));
            Assert.That(LevelLibrary.Parse(json).blocks[0].shape, Is.EqualTo(data.blocks[0].shape));
        }

        [Test]
        public void BrokenJson_ThrowsLevelFormatException()
        {
            Assert.Throws<LevelFormatException>(() => LevelLibrary.ToLevel("{ bu json değil"));
        }
    }
}
