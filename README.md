# Iron Dawn: 1939 (Demir Şafak)

Unity 6 ile yazılmış, mobil için 2. Dünya Savaşı stratejisi. 3D harita, 3D birlikler, odak ağaçları (Almanya ve Türkiye tam).

## APK alma (GitHub Actions)
1. Bu klasörü GitHub'a push et.
2. Repo > Settings > Secrets > Actions: `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD` ekle
   (GameCI lisans rehberi: https://game.ci/docs/github/activation).
3. Actions > "Build Android APK" > Run workflow. Bitince Artifacts'tan `IronDawn-APK` indir.

## Yerelde
Unity Hub ile 6000.0.x sürümünde aç, menüden **Iron Dawn > Build Android APK**.

## Harita verisini yeniden üretme
`python3 Tools/generate_map.py ne_10m_admin_1_states_provinces.geojson Assets/Resources/Data` (Natural Earth, public domain).
