# Iron Dawn: 1939 (Demir Şafak)

Unity 6 ile yazılmış, mobil için 2. Dünya Savaşı stratejisi. 3D harita, 3D birlikler, odak ağaçları (Almanya ve Türkiye tam).

## APK alma (telefondan, bilgisayar gerekmez)
1. id.unity.com'dan ücretsiz Unity hesabı aç (e-posta + şifre ile, 2 adımlı doğrulama kapalı, şifrede özel karakter olmasın).
2. Repo > Settings > Secrets and variables > Actions: `UNITY_EMAIL` ve `UNITY_PASSWORD` ekle.
3. Actions > "Build Android APK" > Run workflow. Bitince `IronDawn-APK` dosyasını indir.

## Yerelde
Unity Hub ile 6000.0.x sürümünde aç, menüden **Iron Dawn > Build Android APK**.

## Harita verisini yeniden üretme
`python3 Tools/generate_map.py ne_10m_admin_1_states_provinces.geojson Assets/Resources/Data` (Natural Earth, public domain).
