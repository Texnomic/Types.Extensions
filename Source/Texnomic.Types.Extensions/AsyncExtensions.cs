namespace Texnomic.Types.Extensions;

/// <summary>
/// Provides extension methods for bridging asynchronous <see cref="Task"/> work into synchronous call sites.
/// </summary>
/// <remarks>
/// All members execute the supplied work on a dedicated <see cref="TaskFactory"/> bound to
/// <see cref="TaskScheduler.Default"/> with <see cref="CancellationToken.None"/>, which avoids
/// the synchronization-context deadlocks that occur when blocking on a <see cref="Task"/>
/// captured from a UI or ASP.NET context.
/// </remarks>
public static class AsyncExtensions
{
    private static readonly TaskFactory TaskFactory = new
        TaskFactory(CancellationToken.None,
            TaskCreationOptions.None,
            TaskContinuationOptions.None,
            TaskScheduler.Default);

    /// <summary>
    /// Executes an asynchronous <see cref="Task"/>-returning delegate synchronously, blocking the
    /// calling thread until the work completes.
    /// </summary>
    /// <param name="Task">The asynchronous delegate to execute.</param>
    /// <example>
    /// <code>
    /// Func&lt;Task&gt; AsyncMethod = async () =&gt; await SomeWorkAsync();
    /// AsyncMethod.RunSync();
    /// </code>
    /// </example>
    public static void RunSync(this Func<Task> Task)
        => TaskFactory
            .StartNew(Task)
            .Unwrap()
            .GetAwaiter()
            .GetResult();

    /// <summary>
    /// Executes an asynchronous <see cref="Task{TResult}"/>-returning delegate synchronously and
    /// returns its result, blocking the calling thread until the work completes.
    /// </summary>
    /// <typeparam name="TResult">The result type produced by the asynchronous operation.</typeparam>
    /// <param name="Task">The asynchronous delegate to execute.</param>
    /// <returns>The value produced by the awaited <see cref="Task{TResult}"/>.</returns>
    /// <example>
    /// <code>
    /// Func&lt;Task&lt;int&gt;&gt; AsyncMethod = async () =&gt; await ComputeAsync();
    /// int Result = AsyncMethod.RunSync();
    /// </code>
    /// </example>
    public static TResult RunSync<TResult>(this Func<Task<TResult>> Task)
        => TaskFactory
            .StartNew(Task)
            .Unwrap()
            .GetAwaiter()
            .GetResult();

    /// <summary>
    /// Synchronously waits on an already-running <see cref="Task{TResult}"/> and returns its result.
    /// </summary>
    /// <typeparam name="TResult">The result type produced by the task.</typeparam>
    /// <param name="Task">The task to await.</param>
    /// <returns>The value produced by the task.</returns>
    /// <remarks>
    /// Unlike the <see cref="Func{TResult}"/> overloads, this method does not re-dispatch the work
    /// onto <see cref="TaskScheduler.Default"/>. If the supplied task captured a non-default
    /// <see cref="SynchronizationContext"/>, the usual deadlock risks apply.
    /// </remarks>
    public static TResult RunSync<TResult>(this Task<TResult> Task)
        => Task
            .GetAwaiter()
            .GetResult();
}
