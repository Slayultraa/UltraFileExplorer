using System;
using System.Collections.Generic;
using System.Linq;
using CxFileExplorerUWP.Models;
using Windows.Networking;
using Windows.Networking.Connectivity;
using Windows.Storage;

namespace CxFileExplorerUWP.Services
{
    public static class NetworkLocationService
    {
        private const string SettingsKey = "SavedNetworkLocations";

        public static List<NetworkLocation> LoadLocations()
        {
            var list = new List<NetworkLocation>();
            try
            {
                var values = ApplicationData.Current.LocalSettings.Values;
                if (values.ContainsKey(SettingsKey) && values[SettingsKey] is string raw && !string.IsNullOrWhiteSpace(raw))
                {
                    var lines = raw.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var line in lines)
                    {
                        var parts = line.Split('\t');
                        if (parts.Length >= 4)
                        {
                            list.Add(new NetworkLocation
                            {
                                Id = parts[0],
                                Name = parts[1],
                                Protocol = parts[2],
                                Host = parts[3],
                                Port = parts.Length > 4 ? parts[4] : "",
                                Username = parts.Length > 5 ? parts[5] : "",
                                RemotePath = parts.Length > 6 ? parts[6] : "/"
                            });
                        }
                    }
                }
            }
            catch
            {
                // Return empty list if settings cannot be parsed
            }
            return list;
        }

        public static void SaveLocation(NetworkLocation loc)
        {
            var list = LoadLocations();
            if (string.IsNullOrEmpty(loc.Id))
                loc.Id = Guid.NewGuid().ToString("N");
            list.Add(loc);
            Persist(list);
        }

        public static void RemoveLocation(string id)
        {
            var list = LoadLocations().Where(x => x.Id != id).ToList();
            Persist(list);
        }

        private static void Persist(List<NetworkLocation> list)
        {
            var lines = list.Select(l => string.Join("\t", new[]
            {
                Sanitize(l.Id),
                Sanitize(l.Name),
                Sanitize(l.Protocol),
                Sanitize(l.Host),
                Sanitize(l.Port),
                Sanitize(l.Username),
                Sanitize(l.RemotePath)
            }));
            ApplicationData.Current.LocalSettings.Values[SettingsKey] = string.Join("\n", lines);
        }

        private static string Sanitize(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            return value.Replace("\t", " ").Replace("\n", " ").Replace("\r", " ");
        }

        public static string GetLocalIpAddress()
        {
            try
            {
                var profile = NetworkInformation.GetInternetConnectionProfile();
                if (profile != null)
                {
                    foreach (var host in NetworkInformation.GetHostNames())
                    {
                        if (host.Type == HostNameType.Ipv4 &&
                            host.IPInformation != null &&
                            host.IPInformation.NetworkAdapter != null &&
                            host.IPInformation.NetworkAdapter.NetworkAdapterId == profile.NetworkAdapter.NetworkAdapterId)
                        {
                            return host.CanonicalName;
                        }
                    }
                }

                var fallback = NetworkInformation.GetHostNames()
                    .FirstOrDefault(h => h.Type == HostNameType.Ipv4 && h.CanonicalName != "127.0.0.1");
                if (fallback != null)
                    return fallback.CanonicalName;
            }
            catch
            {
                // Network info unavailable
            }
            return "Unavailable (connect to Wi-Fi)";
        }
    }
}
