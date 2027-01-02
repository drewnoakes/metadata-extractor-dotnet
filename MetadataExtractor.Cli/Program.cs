// Copyright (c) Drew Noakes and contributors. All Rights Reserved. Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Globalization;
using System.Reflection;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.Xmp;

/*
 * metadata-extractor foo.jpg
 * metadata-extractor foo.jpg --extract-thumb foo.thumb.jpg
 * metadata-extractor --recursive /foo --format
 */

namespace MetadataExtractor.Cli;

internal static class Program
{
    private static int Main(string[] args)
    {
#if NETFRAMEWORK
        System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        System.Threading.Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;
#else
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
#endif
#if !NET35
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
#endif
        return args.Length > 0 && args[0] == "outline"
            ? OutlineCommand.Run(args.Skip(1))
            : ProcessFileList(args);
    }

    /// <summary>An application entry point.</summary>
    /// <remarks>
    /// Takes the name of one or more files as arguments and prints the contents of all
    /// metadata directories to standard out.
    /// <para />
    /// If <c>--markdown</c> is passed, then output will be in markdown format.
    /// <para />
    /// If <c>--hex</c> is passed, then the ID of each tag will be displayed in hexadecimal.
    /// <para />
    /// Arguments after <c>--</c> are always treated as file names.
    /// </remarks>
    /// <param name="argArray">the command line arguments</param>
    /// <exception cref="MetadataException"/>
    /// <exception cref="IOException"/>
    private static int ProcessFileList(string[] argArray)
    {
        List<string> args = [];
        bool markdownFormat = false;
        bool showHex = false;
        bool endOfOptions = false;

        foreach (string arg in argArray)
        {
            if (!endOfOptions)
            {
                switch (arg)
                {
                    case "--":
                        endOfOptions = true;
                        continue;
                    case "--markdown":
                        markdownFormat = true;
                        continue;
                    case "--hex":
                        showHex = true;
                        continue;
                }
            }

            args.Add(arg);
        }

        if (args.Count == 0)
        {
            Console.Out.WriteLine("MetadataExtractor {0}", Assembly.GetEntryAssembly()?.GetName().Version);
            Console.Out.WriteLine();
            Console.Out.WriteLine($"Usage: {Path.GetFileName(Process.GetCurrentProcess().MainModule?.FileName)} [--markdown] [--hex] [--] <filename> [<filename> ...]");
            Console.Out.WriteLine($"       {OutlineCommand.Usage}");

            if (Debugger.IsAttached)
                Console.ReadLine();

            Environment.Exit(1);
        }

        bool anyFailed = false;

        foreach (var filePath in args)
        {
            var stopwatch = Stopwatch.StartNew();

            if (!markdownFormat && args.Count > 1)
                Console.Out.WriteLine("\n***** PROCESSING: {0}", filePath);

            IEnumerable<Directory> directories;

            try
            {
                directories = ImageMetadataReader.ReadMetadata(filePath);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine($"Cannot read '{filePath}': {e}");
                anyFailed = true;
                continue;
            }

            if (!markdownFormat)
                Console.Out.WriteLine("Processed {0:#,##0.##} MB file in {1:#,##0.##} ms\n", new FileInfo(filePath).Length / (1024d * 1024), stopwatch.Elapsed.TotalMilliseconds);

            if (markdownFormat)
            {
                var fileName = Path.GetFileName(filePath);
                var urlName = Uri.EscapeDataString(filePath).Replace("%20", "+");
                var exifIfd0Directory = directories.OfType<ExifIfd0Directory>().FirstOrDefault();
                var make = exifIfd0Directory is null ? string.Empty : exifIfd0Directory.GetString(ExifDirectoryBase.TagMake);
                var model = exifIfd0Directory is null ? string.Empty : exifIfd0Directory.GetString(ExifDirectoryBase.TagModel);
                Console.Out.WriteLine();
                Console.Out.WriteLine("---");
                Console.Out.WriteLine();
                Console.Out.WriteLine("# {0} - {1}", make, model);
                Console.Out.WriteLine();
                Console.Out.WriteLine("<a href=\"https://raw.githubusercontent.com/drewnoakes/metadata-extractor-images/main/{0}\">", urlName);
                Console.Out.WriteLine("<img src=\"https://raw.githubusercontent.com/drewnoakes/metadata-extractor-images/main/{0}\" width=\"300\"/><br/>", urlName);
                Console.Out.WriteLine(fileName);
                Console.Out.WriteLine("</a>");
                Console.Out.WriteLine();
                Console.Out.WriteLine("Directory | Tag Id | Tag Name | Extracted Value");
                Console.Out.WriteLine(":--------:|-------:|----------|----------------");
            }

            // iterate over the metadata and print to standard out
            foreach (var directory in directories)
            {
                foreach (var tag in directory.Tags)
                {
                    string? description;
                    try
                    {
                        description = tag.Description;

                        // truncate the description if it's too long
                        if (description is { Length: > 1024 })
                            description = description.Substring(0, 1024) + "...";
                    }
                    catch (Exception e)
                    {
                        description = $"EXCEPTION: {e.Message}";
                    }

                    Console.Out.WriteLine(
                        markdownFormat
                            ? "{0}|0x{1:X}|{2}|{3}"
                            : showHex
                                ? "[{0} - {1:X4}] {2} = {3}"
                                : "[{0}] {2} = {3}",
                        directory.Name,
                        tag.Type,
                        tag.Name,
                        description);
                }

                if (directory is XmpDirectory { XmpMeta: { } } xmpDirectory)
                {
                    foreach (var property in xmpDirectory.XmpMeta.Properties)
                    {
                        Console.Out.WriteLine(
                            markdownFormat
                                ? "{0}||{1} {2}|{3}"
                                : "[{0}] {1} {2} = {3}",
                            directory.Name,
                            property.Namespace,
                            property.Path,
                            property.Value);
                    }
                }

                // print out any errors
                foreach (var error in directory.Errors)
                    Console.Error.WriteLine("ERROR: {0}", error);
            }
        }

        if (Debugger.IsAttached)
            Console.ReadLine();

        return anyFailed ? 1 : 0;
    }
}
