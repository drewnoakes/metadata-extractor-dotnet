# Canon CR3

CR3 uses the ISO base media file format with Canon-specific UUID boxes containing
TIFF metadata, XMP, and embedded JPEG images. Read [ISO base media / MP4](MP4.md)
and [QuickTime](QUICKTIME.md) when changing shared box traversal.

## Metadata layout

The Canon main-metadata UUID (`85c0b687-820f-11e0-8111-f4ce462b6a48`) inside
`moov` contains:

| Box | Metadata |
| --- | --- |
| `CMT1` | Exif IFD0 |
| `CMT2` | Exif SubIFD |
| `CMT3` | Canon makernotes |
| `CMT4` | GPS |
| `CNCV` | Canon compressor version |
| `THMB` | Embedded thumbnail dimensions |

The top-level XMP UUID (`be7acfcb-97a9-42e8-9c71-999491e3afac`) contains an XMP
packet. The preview UUID (`eaf42b5e-1c98-4b88-b9fb-b7dc406e4d16`) has an
eight-byte preamble followed by a `PRVW` box containing preview dimensions.
Reading these dimensions does not extract the embedded JPEG images.

Each CMT box contains a self-contained TIFF byte stream. Both implementations
reuse their TIFF/Exif readers with the appropriate root directory rather than
implementing a separate CR3 TIFF decoder. Parsing is bounded to the CMT payload,
so TIFF offsets cannot escape into another box. TIFF and I/O failures are
reported while allowing subsequent metadata to be read.

## .NET implementation

`ImageMetadataReader` routes `FileType.Crx` to
`MetadataExtractor/Formats/QuickTime/QuickTimeMetadataReader.cs`. The existing
TIFF/Exif pipeline decodes CMT metadata into the corresponding Exif, Canon
makernote, and GPS directories; `XmpReader` decodes XMP.

CMT2 and CMT4 roots are linked to an unambiguous CMT1 root from the same Canon
UUID, and CMT3 roots are linked to an unambiguous CMT2 root. These relationships
are resolved after reading the UUID, independently of atom order, including for
partially decoded payloads. Missing or duplicate parents are not guessed.

`MetadataExtractor/Formats/Cr3/Cr3Directory.cs` exposes the compressor version
and thumbnail/preview dimensions. File-type brands remain in
`QuickTimeFileTypeDirectory`, preserving the existing .NET output.

Each CMT TIFF payload is buffered and parsed independently. TIFF offsets cannot
escape into another box, and per-block TIFF, I/O, and numeric-overflow failures
are reported without discarding subsequent metadata. CMT and compressor-version
payloads larger than 16 MiB are skipped with an error before buffering. Thumbnail
and preview JPEG payloads are skipped rather than read into memory.

## Java implementation

Java uses a dedicated reader in `Source/com/drew/imaging/cr3/`, shared ISO box
infrastructure in `Source/com/drew/imaging/isobmff/`, and directories in
`Source/com/drew/metadata/cr3/`. `ImageMetadataReader` routes `FileType.Crx` to
`Cr3MetadataReader`. File-type brands, compressor version, and thumbnail/preview
dimensions are stored in `Cr3Directory`; Exif, Canon makernotes, GPS, and XMP
remain in their corresponding metadata directories.

The initial reader from Java PR 731 used `IsoBoxWalker`. Java PR 766 replaced it
with the lazy `IsoBoxIterator` and path-registered readers in `Cr3Readers`.
Thumbnail and preview headers are read through bounded payload readers, and
the default readers skip the JPEG data. Java also records the offset and
length of usable thumbnail/preview images and supports callbacks that read
their bytes during the same traversal. Those location tags and callbacks
are not implemented by the .NET reader.

## Verified implementation differences

| Area | .NET | Java |
| --- | --- | --- |
| File-type brands | Kept in `QuickTimeFileTypeDirectory` | Included in `Cr3Directory` |
| CR3 tag identifiers | Compressor/dimension tags use identifiers 1-5 | Brands use 1-3; compressor/dimension tags use 4-8 |
| Thumbnail/preview locations | Not exposed | Offset and length tags for usable embedded images |
| Thumbnail/preview extraction | Dimensions only | Optional streaming image callbacks in addition to dimensions and locations |
| Compressor version | ASCII, terminated at the first NUL | Removes trailing NUL bytes and decodes using the default Java charset |

Different tag names and identifiers do not prevent equivalent metadata. However,
directory grouping, counts, parent relationships, value placement, validation,
and resource limits still need cross-language reconciliation. The differences
above are not a claim of full parity. Compare identical bytes and the applicable
specification before changing them.

## References

- [Canon CR3 format research](https://github.com/lclevy/canon_cr3)
- [Java CR3 implementation and parser regression fixes](https://github.com/drewnoakes/metadata-extractor/pull/731)
- [Java lazy ISO box traversal and CR3 image locations](https://github.com/drewnoakes/metadata-extractor/pull/766)
