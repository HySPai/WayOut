using System;
using UnityEngine;

namespace YuHy.GameSdk
{
    internal sealed class EditorFakeAdsProvider : AdsProviderBase
    {
        private readonly bool[] ready = new bool[4];
        private AdFormat? showing;
        private string showingPlacement;
        private float showStartedAt;
        private bool bannerVisible;

        public override AdNetwork Network => AdNetwork.None;

        protected override void OnInitialize(Action done)
        {
            if (GameSdkRunner.Instance != null) GameSdkRunner.Instance.AddGuiLayer(DrawGui);
            done();
        }

        public override void Load(AdFormat format) => LoadAfterDelay(format);

        public override bool IsReady(AdFormat format) => ready[(int)format];

        public override void ShowBanner()
        {
            bannerVisible = true;
            NotifyRevenue(FakeRevenue(AdFormat.Banner, "banner"));
        }

        public override void HideBanner() => bannerVisible = false;

        public override void OpenDebugger() => GLog.Info("Fake ads: no mediation debugger in Editor. Turn off 'Use Fake Ads In Editor' to use the real SDK.");

        protected override void ShowFullscreen(AdFormat format, string placement)
        {
            ready[(int)format] = false;
            showing = format;
            showingPlacement = placement;
            showStartedAt = Time.realtimeSinceStartup;
            NotifyOpened(format);
            NotifyRevenue(FakeRevenue(format, placement));
        }

        private async void LoadAfterDelay(AdFormat format)
        {
            try
            {
                await GameSdkRunner.DelayRealtime(1f);
                ready[(int)format] = true;
                NotifyLoaded(format);
            }
            catch (OperationCanceledException)
            {
            }
        }

        private AdRevenue FakeRevenue(AdFormat format, string placement) => new AdRevenue
        {
            Network = Config.NetworkFor(format),
            Format = format,
            AdUnitId = "editor_fake",
            AdSource = "EditorFake",
            Placement = placement,
            Value = format == AdFormat.Banner ? 0.0001 : 0.002,
            Currency = "USD",
            Precision = "estimated",
        };

        private void DrawGui()
        {
            SdkImGui.Begin(420f);
            float width = SdkImGui.Width;
            float height = SdkImGui.Height;

            if (bannerVisible && showing == null)
            {
                float bannerHeight = 50f;
                var bar = new Rect(0f, Config.bannerPosition == BannerPosition.Top ? 0f : height - bannerHeight, width, bannerHeight);
                SdkImGui.Fill(bar, new Color(0.12f, 0.13f, 0.17f, 0.97f));
                SdkImGui.Fill(new Rect(bar.x + 10f, bar.y + 13f, 30f, 24f), SdkImGui.Orange, 5f);
                GUI.Label(new Rect(bar.x + 10f, bar.y + 13f, 30f, 24f), "AD", SdkImGui.Centered);
                GUI.Label(new Rect(bar.x + 48f, bar.y, bar.width - 56f, bar.height), "Fake banner  ·  " + Config.bannerNetwork, SdkImGui.Label);
            }

            if (showing == null)
            {
                SdkImGui.End();
                return;
            }

            AdFormat format = showing.Value;
            SdkImGui.Fill(new Rect(0f, 0f, width, height), new Color(0.03f, 0.03f, 0.05f, 0.97f));

            float cardWidth = Mathf.Min(360f, width - 40f);
            float cardHeight = format == AdFormat.Rewarded ? 250f : 200f;
            var card = new Rect((width - cardWidth) * 0.5f, (height - cardHeight) * 0.5f, cardWidth, cardHeight);
            SdkImGui.Fill(new Rect(card.x, card.y + 6f, card.width, card.height), new Color(0f, 0f, 0f, 0.5f), 16f);
            SdkImGui.Fill(card, SdkImGui.Surface, 16f);

            Color accent = format == AdFormat.Rewarded ? SdkImGui.Green : format == AdFormat.AppOpen ? SdkImGui.Orange : SdkImGui.Accent;
            var pill = new Rect(card.center.x - 60f, card.y + 18f, 120f, 24f);
            SdkImGui.Fill(pill, accent, 12f);
            GUI.Label(pill, format.ToString().ToUpperInvariant(), SdkImGui.Centered);
            GUI.Label(new Rect(card.x, card.y + 50f, card.width, 30f), "Fake ad (Editor)", new GUIStyle(SdkImGui.Title) { alignment = TextAnchor.MiddleCenter });
            GUI.Label(new Rect(card.x, card.y + 78f, card.width, 22f), "placement: " + showingPlacement, new GUIStyle(SdkImGui.Dim) { alignment = TextAnchor.MiddleCenter });

            float remaining = 1f - (Time.realtimeSinceStartup - showStartedAt);
            var buttonRect = new Rect(card.x + 20f, card.yMax - 60f, card.width - 40f, 40f);
            if (remaining > 0f)
            {
                GUI.Label(buttonRect, $"Đóng sau {Mathf.CeilToInt(remaining)}s...", new GUIStyle(SdkImGui.Dim) { alignment = TextAnchor.MiddleCenter });
                SdkImGui.End();
                return;
            }

            if (format == AdFormat.Rewarded)
            {
                var reward = new Rect(buttonRect.x, buttonRect.y - 50f, buttonRect.width, 40f);
                if (SdkImGui.Button(reward, "Xem hết → nhận thưởng", SdkImGui.Green)) Close(format, true);
                if (SdkImGui.Button(buttonRect, "Bỏ qua → không thưởng", SdkImGui.SurfaceHover)) Close(format, false);
            }
            else if (SdkImGui.Button(buttonRect, "Đóng quảng cáo", accent))
            {
                Close(format, false);
            }
            SdkImGui.End();
        }

        private void Close(AdFormat format, bool rewarded)
        {
            showing = null;
            FinishShow(format, new AdShowResult { Shown = true, Rewarded = rewarded });
        }
    }
}
