# MetadataExtractor CLI (`mex`)

Read metadata from image, video, and audio files on the command line. The tool
requires the .NET 8 runtime.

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

See the [MetadataExtractor project](https://github.com/drewnoakes/metadata-extractor-dotnet)
for supported formats and library documentation.
