# ŞAKİR VPN (Windows v0.3)

Windows için geliştirilmiş, resmi WireGuard tünel servisini yöneten masaüstü VPN istemcisi.

## Özellikler
- Türkiye, Almanya ve Hollanda sunucu profilleri
- Her sunucu için bağımsız `.conf` yapılandırma dosyası içe aktarma ve düzenleme
- Gerçek zamanlı dış IP adresi kontrolü
- Ağ bağdaştırıcısı üzerinden anlık indirme/yükleme hız ve süre takibi
- Tek dosya (`SakirVPN.exe`) taşınabilir Windows derlemesi

## Gereksinimler
1. **Windows 10 / 11 (64-bit)**
2. Sistemde kurulu resmi **WireGuard for Windows** istemcisi (`C:\Program Files\WireGuard\wireguard.exe`)
3. Yalnızca yetkili ve izin verilen ağlara ait geçerli WireGuard `.conf` yapılandırma dosyaları

## Windows EXE Derleme (GitHub Actions)
1. Dosyaları GitHub deponuza yükleyin.
2. **Actions** sekmesinden `Build SakirVPN Windows EXE` iş akışının tamamlanmasını bekleyin.
3. Oluşan `SakirVPN-Windows-x64` paketini indirip `SakirVPN.exe` dosyasını yönetici olarak çalıştırın.
