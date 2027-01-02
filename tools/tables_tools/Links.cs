namespace Tables;

/// <summary>The writer's own folder holds plain folders and files alone: a link in it would send a read or a write somewhere else.</summary>
public static class Links
{
    /// <summary>A fault when the folder, or anything in it at any depth, is a reparse point. Nothing is followed.</summary>
    public static void Refuse(string folder)
    {
        if (!Path.Exists(folder))
        {
            return;
        }

        var left = new Stack<FileSystemInfo>([new DirectoryInfo(folder)]);
        while (left.TryPop(out var next))
        {
            if (next.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                throw new Fault("a folder or a file of the core is a link");
            }

            if (next is DirectoryInfo inside)
            {
                foreach (var one in inside.EnumerateFileSystemInfos())
                {
                    left.Push(one);
                }
            }
        }
    }
}
