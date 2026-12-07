using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.ServiceProcess;
using System.Threading.Tasks;

namespace SakirVpn
{
    public class WireGuardService
    {
        private readonly string _wireGuardExePath = @"C:\Program Files\WireGuard\wireguard.exe";
        private readonly string _configsDir;
        private readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };

        public string ActiveTunnelName { get; private set; } = string.Empty;

        public WireGuardService()
        {
            _configsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "SakirVPN",
                "Tunnels");
            Directory.CreateDirectory(_configsDir);
        }

        public bool IsWireGuardInstalled() => File.Exists(_wireGuardExePath);

        public string SaveConfigForServer(string serverCode, string rawConfigContent)
        {
            if (string.IsNullOrWhiteSpace(rawConfigContent) ||
                !rawConfigContent.Contains("[Interface]") ||
                !rawConfigContent.Contains("[Peer]"))
            {
                throw new InvalidDataException("Geçersiz WireGuard yapılandırması. [Interface] ve [Peer] bölümleri zorunludur.");
            }

            string tunnelName = $"sakir_{serverCode.ToLowerInvariant()}";
            string filePath = Path.Combine(_configsDir, $"{tunnelName}.conf");
            File.WriteAllText(filePath, rawConfigContent.Trim());
            return filePath;
        }

        public bool HasSavedConfig(string serverCode)
        {
            string filePath = Path.Combine(_configsDir, $"sakir_{serverCode.ToLowerInvariant()}.conf");
            return File.Exists(filePath);
        }

        public string LoadSavedConfig(string serverCode)
        {
            string filePath = Path.Combine(_configsDir, $"sakir_{serverCode.ToLowerInvariant()}.conf");
            return File.Exists(filePath) ? File.ReadAllText(filePath) : string.Empty;
        }

        public async Task ConnectAsync(string serverCode)
        {
            if (!IsWireGuardInstalled())
                throw new FileNotFoundException("Sistemde WireGuard kurulu değil. Lütfen resmi WireGuard istemcisini kurun.");

            string tunnelName = $"sakir_{serverCode.ToLowerInvariant()}";
            string configPath = Path.Combine(_configsDir, $"{tunnelName}.conf");

            if (!File.Exists(configPath))
                throw new FileNotFoundException("Bu sunucu için tanımlı bir .conf yapılandırması bulunamadı.");

            await DisconnectAsync();

            var psi = new ProcessStartInfo
            {
                FileName = _wireGuardExePath,
                Arguments = $"/installtunnelservice \"{configPath}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process != null)
            {
                await process.WaitForExitAsync();
                if (process.ExitCode != 0)
                    throw new Exception($"WireGuard tünel servisi başlatılamadı (Çıkış kodu: {process.ExitCode}).");
            }

            ActiveTunnelName = tunnelName;
        }

        public async Task DisconnectAsync()
        {
            if (!IsWireGuardInstalled()) return;

            string[] knownTunnels = { "sakir_tr", "sakir_de", "sakir_nl" };
            foreach (var tunnel in knownTunnels)
            {
                string serviceName = $"WireGuardTunnel${tunnel}";
                if (IsServiceRunning(serviceName))
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = _wireGuardExePath,
                        Arguments = $"/uninstalltunnelservice {tunnel}",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    using var process = Process.Start(psi);
                    if (process != null)
                        await process.WaitForExitAsync();
                }
            }
            ActiveTunnelName = string.Empty;
        }

        private bool IsServiceRunning(string serviceName)
        {
            try
            {
                using var sc = new ServiceController(serviceName);
                return sc.Status == ServiceControllerStatus.Running || sc.Status == ServiceControllerStatus.StartPending;
            }
            catch
            {
                return false;
            }
        }

        public (long BytesReceived, long BytesSent) GetTunnelTraffic()
        {
            if (string.IsNullOrEmpty(ActiveTunnelName))
                return (0, 0);

            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.Name.Equals(ActiveTunnelName, StringComparison.OrdinalIgnoreCase) &&
                    ni.OperationalStatus == OperationalStatus.Up)
                {
                    var stats = ni.GetIPv4Statistics();
                    return (stats.BytesReceived, stats.BytesSent);
                }
            }
            return (0, 0);
        }

        public async Task<string> GetPublicIpAsync()
        {
            try
            {
                string ip = await _httpClient.GetStringAsync("https://api.ipify.org");
                return ip.Trim();
            }
            catch
            {
                return "Alınamadı";
            }
        }
    }
}
