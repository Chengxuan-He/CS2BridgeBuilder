# Asset color persistence check

Run `dotnet run --project tools/AssetColorsCheck -c Release`.

This check links the production palette reader, commit handler, Surface writer, owner path checks and rollback code. Managed boundary doubles cover current and Reset palettes, original source retention, zero selection ranges, linear RGB conversion, alpha and unrelated-byte preservation, and repeat-patch no-op behavior.

The commit cases change the live graph after selection and exercise absent optional lists, missing required children, invalid color channels, incomplete Surface data, cross-owner targets and failed native refresh. The creation checks cover a 50,000-level section chain with cycles, same-name borrowed renders, foreign ColorProperties, mixed Surface ownership and read-only dependency copies. Each run creates a private temporary directory for file and rollback checks. No player assets are read or written. Native Prefab serialization, full startup inspection, ECS updates and GPU rendering require separate game acceptance.

To additionally exercise real native Surface serialization, append paths to isolated copies of NetworkPalette `.Surface` files after `--`. The tool reads them without modifying them and checks palette writes against copies held in memory. The baseline test does not include those external fixtures; report the actual assertion count and fixture provenance separately.
