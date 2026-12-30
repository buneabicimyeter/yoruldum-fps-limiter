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
3. Oyuna girin. Oyun zaten açıksa kapatıp yeniden açın. AMD kartlarda buna gerek yok.

Programı kapatsanız da sınır açık kalır. Oyundan sonra **Sınırı kaldır** derseniz önceki ayarlarınız geri yüklenir.

## Gereksinimler

- 64 bit Windows 10 veya 11
- Güncel sürücüsü kurulu bir ekran kartı:

| Marka | Kullandığı sürücü ayarı | Durum |
| --- | --- | --- |
| AMD | Radeon Chill | FiveM'de denendi (RX 6600) |
| NVIDIA | Maksimum Kare Hızı | Gerçek kartta henüz denenmedi |
| Intel | Kare sınırı (Intel Graphics Control Library) | Gerçek kartta henüz denenmedi |

Birden fazla ekran kartı varsa sınır, destekleyenlerin hepsine uygulanır.

Program kartınızda çalışmazsa sınırı elle de ayarlayabilirsiniz. NVIDIA'da: **NVIDIA Denetim Masası → 3D ayarlarını yönet → Maksimum Kare Hızı → 60**.

## Bilmeniz gerekenler

- Sınır yalnızca FiveM'e değil, bütün oyunlara uygulanır.
- AMD'de Radeon Chill, Anti-Lag ve Boost ile aynı anda çalışmaz. Program bunları kapatır, sınırı kaldırdığınızda geri açar.
- Program oyunun dosyalarına veya belleğine dokunmaz. Yalnızca ekran kartı sürücüsündeki ayarı değiştirir.
- NVIDIA'da FiveM için ayrıca bir program profili açıp kare hızı belirlediyseniz o ayar geçerli olur.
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
3. Join the game. If it is already running, restart it. This is not needed on AMD cards.

The limit stays on after you close the program. Click **Remove limit** when you are done to restore your previous settings.

### Requirements

- 64-bit Windows 10 or 11
- A graphics card with an up-to-date driver:

| Brand | Driver setting used | Status |
| --- | --- | --- |
| AMD | Radeon Chill | Tested in FiveM (RX 6600) |
| NVIDIA | Max Frame Rate | Not yet tested on a real card |
| Intel | Frame limit (Intel Graphics Control Library) | Not yet tested on a real card |

If you have more than one graphics card, the limit is applied to every supported one.

If the program does not work with your card, you can set the limit yourself. On NVIDIA: **NVIDIA Control Panel → Manage 3D settings → Max Frame Rate → 60**.

### Good to know

- The limit applies to every game, not just FiveM.
- On AMD, Radeon Chill cannot run together with Anti-Lag or Boost. The program turns them off and turns them back on when you remove the limit.
- The program does not touch the game's files or memory. It only changes a setting in the graphics driver.
- On NVIDIA, a frame rate set in a separate program profile for FiveM takes priority over this limit.
- If you see "The driver denied access", run the program as administrator.
- The program is unsigned, so Windows may show a warning the first time. You can also build it from source.

### Build

Run `build.bat`. It uses the .NET Framework compiler that comes with Windows, so there is nothing else to install. The program is created in the `dist` folder.
