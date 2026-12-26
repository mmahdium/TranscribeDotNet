using TranscribeDotNet;

namespace TranscribeDotNet.Tests;

// Lifecycle tests build handles with no native memory behind them, so every path below must
// finish before the first native call. A path that reaches native code fails with DllNotFoundException.
public class LifecycleTests
{
    private static unsafe Model NewModelHandle() => new(null);

    private static unsafe Session NewSession(Model model) => new(model, null);

    [Fact]
    public void ComputeEntry_AfterModelDispose_ThrowsObjectDisposed()
    {
        var model = NewModelHandle();
        model.Dispose();

        Assert.Throws<ObjectDisposedException>(() => model.EnterCompute("busy"));
        Assert.Throws<ObjectDisposedException>(() => model.EnterStreamCompute());
        Assert.Throws<ObjectDisposedException>(() => model.AcquireStreamLease(NewSession(model)));
    }

    [Fact]
    public void SessionRun_AfterModelDispose_ThrowsObjectDisposed()
    {
        var model = NewModelHandle();
        var session = NewSession(model);
        model.Dispose();

        Assert.Throws<ObjectDisposedException>(() => session.Run(ReadOnlySpan<float>.Empty));
        Assert.Throws<ObjectDisposedException>(() => session.RunBatch([new float[1]]));
    }

    [Fact]
    public void StreamLease_IsHeldByItsSessionUntilThatSessionEndsIt()
    {
        var model = NewModelHandle();
        var owner = NewSession(model);
        var other = NewSession(model);
        model.AcquireStreamLease(owner);

        Assert.Throws<TranscribeBusyException>(() => model.EnterCompute("busy"));
        Assert.Throws<TranscribeBusyException>(() => model.AcquireStreamLease(other));

        other.Dispose();
        Assert.Throws<TranscribeBusyException>(() => model.EnterCompute("busy"));

        owner.Dispose();
        model.EnterCompute("busy");
        model.ExitCompute();
    }

    [Fact]
    public async Task SessionDispose_WaitsForInFlightCompute()
    {
        var model = NewModelHandle();
        var session = NewSession(model);
        var release = await HoldGateAsync(model);

        var dispose = Task.Run(session.Dispose);
        Assert.NotSame(dispose, await Task.WhenAny(dispose, Task.Delay(TimeSpan.FromMilliseconds(100))));

        release.SetResult();
        Assert.Same(dispose, await Task.WhenAny(dispose, Task.Delay(TimeSpan.FromSeconds(10))));
        Assert.True(session.IsDisposed);
    }

    [Fact]
    public async Task RunWaitingForTheGate_ThrowsWhenItsSessionIsDisposedMeanwhile()
    {
        var model = NewModelHandle();
        var session = NewSession(model);
        var release = await HoldGateAsync(model);

        var run = session.RunAsync(new float[1]);
        await Task.Delay(50);
        var dispose = Task.Run(session.Dispose);
        Assert.True(SpinWait.SpinUntil(() => session.IsDisposed, TimeSpan.FromSeconds(10))); // Dispose marks the session before it waits for the gate

        release.SetResult();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => run);
        Assert.Same(dispose, await Task.WhenAny(dispose, Task.Delay(TimeSpan.FromSeconds(10))));
    }

    // Takes the model gate on its own thread, like a native call in flight, until the returned task is completed.
    // It enters without the lease check, so it also works while a test holds the stream lease.
    private static async Task<TaskCompletionSource> HoldGateAsync(Model model)
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = Task.Run(() =>
        {
            model.EnterStreamCompute();
            entered.SetResult();
            release.Task.Wait();
            model.ExitCompute();
        });
        await entered.Task;
        return release;
    }

    [Fact]
    public void StreamAfterSessionDispose_ThrowsInsteadOfReachingNative()
    {
        var model = NewModelHandle();
        var session = NewSession(model);
        model.AcquireStreamLease(session);
        var stream = new TranscribeStream(model, session);

        session.Dispose();
        Assert.Throws<ObjectDisposedException>(() => stream.State);
        Assert.Throws<ObjectDisposedException>(() => stream.Feed(ReadOnlySpan<float>.Empty));
        Assert.Throws<ObjectDisposedException>(() => stream.GetText());
        Assert.Throws<ObjectDisposedException>(() => stream.GetTranscript());
        Assert.Throws<ObjectDisposedException>(() => stream.Reset());

        model.EnterCompute("busy");
        model.ExitCompute();
    }

    [Fact]
    public void StaleStreamDispose_DoesNotReleaseAnotherSessionsLease()
    {
        var model = NewModelHandle();
        var session = NewSession(model);
        model.AcquireStreamLease(session);
        var stale = new TranscribeStream(model, session);
        session.Dispose();

        var newOwner = NewSession(model);
        model.AcquireStreamLease(newOwner);

        stale.Dispose();
        Assert.Throws<TranscribeBusyException>(() => model.EnterCompute("busy"));
    }

    [Fact]
    public async Task StreamDispose_WaitsForInFlightComputeAndReleasesLease()
    {
        var model = NewModelHandle();
        var session = NewSession(model);
        model.AcquireStreamLease(session);
        var stream = new TranscribeStream(model, session);
        var release = await HoldGateAsync(model);

        var dispose = Task.Run(stream.Dispose);
        Assert.NotSame(dispose, await Task.WhenAny(dispose, Task.Delay(TimeSpan.FromMilliseconds(100))));

        release.SetResult();
        Assert.Same(dispose, await Task.WhenAny(dispose, Task.Delay(TimeSpan.FromSeconds(10))));
        model.EnterCompute("busy");
        model.ExitCompute();
    }

    [Fact]
    public unsafe void RoleStreamCalls_RaiseBusyUnderStreamLease()
    {
        var model = NewModelHandle();
        model.AcquireStreamLease(NewSession(model));
        var diarize = new DiarizeSession(model, null);
        var vad = new VadSession(model, null);
        var turn = new TurnSession(model, null);

        Assert.Throws<TranscribeBusyException>(() => diarize.BeginStream());
        Assert.Throws<TranscribeBusyException>(() => diarize.Feed(ReadOnlySpan<float>.Empty));
        Assert.Throws<TranscribeBusyException>(() => diarize.Flush());
        Assert.Throws<TranscribeBusyException>(() => vad.Feed(ReadOnlySpan<float>.Empty));
        Assert.Throws<TranscribeBusyException>(() => vad.Flush());
        Assert.Throws<TranscribeBusyException>(() => turn.Feed(ReadOnlySpan<float>.Empty));
        Assert.Throws<TranscribeBusyException>(() => turn.Flush());
    }

    [Fact]
    public unsafe void LangIdRun_EmptyAllowedList_IsInvalidArgument()
    {
        var session = new LangIdSession(NewModelHandle(), null);

        var ex = Assert.Throws<TranscribeException>(() => session.Run(ReadOnlySpan<float>.Empty, Array.Empty<string>()));
        Assert.Equal(TranscribeStatus.InvalidArgument, ex.Status);
    }
}
