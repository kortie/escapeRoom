using System;
using System.Collections.Generic;
using EscapeRoom.App;
using EscapeRoom.Content;
using NUnit.Framework;

namespace EscapeRoom.Tests
{
    [Category("Stage5")]
    public sealed class DeliveryTests
    {
        sealed class FakePacks : IPackSource
        {
            public bool installed;
            public int downloads, cancels;
            public Action<PackState, float> report;
            public Action<bool> consent;
            public string Folder(string pack) => installed ? "/packs/" + pack : null;
            public void Download(string pack, Action<PackState, float> r) { downloads++; report = r; }
            public void AskConsent(Action<bool> answer) => consent = answer;
            public void Cancel(string pack) { cancels++; report(PackState.Canceled, 0f); }
        }

        readonly MapCard card = new MapCard { id = "far", scene = "NotInBuild", pack = "FarPack", packMegabytes = 90 };
        FakePacks packs;
        MapDelivery delivery;
        List<string> opened;
        string said;
        bool locked;

        [SetUp]
        public void SetUp()
        {
            packs = new FakePacks();
            opened = new List<string>();
            delivery = new MapDelivery(packs, (scene, folder) => opened.Add(scene + "@" + folder));
        }

        void Tap() => delivery.Open(card, (message, busy) => { said = message; locked = busy; });

        [Test]
        public void DownloadsOnceThenOpens()
        {
            StringAssert.Contains("90MB", delivery.Note(card));
            Tap();
            packs.report(PackState.Downloading, 0.42f);
            StringAssert.Contains("42%", said);
            packs.installed = true;
            packs.report(PackState.Ready, 1f);
            CollectionAssert.AreEqual(new[] { "NotInBuild@/packs/FarPack" }, opened);
            Assert.IsNull(delivery.Note(card));
            Tap();
            Assert.AreEqual(1, packs.downloads, "이미 받은 맵을 다시 받았습니다.");
            Assert.AreEqual(2, opened.Count);
        }

        [TestCase(PackState.NoNetwork, "인터넷")]
        [TestCase(PackState.NoSpace, "공간")]
        [TestCase(PackState.Failed, "못했어요")]
        public void BrokenDownloadCanBeRetried(PackState broken, string word)
        {
            Tap();
            packs.report(PackState.Downloading, 0.5f);
            packs.report(broken, 0.5f);
            StringAssert.Contains(word, said);
            Assert.IsFalse(locked);
            Assert.IsFalse(delivery.Busy);
            Assert.IsEmpty(opened);
            Tap();
            Assert.AreEqual(2, packs.downloads);
            packs.installed = true;
            packs.report(PackState.Ready, 1f);
            Assert.AreEqual(1, opened.Count);
        }

        [Test]
        public void SecondTapCancelsAndLateReportsAreIgnored()
        {
            Tap();
            Action<PackState, float> old = packs.report;
            Tap();
            Assert.AreEqual(1, packs.cancels);
            Assert.IsFalse(delivery.Busy);
            packs.installed = true;
            old(PackState.Ready, 1f);
            Assert.IsEmpty(opened, "취소한 맵이 뒤늦게 열렸습니다.");
        }

        [Test]
        public void RefusingMobileDataStopsTheDownload()
        {
            Tap();
            packs.report(PackState.NeedsConsent, 0f);
            packs.consent(false);
            Assert.IsFalse(delivery.Busy);
            Tap();
            packs.report(PackState.NeedsConsent, 0f);
            packs.consent(true);
            Assert.IsTrue(delivery.Busy);
        }
    }
}
