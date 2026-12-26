
<h1 align="center">Iron Dawn: 1939</h1>
<p align="center"><b>Demir Şafak</b> · Mobil için 3D İkinci Dünya Savaşı strateji oyunu</p>

<p align="center">
  <a href="https://github.com/jameshetfield4life/Iron-dawn/releases"><b>⬇️ APK İndir</b></a>
</p>

---

## Oyun hakkında

1 Ocak 1939. Bir ülke seç, sanayini kur, ordunu ve donanmanı yönet, odak ağacında ilerle ve tarihi yeniden yaz.

## Özellikler

- 🗺️ **3D dünya haritası:** tüm dünya, gerçek yükseklik ve uydu verisiyle
- ⚔️ **3D birlikler:** piyade, tank, uçak, savaş gemisi ve nakliye gemisi
- 🏙️ **Detaylı şehirler:** kilise, cami, pagoda, gökdelen, fabrika
- 🌳 **Odak ağaçları:** Almanya, Türkiye, SSCB, ABD, Britanya, Fransa, İtalya ve Polonya için özel
- 🕊️ **Barış müzakereleri** ve barış konferansı
- 🔀 **Gerçek** veya **alternatif** senaryo
- 🤝 **Strateji:** diplomasi, ittifaklar, üretim, inşaat, kararlar ve tarihsel olaylar
- 🚩 **59 ülke bayrağı**, mobil uyumlu arayüz, ses ve müzik

## Kurulum

1. [Releases](https://github.com/jameshetfield4life/Iron-dawn/releases) sayfasından en yeni `IronDawn.apk` dosyasını indir.
2. Eski bir sürüm yüklüyse önce kaldır.
3. APK'yı aç, istenirse "bilinmeyen kaynak" izni ver.

**Gereksinim:** Android 7.0+, 64 bit (ARM64)

## Nasıl oynanır

| Hareket | Ne yapar |
|---|---|
| Sürükle / iki parmakla yakınlaştır | Haritada gez |
| Eyalete dokun | Bilgi, inşaat, birlik konuşlandırma |
| Birlik bayrağına dokun, sonra hedefe dokun | Birlikleri hareket ettir |
| Sağ alttaki düğmeler | Zamanı başlat, durdur, hızlandır |
| Sol alttaki menü | Odak, Üretim, Diplomasi, Kararlar |

---

## Geliştiriciler için

Unity 6 (6000.0.x), C#.

**GitHub Actions ile APK:** repo ayarlarında `UNITY_EMAIL` ve `UNITY_PASSWORD` secret'larını ekle, ardından *Actions → Build Android APK → Run workflow*.

**Yerelde:** Unity Hub ile aç, menüden *Iron Dawn → Build Android APK*.

**Varlıkları yeniden üretme** (`Tools/`):

```bash
python3 Tools/generate_map.py ne_10m_admin_1_states_provinces.geojson Assets/Resources/Data <three-globe>/example/img
python3 Tools/generate_models.py Assets/Resources/Models
python3 Tools/generate_flags.py  Assets/Resources/Flags
python3 Tools/generate_icons.py  Assets/Resources/Icons
python3 Tools/generate_audio.py  Assets/Resources/Audio
```

Harita verisi: [Natural Earth](https://www.naturalearthdata.com/) (public domain). Yükseklik ve uydu görüntüsü: NASA kaynaklı, [three-globe](https://github.com/vasturiano/three-globe) paketinden.
