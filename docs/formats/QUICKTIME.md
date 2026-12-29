# QuickTime

QuickTime files contain a hierarchy of atoms. Atoms share a size/type header,
but their payloads depend on the atom type. An atom may be a leaf or a container.
Handler context matters: atoms with the same name may need different decoding
depending on their enclosing media or metadata handler.

## Implementation mapping

- Java: `Source/com/drew/imaging/quicktime/` traverses atoms using handlers in
  `Source/com/drew/metadata/mov/`, including the `media` and `metadata` packages.
  The handler-based implementation selects how nested atoms are interpreted.
- .NET: `MetadataExtractor/Formats/QuickTime/` uses callbacks for traversal and
  metadata extraction. This reader also handles MP4 metadata.

The Java handler architecture is not a requirement for the .NET implementation.
Shared container terminology does not imply equivalent supported tags or media
properties. Compare those individually against the specification and identical
inputs before claiming a capability gap.

## Directory relationships

Java's media and metadata handler directories identify the concrete QuickTime
directory whose handler selected them as their parent. Sibling tracks remain
siblings beneath that directory; unknown handler types do not create a
self-parent. These links provide logical file-level grouping beneath an
aggregate QuickTime directory, not an exact atom-containment tree. This does not
add a directory for every container atom or give Java the same directory layout
as .NET.

## Canon CR3 directory relationships

Canon's main UUID container stores separate TIFF payloads in CMT1 (IFD0),
CMT2 (Exif SubIFD), CMT3 (Canon makernote), and CMT4 (GPS). Their directory
relationships follow the Exif model: CMT2 and CMT4 are children of CMT1, and
CMT3 is a child of CMT2.

Both implementations capture the actual roots produced by those payloads and
resolve these links within the same UUID after reading its children. Atom order
does not matter. A missing or duplicated parent payload does not cause a lookup
in another UUID or an arbitrary choice between candidate parents. Nested TIFF
relationships are retained.

- .NET reads these payloads through the QuickTime reader. CMT roots without an
  unambiguous Exif parent remain roots; they are not attached to `Cr3Directory`,
  which stores CR3-specific container fields.
  The public `QuickTimeTiffHandler<T>` type and constructor are unchanged.
- Java uses the separate `imaging/cr3/` reader. Its `Cr3Directory` represents
  the enclosing container and remains the parent when an Exif parent cannot
  be selected unambiguously.

## References

- [QuickTime file format specification](https://developer.apple.com/library/archive/documentation/QuickTime/QTFF/)
- [Media data structures](https://developer.apple.com/library/archive/documentation/QuickTime/QTFF/QTFFChap3/qtff3.html)
- [Metadata atoms](https://developer.apple.com/library/archive/documentation/QuickTime/QTFF/Metadata/Metadata.html)

[ISO base media / MP4](MP4.md) describes the related box format and the different
Java/.NET package layouts.

[Canon CR3](CR3.md) describes the Canon-specific metadata also read by the .NET
QuickTime implementation.
