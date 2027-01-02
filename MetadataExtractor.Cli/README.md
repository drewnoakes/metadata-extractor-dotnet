# `mex` &mdash; MetadataExtractor CLI

Read metadata from image, video, and audio files on the command line. The tool
requires the .NET 10 runtime.

```sh
dotnet tool install --global MetadataExtractor.Cli
dotnet tool update --global MetadataExtractor.Cli
```

Pass one or more file paths to `mex`. Use `--hex` to show tag IDs in hexadecimal
or `--markdown` to print a Markdown table.

```sh
mex photo.jpg
mex --hex photo.jpg video.mp4
mex --markdown photo.jpg
```

To process many files, combine `mex` with tools such as `fd` and `xargs`. If a
file can't be read, `mex` reports the error, continues with the remaining files,
and exits with code 1.

```sh
fd -e jpg -e heic -0 . ~/Pictures | xargs -0 mex --
```

### File outline

`mex outline` lists JPEG segments in file order before the first image scan.
It shows each segment's marker, payload offset, and payload length without
writing segment files. Other file types are not yet supported.

```sh
mex outline photo.jpg
mex outline photo.jpg --hex --markdown
```

Use `--hex` for hexadecimal numbers and `--markdown` for a Markdown table.

Arguments after `--` are always treated as file names. For example,
`mex -- outline` reads metadata from a file named `outline`.

See the [MetadataExtractor project](https://github.com/drewnoakes/metadata-extractor-dotnet)
for supported formats and library documentation.
