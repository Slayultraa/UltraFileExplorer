using System;
using System.Threading.Tasks;
using CxFileExplorerUWP.Models;
using Windows.Data.Xml.Dom;
using Windows.UI;
using Windows.UI.Notifications;
using Windows.UI.StartScreen;

namespace CxFileExplorerUWP.Services
{
    public static class LiveTileService
    {
        public const string TileIdMainStorage = "CxTile_MainStorage";
        public const string TileIdDownloads = "CxTile_Downloads";
        public const string TileIdSdCard = "CxTile_SdCard";
        public const string TileIdImages = "CxTile_Images";
        public const string TileIdAudio = "CxTile_Audio";
        public const string TileIdVideos = "CxTile_Videos";
        public const string TileIdDocuments = "CxTile_Documents";
        public const string TileIdRecycleBin = "CxTile_RecycleBin";

        public static void UpdatePrimaryTile(StorageSummary mainSummary, StorageSummary sdSummary)
        {
            try
            {
                if (mainSummary == null) return;

                string line1 = mainSummary.TotalBytes > 0
                    ? string.Format("{0}% used", mainSummary.UsedPercentage)
                    : "Tap to scan";
                string line2 = mainSummary.TotalBytes > 0
                    ? mainSummary.FreeText
                    : "Set Main storage";
                string line3 = mainSummary.TotalBytes > 0
                    ? mainSummary.UsedAndTotalText
                    : "Ultra File Explorer";

                string sdLine = (sdSummary != null && sdSummary.TotalBytes > 0)
                    ? string.Format("SD: {0} free ({1}%)", StorageService.FormatBytes(sdSummary.FreeBytes), sdSummary.UsedPercentage)
                    : "";

                string xml = BuildTileXml(
                    heading: mainSummary.Label,
                    line1: line1,
                    line2: line2,
                    line3: line3,
                    extraWideLine: sdLine);

                var doc = new XmlDocument();
                doc.LoadXml(xml);

                var updater = TileUpdateManager.CreateTileUpdaterForApplication();
                updater.EnableNotificationQueue(false);
                updater.Update(new TileNotification(doc));
            }
            catch
            {
                // Ignore if live tiles are disabled by OS policy
            }
        }

        public static void UpdateSecondaryTileIfPinned(string tileId, string heading, string line1, string line2, string line3)
        {
            try
            {
                if (!SecondaryTile.Exists(tileId)) return;

                string xml = BuildTileXml(heading, line1, line2, line3, "");
                var doc = new XmlDocument();
                doc.LoadXml(xml);

                var updater = TileUpdateManager.CreateTileUpdaterForSecondaryTile(tileId);
                updater.Update(new TileNotification(doc));
            }
            catch { }
        }

        private static string BuildTileXml(string heading, string line1, string line2, string line3, string extraWideLine)
        {
            string h = EscapeXml(heading);
            string l1 = EscapeXml(line1);
            string l2 = EscapeXml(line2);
            string l3 = EscapeXml(line3);
            string extra = string.IsNullOrEmpty(extraWideLine)
                ? ""
                : string.Format("<text hint-style=\"captionSubtle\">{0}</text>", EscapeXml(extraWideLine));

            return string.Format(@"<tile>
  <visual branding=""name"">
    <binding template=""TileMedium"">
      <text hint-style=""caption"" hint-wrap=""true"">{0}</text>
      <text hint-style=""subtitle"">{1}</text>
      <text hint-style=""captionSubtle"" hint-wrap=""true"">{2}</text>
    </binding>
    <binding template=""TileWide"">
      <text hint-style=""body"">{0}</text>
      <text hint-style=""title"">{1}</text>
      <text hint-style=""captionSubtle"">{2}  •  {3}</text>
      {4}
    </binding>
  </visual>
</tile>", h, l1, l2, l3, extra);
        }

        private static string EscapeXml(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&apos;");
        }

        private static void GetTileLogosForId(string tileId, out string squareLogoUri, out string wideLogoUri)
        {
            string iconKey = "Folder";
            switch (tileId)
            {
                case TileIdMainStorage:
                    iconKey = "MainStorage";
                    break;
                case TileIdDownloads:
                    iconKey = "Downloads";
                    break;
                case TileIdSdCard:
                    iconKey = "SdCard";
                    break;
                case TileIdImages:
                    iconKey = "Images";
                    break;
                case TileIdAudio:
                    iconKey = "Audio";
                    break;
                case TileIdVideos:
                    iconKey = "Videos";
                    break;
                case TileIdDocuments:
                    iconKey = "Documents";
                    break;
                case TileIdRecycleBin:
                    iconKey = "RecycleBin";
                    break;
            }

            squareLogoUri = string.Format("ms-appx:///Assets/Tiles/Tile_{0}_150.png", iconKey);
            wideLogoUri = string.Format("ms-appx:///Assets/Tiles/Tile_{0}_310.png", iconKey);
        }

        public static async Task<bool> TogglePinSecondaryTileAsync(string tileId, string displayName, string activationArgs, StorageSummary liveStats = null)
        {
            try
            {
                if (SecondaryTile.Exists(tileId))
                {
                    var existing = new SecondaryTile(tileId);
                    await existing.RequestDeleteAsync();
                    return false;
                }

                GetTileLogosForId(tileId, out string squareUri, out string wideUri);

                var tile = new SecondaryTile(
                    tileId: tileId,
                    displayName: displayName,
                    arguments: activationArgs,
                    square150x150Logo: new Uri(squareUri),
                    desiredSize: TileSize.Square150x150);

                tile.VisualElements.ShowNameOnSquare150x150Logo = true;
                tile.VisualElements.ShowNameOnWide310x150Logo = true;
                tile.VisualElements.Wide310x150Logo = new Uri(wideUri);
                tile.VisualElements.BackgroundColor = Colors.Transparent;

                bool pinned = await tile.RequestCreateAsync();
                if (pinned && liveStats != null && liveStats.TotalBytes > 0)
                {
                    UpdateSecondaryTileIfPinned(
                        tileId,
                        displayName,
                        string.Format("{0}% used", liveStats.UsedPercentage),
                        liveStats.FreeText,
                        liveStats.UsedAndTotalText);
                }
                return pinned;
            }
            catch
            {
                return false;
            }
        }
    }
}
