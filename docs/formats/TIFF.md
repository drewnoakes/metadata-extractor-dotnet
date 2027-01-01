# TIFF and BigTIFF

TIFF stores tags in image file directories (IFDs). Tags may point to SubIFDs, and
each IFD can link to a follower IFD. DNG and many camera RAW formats use TIFF;
JPEG Exif segments also contain TIFF-formatted metadata.

## ASCII fields

TIFF ASCII fields may contain multiple NUL-terminated strings (TIFF 6.0,
pages 15–16), and the field's count includes the terminators. Both
implementations retain every counted byte, including terminators and any
later strings. Text and numeric conversions decode the value and use only the
characters before the first NUL character. References into the GeoTIFF
`GeoAsciiParams` pool are limited to the bytes before its first NUL.

## .NET parsing behavior

`StringValue.Bytes` and `GetByteArray` expose all bytes counted by an ASCII
field. `GetString`, `StringValue.ToString()` and numeric conversions stop at the
first NUL character. This applies to every `StringValue`, not only TIFF values.

`TiffReader` traverses standard SubIFD and follower links depth-first using an
explicit stack. Long follower chains and deeply nested SubIFDs therefore do not
consume the CLR call stack, and there is no fixed traversal-depth limit. This
applies to classic TIFF and BigTIFF, including TIFF embedded in Exif.

Suspended directories retain their tag tables and read contexts on the heap.
Child IFDs finish before their parents resume, preserving handler callback order,
directory parents, and per-IFD byte-order overrides. Pending `EndingIfd` callbacks
also run when reading throws. Cycle detection uses the global offset and handler
directory kind. Reader contexts that change byte order or shift the base offset
share the same visited IFD set for the entire walk, including maker-note IFDs.

`TiffReaderContext` is a sealed class constructed with a reader. Custom
`ITiffHandler` implementations pass its reference by value in TIFF callbacks
(remove `in` from existing callback signatures).

Custom tag handlers may call `ProcessIfd` themselves (for example, for maker
notes). Those calls remain synchronous; the explicit stack covers the reader's
standard SubIFD and follower traversal, not arbitrary handler recursion.

## Related documentation

- [DNG](DNG.md)
- [Java traversal fix](https://github.com/drewnoakes/metadata-extractor/pull/750):
  the source of the explicit-stack approach and synthetic regression cases.

## References

- [TIFF 6.0 specification](https://www.itu.int/itudoc/itu-t/com16/tiff-fx/docs/tiff6.pdf)
- [BigTIFF design](https://libtiff.gitlab.io/libtiff/specification/bigtiff.html)
