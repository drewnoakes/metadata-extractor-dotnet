# Using the PowerShell cmdlets

The cmdlets are in `MetadataExtractor.PowerShell.dll`. Importing the core library
`MetadataExtractor.dll` alone does not register any commands.

## Build and read a file

Run these examples from the repository root in PowerShell 7.6 or later on Windows.
Use the same .NET SDK as for the [solution build](../README.md#building).

```powershell
dotnet build ./MetadataExtractor.PowerShell/MetadataExtractor.PowerShell.csproj -c Release
```

Keep the build output together so the module can resolve its dependencies.
Pass an absolute file path to the cmdlets. This example uses a test image from the repository.

```powershell
$build = Resolve-Path ./MetadataExtractor.PowerShell/bin/Release/net462
Import-Module (Join-Path $build 'MetadataExtractor.PowerShell.dll')
Get-Command -Module MetadataExtractor.PowerShell

$photo = (Resolve-Path ./MetadataExtractor.Tests/Data/withIptc.jpg).Path
$tags = Extract-Metadata -FilePath $photo
$tags | Where-Object Directory -eq 'IPTC'
$raw = Extract-Metadata -FilePath $photo -Raw
$raw | Select-Object Directory, Tag, RawValue
Show-JpegStructure -FilePath $photo
```

`Extract-Metadata` returns a collection with a `Description` for each entry.
Use `-Raw` to get `RawValue` instead. For XMP, the tag names include individual
property paths such as `dc:subject[1]` when present.

## Stage a local module

To try a module manifest, start a fresh PowerShell session after building.
This example copies the cmdlets, library and XMP dependency into a new directory.
PowerShell 7.6 supplies the .NET 10 runtime assemblies. Windows PowerShell 5.1
can list the commands and still fail to load dependencies when reading a file.

```powershell
$build = Resolve-Path ./MetadataExtractor.PowerShell/bin/Release/net462
$stage = [System.IO.Directory]::CreateTempSubdirectory().FullName
$module = New-Item -ItemType Directory -Path (Join-Path $stage 'MetadataExtractor.PowerShell')
foreach ($file in 'MetadataExtractor.PowerShell.dll', 'MetadataExtractor.dll', 'XmpCore.dll') {
    Copy-Item -LiteralPath (Join-Path $build $file) -Destination $module.FullName -ErrorAction Stop
}

$manifest = @{
    Path = Join-Path $module.FullName 'MetadataExtractor.PowerShell.psd1'
    RootModule = 'MetadataExtractor.PowerShell.dll'
    ModuleVersion = '0.0.1'
    Author = 'Drew Noakes and contributors'
    Description = 'Read file metadata and inspect JPEG segments.'
    PowerShellVersion = '7.6'
    CmdletsToExport = 'Extract-Metadata', 'Show-JpegStructure'
    FunctionsToExport = @()
    AliasesToExport = @()
    VariablesToExport = @()
}
New-ModuleManifest @manifest
Test-ModuleManifest -Path $manifest.Path
Import-Module $manifest.Path
Extract-Metadata -FilePath (Resolve-Path ./MetadataExtractor.Tests/Data/withIptc.jpg).Path
```

If [`Compress-PSResource`](https://learn.microsoft.com/powershell/module/microsoft.powershell.psresourceget/compress-psresource)
is available, create a local `.nupkg` from the staged directory.

```powershell
Compress-PSResource -Path $module.FullName -DestinationPath $stage -PassThru
```

This creates a local test package only. For a release, keep the module GUID stable,
choose a release version and include the applicable license files.
