using System.Collections.Concurrent;
using SmashIt.Core.Shell;

namespace SmashIt.Core.Tests;

/// <summary>Later launches hand their files to the first one (the macOS and Linux app).</summary>
public class PrimaryInstanceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_launch_after_the_first_hands_over_its_files()
    {
        using var dir = new TempDirectory();
        using var first = PrimaryInstance.TryBecomePrimary(dir.Path, []);
        Assert.NotNull(first);

        // Forwarded before the window is ready, then once it is; many at once, like a selection of files.
        Assert.Null(PrimaryInstance.TryBecomePrimary(dir.Path, ["early.png"]));
        var received = new ConcurrentBag<string>();
        first.OnLaunchForwarded(paths => { foreach (var path in paths) received.Add(path); });
        // A thread each, as real launches are processes of their own: they wait for the answer.
        var launches = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => Task.Factory.StartNew(
            () => PrimaryInstance.TryBecomePrimary(dir.Path, [$"photo {i} é.png"]),
            Ct, TaskCreationOptions.LongRunning, TaskScheduler.Default)));

        Assert.All(launches, Assert.Null);
        var expected = Enumerable.Range(0, 20).Select(i => $"photo {i} é.png").Append("early.png").Select(Path.GetFullPath);
        Assert.Equal(expected.Order(), received.Order());
    }

    [Fact]
    public void Once_the_first_closes_the_next_launch_takes_over()
    {
        using var dir = new TempDirectory();
        PrimaryInstance.TryBecomePrimary(dir.Path, [])!.Dispose();

        using var next = PrimaryInstance.TryBecomePrimary(dir.Path, ["photo.png"]);

        Assert.NotNull(next);
        Assert.Null(PrimaryInstance.TryBecomePrimary(dir.Path, []));
    }

    [Fact]
    public void Files_are_not_lost_when_the_running_instance_does_not_answer()
    {
        using var dir = new TempDirectory();
        using var stuck = new FileStream(dir.File("instance.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

        using var second = PrimaryInstance.TryBecomePrimary(dir.Path, ["photo.png"]);

        Assert.NotNull(second); // opens its own window
    }
}
