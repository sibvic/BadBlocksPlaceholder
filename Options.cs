using CommandLine;

namespace BadBlocksPlaceholder
{
    // The second argument of Verb marks it as the default one, so it may be omitted: BadBlocksPlaceholder e:\ 1024
    [Verb("fill", true, HelpText = "Fills all free space on the drive with files of the specified size, then reads them. Files that read without errors are deleted, others are left in <drive>\\BadBlockPlaceholders\\yyyyMMdd. Example: BadBlocksPlaceholder e:\\ 1024")]
    class FillOptions
    {
        [Value(0, Required = true, MetaName = "drive", HelpText = "Drive to fill, for example e:\\")]
        public string Drive { get; set; }

        [Value(1, Required = true, MetaName = "block size in KB", HelpText = "Size of the files to create, in KB")]
        public int BlockSizeKb { get; set; }
    }

    [Verb("clean", HelpText = "Re-tests files in the folder and deletes the ones without reading errors. Example: BadBlocksPlaceholder clean e:\\BadBlockPlaceholders\\20190110")]
    class CleanOptions
    {
        [Value(0, Required = true, MetaName = "BadBlockPlaceholders folder", HelpText = "Path to a BadBlockPlaceholders\\yyyyMMdd folder, for example e:\\BadBlockPlaceholders\\20190110")]
        public string Folder { get; set; }
    }
}
