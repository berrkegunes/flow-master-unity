# FlowMaster (Unity C#)

Unity (URP) ve C# ile geliştirilmiş, siberpunk temalı 3D akış ve yönlendirme bulmaca oyunu prototipidir.

## Özellikler

- **Deterministik Simülasyon Motoru (`SimulationEngine.cs`, `PathPreviewer.cs`):** Grid tabanlı yönlendirici karolar, renk akışı ve çarpışma/çözüm simülasyonu.
- **ScriptableObject Seviye & Palet Mimarisi (`LevelDefinitionSO`, `ColorPaletteSO`, `PrototypeLevelFactory`):** Veri odaklı seviye tanımı ve tek tıkla sahne/materyal kurulum aracı (`FlowMasterSceneSetup.cs`).
- **Siberpunk Görsel Sunum:** Dikey ekran kamera uyumu (`PortraitCameraFitter`), dinamik karo/küre animasyonları (`TileView`, `SphereView`, `BoardView`) ve HUD arayüzü (`GameHudView`).

## Teknoloji Yığını

- **Oyun Motoru:** Unity (Universal Render Pipeline - URP)
- **Programlama Dili:** C# (Core / Data / Gameplay / Input / Presentation / Editor katmanlı mimari)

## Kurulum

1. Projeyi Unity Hub üzerinden açın.
2. Unity editöründe sahne kurulum aracını (`FlowMasterSceneSetup`) veya ana sahneyi çalıştırarak Play modunda oynayın.
