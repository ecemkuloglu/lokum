using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace LokumJam.Game.Tests.PlayMode
{
    public class HomeViewTests
    {
        GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.Destroy(_root);
        }

        HomeView Spawn()
        {
            _root = new GameObject("Home Test");
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(_root.transform);
            return HomeView.Create(_root.transform, camera);
        }

        [UnityTest]
        public IEnumerator Show_DisplaysDistrictLevelAndDecor()
        {
            var home = Spawn();
            home.Show(new HomeSummary("Kapalıçarşı", 13, 4, 3, 10), LokumTheme.Kapalicarsi);
            yield return null;

            Assert.That(home.IsVisible, Is.True);
            Assert.That(home.DistrictText, Is.EqualTo("KAPALIÇARŞI"));
            Assert.That(home.PlayText, Does.Contain("Bölüm 4"));
            Assert.That(home.DecorText, Is.EqualTo("Dekor 3 / 10"));
            Assert.That(home.VisibleTrays, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator Hide_HidesHome()
        {
            var home = Spawn();
            home.Show(new HomeSummary("Eminönü", 0, 1, 0, 10), LokumTheme.Eminonu);
            home.Hide();
            yield return null;

            Assert.That(home.IsVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator PlayButton_RaisesPlayClicked()
        {
            var home = Spawn();
            home.Show(new HomeSummary("Eminönü", 0, 1, 0, 10), LokumTheme.Eminonu);
            bool clicked = false;
            home.PlayClicked += () => clicked = true;
            yield return null;

            home.GetComponentInChildren<Button>().onClick.Invoke();
            Assert.That(clicked, Is.True);
        }

        [UnityTest]
        public IEnumerator FutureFeatureSlots_AreHidden()
        {
            var home = Spawn();
            home.Show(new HomeSummary("Eminönü", 0, 1, 0, 10), LokumTheme.Eminonu);
            yield return null;

            Assert.That(home.GetComponentsInChildren<Button>(includeInactive: false), Has.Length.EqualTo(1), "yalnızca Başla düğmesi görünür");
        }
    }
}
