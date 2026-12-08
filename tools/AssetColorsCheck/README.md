# Asset color persistence check

Run `dotnet run --project tools/AssetColorsCheck -c Release`.

This source-links the production native palette writer and Surface byte patch. Managed boundary doubles cover current/Reset palettes, original source retention, zero selection ranges, linear RGB conversion, alpha and unrelated-byte preservation, and repeat-patch no-op behavior. It does not execute native Prefab serialization, the complete startup inspection, ECS updates or GPU rendering; those require game acceptance. No player assets are read or written.

To additionally exercise real native Surface serialization, append paths to isolated copies of NetworkPalette `.Surface` files after `--`. The tool reads them without modifying them and checks palette writes against copies held in memory. The baseline test does not include those external fixtures; report the actual assertion count and fixture provenance separately.
