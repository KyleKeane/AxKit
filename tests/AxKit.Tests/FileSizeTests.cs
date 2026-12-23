using AxKit.Core;

namespace AxKit.Tests;

public class FileSizeTests
{
    [Theory]
    [InlineData(0, "0 bytes")]
    [InlineData(1, "1 byte")]
    [InlineData(512, "512 bytes")]
    [InlineData(12 * 1024, "12 KB")]
    [InlineData(1258291, "1.2 MB")]
    [InlineData(3758096384, "3.5 GB")]
    // The unit is chosen after the rounding: never "1024 KB" or "1024 MB".
    [InlineData(1024, "1 KB")]
    [InlineData(1024 * 1024 - 1, "1 MB")]
    [InlineData(1024 * 1024, "1 MB")]
    [InlineData(1024L * 1024 * 1024 - 1, "1 GB")]
    [InlineData(1024L * 1024 * 1024, "1 GB")]
    [InlineData(1023 * 1024, "1023 KB")]
    // The examples of a process's memory in axProcess's SPEC PR-3.1.
    [InlineData(900L * 1024, "900 KB")]
    [InlineData(350L * 1024 * 1024, "350 MB")]
    [InlineData(367420211L, "350.4 MB")]
    [InlineData(1288490189L, "1.2 GB")]
    public void Sizes_read_as_people_say_them(long bytes, string expected)
    {
        Assert.Equal(expected, FileSize.Text(bytes));
    }
}
