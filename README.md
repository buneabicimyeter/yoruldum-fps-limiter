# Yoruldum FPS Limiter

[English](#english)

**Verbsly Racing** FiveM sunucusu için hazırlanmış, basit bir FPS sınırlama programı.

![Yoruldum FPS Limiter](docs/screenshot.png)

## Neden gerekli?

Oyuncuların FPS değerleri birbirinden çok farklı olunca yarış ve kovalamacalarda senkronizasyon sorunları çıkabiliyor. Bunun önüne geçmek için sunucuda oynarken FPS'inizi belirtilen seviyede sabitlemeniz gerekiyor.

**Şu anki seviye: 60 FPS**

## Kullanım

1. **Releases** sayfasından `yoruldum-fps-limiter.exe` dosyasını indirip açın. Kurulum yok.
2. 60 hazır yazılı gelir. **Sınırla** düğmesine basın.
3. Oyuna girin. FiveM açılınca sınır kendiliğinden devreye girer, kapanınca kalkar. Oyun zaten açıksa kapatıp yeniden açın. AMD kartlarda buna gerek yok.

Oynarken programı açık bırakın. Simge durumuna küçültürseniz saatin yanında çalışmaya devam eder. **Windows ile başlat** seçeneğini açarsanız her seferinde elle açmanız gerekmez. Programı kapattığınızda veya **Sınırı kaldır** dediğinizde önceki ayarlarınız geri yüklenir. NVIDIA ve Intel'de açık olan oyun, yeniden başlatılana kadar sınırlı kalabilir.

## Gereksinimler

- 64 bit Windows 10 veya 11
- Güncel sürücüsü kurulu bir ekran kartı:

| Marka | Kullandığı sürücü ayarı | Durum |
| --- | --- | --- |
| AMD | Radeon Chill | FiveM'de denendi (RX 6600) |
| NVIDIA | Maksimum Kare Hızı | RTX 3090 ile denendi (teşekkürler Sercio) |
| Intel | Kare sınırı (Intel Graphics Control Library) | Gerçek kartta henüz denenmedi |

Birden fazla ekran kartı varsa sınır, destekleyenlerin hepsine uygulanır.

Program kartınızda çalışmazsa sınırı elle de ayarlayabilirsiniz. NVIDIA'da: **NVIDIA Denetim Masası → 3D ayarlarını yönet → Maksimum Kare Hızı → 60**.

## Bilmeniz gerekenler

- Sınır yalnızca FiveM açıkken uygulanır, ama o sırada açık olan diğer oyunları da etkiler. **Yalnızca FiveM açıkken sınırla** seçeneğini kapatırsanız sınır her zaman uygulanır.
- Program açılışta yeni sürüm var mı diye GitHub'a bakar. Başka hiçbir yere veri göndermez.
- Sorun yaşarsanız **Bilgileri kopyala** deyip bize yapıştırın. Program ve Windows sürümünü, ekran kartını, sürücüsünü ve son hatayı kopyalar.
- AMD'de Radeon Chill, Anti-Lag ve Boost ile aynı anda çalışmaz. Program bunları kapatır, sınırı kaldırdığınızda geri açar.
- Program oyunun dosyalarına veya belleğine dokunmaz. Yalnızca ekran kartı sürücüsündeki ayarı değiştirir.
- NVIDIA'da FiveM için ayrıca bir program profili açıp kare hızı belirlediyseniz o ayar geçerli olur.
- Program görev yöneticisinden zorla kapatılırsa veya bilgisayar aniden kapanırsa sınır açık kalır. Programı yeniden açtığınızda eski ayarlarınız geri yüklenir.
- "Sürücü izin vermedi" uyarısı çıkarsa programı yönetici olarak çalıştırın.
- İmzasız olduğu için Windows ilk açılışta uyarı gösterebilir. İsterseniz kaynak koddan kendiniz derleyebilirsiniz.

## Derleme

`build.bat` dosyasını çalıştırın. Windows'la gelen .NET Framework derleyicisini kullanır, ayrıca bir şey kurmanız gerekmez. Program `dist` klasöründe oluşur.

---

## English

A simple FPS limiter made for the **Verbsly Racing** FiveM server.

### Why do I need it?

When players run at very different frame rates, races and chases can suffer from sync issues. To prevent this, you need to lock your FPS to the required level while playing on the server.

**Current level: 60 FPS**

### Usage

1. Download `yoruldum-fps-limiter.exe` from the **Releases** page and open it. There is nothing to install.
2. 60 is already filled in. Click **Apply limit**.
3. Join the game. The limit turns on when FiveM starts and off when it closes. If the game is already running, restart it. This is not needed on AMD cards.

Keep the program open while you play. If you minimize it, it keeps running next to the clock. Turn on **Start with Windows** if you do not want to open it every time. Closing it or clicking **Remove limit** restores your previous settings. On NVIDIA and Intel, a game that is already running may stay limited until you restart it.

### Requirements

- 64-bit Windows 10 or 11
- A graphics card with an up-to-date driver:

| Brand | Driver setting used | Status |
| --- | --- | --- |
| AMD | Radeon Chill | Tested in FiveM (RX 6600) |
| NVIDIA | Max Frame Rate | Tested on an RTX 3090 (thanks, Sercio) |
| Intel | Frame limit (Intel Graphics Control Library) | Not yet tested on a real card |

If you have more than one graphics card, the limit is applied to every supported one.

If the program does not work with your card, you can set the limit yourself. On NVIDIA: **NVIDIA Control Panel → Manage 3D settings → Max Frame Rate → 60**.

### Good to know

- The limit is only applied while FiveM is running, but it also affects any other game open at that time. Turn off **Limit only while FiveM is running** to apply it all the time.
- The program checks GitHub for a new version when it starts. It sends no data anywhere else.
- If something goes wrong, click **Copy details** and paste the result to us. It copies the program and Windows versions, your graphics card, its driver and the last error.
- On AMD, Radeon Chill cannot run together with Anti-Lag or Boost. The program turns them off and turns them back on when you remove the limit.
- The program does not touch the game's files or memory. It only changes a setting in the graphics driver.
- On NVIDIA, a frame rate set in a separate program profile for FiveM takes priority over this limit.
- If the program is force-closed from Task Manager or the PC loses power, the limit stays on. Opening the program again restores your previous settings.
- If you see "The driver denied access", run the program as administrator.
- The program is unsigned, so Windows may show a warning the first time. You can also build it from source.

### Build

Run `build.bat`. It uses the .NET Framework compiler that comes with Windows, so there is nothing else to install. The program is created in the `dist` folder.
