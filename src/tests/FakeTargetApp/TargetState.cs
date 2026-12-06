namespace Dracarys.Fakes.TargetApp;

/// <summary>Layout of the orders table: original (id="orders") or changed (id="orders-v2").</summary>
public enum Layout
{
    Original,
    Changed,
}

/// <summary>Behavior of GET /orders (doc/fixtures-de-teste.md, "Comportamentos da aplicação simulada").</summary>
public enum Mode
{
    Normal,
    Unavailable,
    ControlledSlow,
    PersistentTimeout,
}

/// <summary>A snapshot of the state, as GET /_control/state returns it.</summary>
public sealed record TargetSnapshot(string Layout, string Mode, int HoldMs, bool ReceivedFirst, int Waiting, int Requests);

/// <summary>
/// The configurable state of the fake target application, shared by the requests. The barrier of
/// controlled-slow holds every request until it is released; once released it stays open until
/// the mode is set again or the state is reset.
/// </summary>
public sealed class TargetState(int defaultHoldMs)
{
    readonly Lock gate = new();
    Layout layout = Layout.Original;
    Mode mode = Mode.Normal;
    int holdMs = defaultHoldMs;
    TaskCompletionSource barrier = NewBarrier();
    bool receivedFirst;
    int waiting;
    int requests;

    public static string Name(Layout value) => value == Layout.Changed ? "changed" : "original";

    public static string Name(Mode value) => value switch
    {
        Mode.Unavailable => "unavailable",
        Mode.ControlledSlow => "controlled-slow",
        Mode.PersistentTimeout => "persistent-timeout",
        _ => "normal",
    };

    public static Layout? ParseLayout(string? value) => value switch
    {
        "original" => Layout.Original,
        "changed" => Layout.Changed,
        _ => null,
    };

    public static Mode? ParseMode(string? value) => value switch
    {
        "normal" => Mode.Normal,
        "unavailable" => Mode.Unavailable,
        "controlled-slow" => Mode.ControlledSlow,
        "persistent-timeout" => Mode.PersistentTimeout,
        _ => null,
    };

    public TargetSnapshot Snapshot()
    {
        lock (gate)
        {
            return new TargetSnapshot(Name(layout), Name(mode), holdMs, receivedFirst, waiting, requests);
        }
    }

    public void SetLayout(Layout value)
    {
        lock (gate)
        {
            layout = value;
        }
    }

    /// <summary>Sets the mode; a new mode closes the barrier and forgets the first request.</summary>
    public void SetMode(Mode value, int? newHoldMs)
    {
        TaskCompletionSource previous;

        lock (gate)
        {
            mode = value;
            holdMs = newHoldMs ?? holdMs;
            previous = barrier;
            barrier = NewBarrier();
            receivedFirst = false;
        }

        // The requests held by the previous barrier are answered.
        previous.TrySetResult();
    }

    public void ReleaseBarrier()
    {
        TaskCompletionSource current;

        lock (gate)
        {
            current = barrier;
        }

        current.TrySetResult();
    }

    public void Reset(int newHoldMs)
    {
        TaskCompletionSource previous;

        lock (gate)
        {
            layout = Layout.Original;
            mode = Mode.Normal;
            holdMs = newHoldMs;
            previous = barrier;
            barrier = NewBarrier();
            receivedFirst = false;
            requests = 0;
        }

        previous.TrySetResult();
    }

    /// <summary>
    /// Registers a request of GET /orders and returns what it must do: the mode and, for
    /// controlled-slow, the barrier to wait for; for persistent-timeout, the hold.
    /// </summary>
    public (Mode Mode, Task Barrier, int HoldMs) Arrive()
    {
        lock (gate)
        {
            requests++;

            if (mode == Mode.ControlledSlow)
            {
                receivedFirst = true;
            }

            return (mode, barrier.Task, holdMs);
        }
    }

    public async Task WaitAsync(Task barrierTask, CancellationToken aborted)
    {
        lock (gate)
        {
            waiting++;
        }

        try
        {
            await barrierTask.WaitAsync(aborted);
        }
        finally
        {
            lock (gate)
            {
                waiting = Math.Max(0, waiting - 1);
            }
        }
    }

    /// <summary>The layout at the moment of the answer, after a barrier or a hold.</summary>
    public Layout CurrentLayout()
    {
        lock (gate)
        {
            return layout;
        }
    }

    static TaskCompletionSource NewBarrier() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
