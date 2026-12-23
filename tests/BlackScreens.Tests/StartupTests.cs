using BlackScreensWPF;
using Xunit;

public class StartupTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData(new byte[0], false)]
    [InlineData(new byte[] { 2, 0, 0, 0 }, false)]
    [InlineData(new byte[] { 6, 0, 0, 0 }, false)]
    [InlineData(new byte[] { 3, 0, 0, 0, 1 }, true)]
    [InlineData(new byte[] { 7, 0, 0, 0, 1 }, true)]
    public void Reads_the_choice_made_in_windows(byte[]? approved, bool switchedOff) =>
        Assert.Equal(switchedOff, StartupService.IsSwitchedOffInWindows(approved));
}
