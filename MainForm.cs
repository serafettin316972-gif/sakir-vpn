using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SakirVpn
{
    public class MainForm : Form
    {
        private readonly WireGuardService _wgService = new WireGuardService();
        private readonly System.Windows.Forms.Timer _statsTimer = new System.Windows.Forms.Timer();

        private string _selectedServerCode = "TR";
        private bool _isConnected = false;
        private DateTime _connectedSince;
        private long _lastBytesRx = 0;
        private long _lastBytesTx = 0;

        private Button btnTr = null!;
        private Button btnDe = null!;
        private Button btnNl = null!;
        private Button btnConfig = null!;
        private Button btnConnect = null!;

        private Label lblStatus = null!;
        private Label lblServerInfo = null!;
        private Label lblIpInfo = null!;
        private Label lblDuration = null!;
        private Label lblDownload = null!;
        private Label lblUpload = null!;
        private Label lblWgCheck = null!;

        public MainForm()
        {
            InitializeComponent();
            CheckEnvironment();
            SelectServer("TR");
            _ = RefreshPublicIpAsync();
        }

        private void InitializeComponent()
        {
            Text = "ŞAKİR VPN — v0.3";
            Size = new Size(460, 560);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(18, 22, 31);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 10F);

            var lblTitle = new Label
            {
                Text = "ŞAKİR VPN",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                Location = new Point(25, 20),
                AutoSize = true
            };

            var lblSubtitle = new Label
            {
                Text = "WireGuard Güvenli Tünel İstemcisi",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(27, 58),
                AutoSize = true
            };

            lblWgCheck = new Label
            {
                Text = "WireGuard Altyapısı Kontrol Ediliyor...",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Location = new Point(27, 85),
                AutoSize = true
            };

            var lblServersHeader = new Label
            {
                Text = "SUNUCU SEÇİMİ",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(27, 120),
                AutoSize = true
            };

            btnTr = CreateServerButton("🇹🇷 Türkiye (İstanbul)", 25, 145, () => SelectServer("TR"));
            btnDe = CreateServerButton("🇩🇪 Almanya (Frankfurt)", 25, 192, () => SelectServer("DE"));
            btnNl = CreateServerButton("🇳🇱 Hollanda (Amsterdam)", 25, 239, () => SelectServer("NL"));

            btnConfig = new Button
            {
                Text = "⚙ Seçili Sunucu için WireGuard (.conf) Ayarla",
                Location = new Point(25, 290),
                Size = new Size(395, 36),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.FromArgb(226, 232, 240),
                Cursor = Cursors.Hand
            };
            btnConfig.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            btnConfig.Click += BtnConfig_Click;

            btnConnect = new Button
            {
                Text = "BAĞLAN",
                Location = new Point(25, 340),
                Size = new Size(395, 48),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                BackColor = Color.FromArgb(14, 165, 233),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnConnect.FlatAppearance.BorderSize = 0;
            btnConnect.Click += BtnConnect_Click;

            var statsPanel = new Panel
            {
                Location = new Point(25, 402),
                Size = new Size(395, 105),
                BackColor = Color.FromArgb(30, 41, 59)
            };

            lblStatus = new Label
            {
                Text = "Durum: Bağlı Değil",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(248, 113, 113),
                Location = new Point(12, 10),
                AutoSize = true
            };

            lblServerInfo = new Label
            {
                Text = "Sunucu: Türkiye (Yapılandırma Bekleniyor)",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(12, 32),
                AutoSize = true
            };

            lblIpInfo = new Label
            {
                Text = "Dış IP: Kontrol ediliyor...",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(12, 54),
                AutoSize = true
            };

            lblDuration = new Label
            {
                Text = "Süre: 00:00:00",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(12, 78),
                AutoSize = true
            };

            lblDownload = new Label
            {
                Text = "↓ 0.0 KB/s",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(52, 211, 153),
                Location = new Point(175, 78),
                AutoSize = true
            };

            lblUpload = new Label
            {
                Text = "↑ 0.0 KB/s",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                Location = new Point(285, 78),
                AutoSize = true
            };

            statsPanel.Controls.AddRange(new Control[]
            {
                lblStatus, lblServerInfo, lblIpInfo, lblDuration, lblDownload, lblUpload
            });

            Controls.AddRange(new Control[]
            {
                lblTitle, lblSubtitle, lblWgCheck, lblServersHeader,
                btnTr, btnDe, btnNl, btnConfig, btnConnect, statsPanel
            });

            _statsTimer.Interval = 1000;
            _statsTimer.Tick += StatsTimer_Tick;
            FormClosing += async (_, __) =>
            {
                if (_isConnected) await _wgService.DisconnectAsync();
            };
        }

        private Button CreateServerButton(string text, int x, int y, Action onClick)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(395, 40),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(51, 65, 85);
            btn.Click += (_, __) => onClick();
            return btn;
        }

        private void CheckEnvironment()
        {
            if (_wgService.IsWireGuardInstalled())
            {
                lblWgCheck.Text = "● WireGuard Motoru Hazır";
                lblWgCheck.ForeColor = Color.FromArgb(52, 211, 153);
            }
            else
            {
                lblWgCheck.Text = "▲ WireGuard Kurulu Değil (wireguard.com/install)";
                lblWgCheck.ForeColor = Color.FromArgb(251, 191, 36);
            }
        }

        private void SelectServer(string code)
        {
            if (_isConnected)
            {
                MessageBox.Show("Sunucu değiştirmek için önce mevcut bağlantıyı kesin.", "ŞAKİR VPN",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _selectedServerCode = code;
            btnTr.BackColor = code == "TR" ? Color.FromArgb(3, 105, 161) : Color.FromArgb(30, 41, 59);
            btnDe.BackColor = code == "DE" ? Color.FromArgb(3, 105, 161) : Color.FromArgb(30, 41, 59);
            btnNl.BackColor = code == "NL" ? Color.FromArgb(3, 105, 161) : Color.FromArgb(30, 41, 59);

            string name = code switch
            {
                "TR" => "Türkiye (İstanbul)",
                "DE" => "Almanya (Frankfurt)",
                "NL" => "Hollanda (Amsterdam)",
                _ => code
            };

            bool hasConf = _wgService.HasSavedConfig(code);
            lblServerInfo.Text = $"Sunucu: {name} {(hasConf ? "[Yapılandırma Hazır]" : "[.conf Gerekli]")}";
        }

        private void BtnConfig_Click(object? sender, EventArgs e)
        {
            using var dialog = new Form
            {
                Text = $"{_selectedServerCode} — WireGuard Yapılandırması (.conf)",
                Size = new Size(460, 380),
                StartPosition = FormStartPosition.CenterParent,
                BackColor = Color.FromArgb(18, 22, 31),
                ForeColor = Color.White,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var txtConfig = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Location = new Point(15, 15),
                Size = new Size(415, 265),
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                Font = new Font("Consolas", 9.5F),
                Text = _wgService.LoadSavedConfig(_selectedServerCode)
            };

            var btnImport = new Button
            {
                Text = ".conf Dosyası Yükle",
                Location = new Point(15, 292),
                Size = new Size(160, 35),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White
            };
            btnImport.Click += (_, __) =>
            {
                using var ofd = new OpenFileDialog { Filter = "WireGuard Config (*.conf)|*.conf|All Files (*.*)|*.*" };
                if (ofd.ShowDialog() == DialogResult.OK)
                    txtConfig.Text = File.ReadAllText(ofd.FileName);
            };

            var btnSave = new Button
            {
                Text = "Kaydet",
                Location = new Point(290, 292),
                Size = new Size(140, 35),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(14, 165, 233),
                ForeColor = Color.White
            };
            btnSave.Click += (_, __) =>
            {
                try
                {
                    _wgService.SaveConfigForServer(_selectedServerCode, txtConfig.Text);
                    SelectServer(_selectedServerCode);
                    dialog.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            dialog.Controls.AddRange(new Control[] { txtConfig, btnImport, btnSave });
            dialog.ShowDialog(this);
        }

        private async void BtnConnect_Click(object? sender, EventArgs e)
        {
            btnConnect.Enabled = false;
            try
            {
                if (!_isConnected)
                {
                    lblStatus.Text = "Durum: Tünel kuruluyor...";
                    lblStatus.ForeColor = Color.FromArgb(251, 191, 36);

                    await _wgService.ConnectAsync(_selectedServerCode);

                    _isConnected = true;
                    _connectedSince = DateTime.Now;
                    _lastBytesRx = 0;
                    _lastBytesTx = 0;
                    _statsTimer.Start();

                    btnConnect.Text = "BAĞLANTIYI KES";
                    btnConnect.BackColor = Color.FromArgb(220, 38, 38);
                    lblStatus.Text = "Durum: Bağlı (Şifreli Tünel Aktif)";
                    lblStatus.ForeColor = Color.FromArgb(52, 211, 153);
                }
                else
                {
                    await _wgService.DisconnectAsync();
                    _isConnected = false;
                    _statsTimer.Stop();

                    btnConnect.Text = "BAĞLAN";
                    btnConnect.BackColor = Color.FromArgb(14, 165, 233);
                    lblStatus.Text = "Durum: Bağlı Değil";
                    lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
                    lblDuration.Text = "Süre: 00:00:00";
                    lblDownload.Text = "↓ 0.0 KB/s";
                    lblUpload.Text = "↑ 0.0 KB/s";
                }

                await Task.Delay(1200);
                await RefreshPublicIpAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                lblStatus.Text = "Durum: Bağlantı Başarısız";
                lblStatus.ForeColor = Color.FromArgb(248, 113, 113);
            }
            finally
            {
                btnConnect.Enabled = true;
            }
        }

        private void StatsTimer_Tick(object? sender, EventArgs e)
        {
            if (!_isConnected) return;

            var elapsed = DateTime.Now - _connectedSince;
            lblDuration.Text = "Süre: " + elapsed.ToString(@"hh\:mm\:ss");

            var (rx, tx) = _wgService.GetTunnelTraffic();
            if (_lastBytesRx > 0 && rx >= _lastBytesRx)
            {
                double downKbps = (rx - _lastBytesRx) / 1024.0;
                double upKbps = (tx - _lastBytesTx) / 1024.0;
                lblDownload.Text = $"↓ {downKbps:F1} KB/s";
                lblUpload.Text = $"↑ {upKbps:F1} KB/s";
            }
            _lastBytesRx = rx;
            _lastBytesTx = tx;
        }

        private async Task RefreshPublicIpAsync()
        {
            lblIpInfo.Text = "Dış IP: Sorgulanıyor...";
            string ip = await _wgService.GetPublicIpAsync();
            lblIpInfo.Text = $"Dış IP: {ip}";
        }
    }
}
