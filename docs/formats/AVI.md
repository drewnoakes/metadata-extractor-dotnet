# AVI

AVI video timing comes from the `strh` stream header. Its `dwLength`, `dwScale`,
and `dwRate` fields are unsigned 32-bit integers. The duration in seconds is
`dwLength * dwScale / dwRate`.

## .NET video duration

`AviDirectory.TagDuration` stores a `TimeSpan` with fractional seconds. Use
`GetObject` for the value or `GetDescription` for the display string. The
description rounds to whole seconds (midpoints to even) and displays total
elapsed hours, so a 25-hour duration is `25:00:00`, not `01:00:00`.

A zero rate or scale, or a duration outside the range of `TimeSpan`, produces
a directory error instead of a duration for that stream.

## Reference

- [Microsoft AVISTREAMHEADER documentation](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/api/aviriff/ns-aviriff-avistreamheader)
