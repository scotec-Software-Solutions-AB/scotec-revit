# RevitTaskDispatcher Usage Guide

The `RevitTaskDispatcher` class provides a robust and convenient way to execute
operations within the Autodesk Revit API context using the
`IExternalEventHandler` mechanism. It is designed to help you safely
schedule and run code that interacts with the Revit API, regardless of
whether your calling code is on the Revit UI thread, a background
thread, or from an external UI (such as WPF or WinForms).

`RevitTaskDispatcher` supports the following usage modes:

| Mode | When to use |
|---|---|
| **Direct** (`Func`/`Action`) | Simple callbacks that receive `IRevitUiContext` directly; no DI container required |
| **DI-based** (`Delegate`) | Callbacks whose parameters are resolved automatically from the DI container |
| **Typed DI** (`RunWith<TService>`) | Callbacks that receive one service, resolved in a new scope and checked at compile time |
| **Injected typed DI** (`IRevitTaskDispatcher<TService>`) | Like typed DI, but the service is declared in the constructor of the consuming class |

## Understanding IExternalEventHandler and the Revit API Context

### Why is IExternalEventHandler Needed?

The Revit API enforces strict rules:
**All operations that modify or query the Revit database must be executed within a valid Revit API context.**

A valid API context exists only:

- During execution of an `IExternalCommand`
- Inside certain Revit event handlers
- Inside an `IExternalEventHandler.Execute` method

If you attempt to access the Revit API outside this context (for example, from a WPF button click handler, a background
thread, a timer, or an async continuation), you will encounter exceptions or undefined behavior.

The `IExternalEventHandler` interface, together with `ExternalEvent`, is Revit's official mechanism for marshaling code
execution into the correct API context.

## Typical Use Cases

- Running Revit API code in response to UI actions in a WPF/WinForms add-in.
- Scheduling database operations from asynchronous or background workflows.
- Decoupling business/UI logic from direct Revit API calls.
- Building modeless UI tools.


## How RevitTaskDispatcher Supports Safe API Access

`RevitTaskDispatcher` encapsulates the `IExternalEventHandler` pattern and provides a simple, awaitable API for running code in
the Revit context.

### Key Features

- Schedules your delegate to run in the Revit API context, regardless of the calling thread.
- Supports synchronous and asynchronous workflows via `Task` and `Task<TResult>`.
- Propagates exceptions correctly.
- Thread-safe: a single instance can be shared and called concurrently from multiple threads.
- Never blocks the caller; safe to call from the UI thread or from within a Revit API context as long as the returned task is awaited.
- Offers fire-and-forget execution via `Post`.
- Avoids direct Revit API access from invalid contexts.
- Supports DI-based parameter resolution with optional and required service conventions (DI mode).


## Basic Usage (Direct Mode)

Direct mode requires no DI container. The callback receives an `IRevitUiContext` and all Revit API access goes through it.

### Creating a RevitTaskDispatcher

```csharp
using Scotec.Revit;
var RevitTaskDispatcher = new RevitTaskDispatcher("MyRevitOperation");
```

The constructor creates a Revit `ExternalEvent`, so it must be called from a valid Revit API context (for example in
`OnStartup` or inside a command).

### Registering in DI

In an add-in based on `RevitApp` / `RevitDbApp`, register the dispatcher in `OnConfigure`:

```csharp
services.AddRevitTaskDispatcher();
```

The framework creates the singleton during add-in startup, right after the host has been built and before the startup
method runs, so the `ExternalEvent` is created in a valid Revit context. The dispatcher receives the optional
`ILoggerFactory` from the container. The container disposes it with the host.

### Options

`MaxRequestsPerExecute` limits how many queued requests one external event call executes (default: 1, so each request gets its own external event call). If more are
queued, the dispatcher raises the external event again, so Revit can run other external events in between. Use a small
value for fairness towards other add-ins and the Revit UI, a larger one for throughput.

```csharp
services.AddRevitTaskDispatcher(options => options.MaxRequestsPerExecute = 25);
```

The dispatcher registered with `AddRevitTaskDispatcher()` reads its settings from
`IOptions<RevitTaskDispatcherOptions>`, so the options can also be set with
`services.Configure<RevitTaskDispatcherOptions>(...)` or bound from configuration, for example
`services.Configure<RevitTaskDispatcherOptions>(configuration.GetSection("RevitTaskDispatcher"))`.
The options are read once, when the dispatcher is created during add-in startup.

For a manually created dispatcher, pass the options to the constructor:
`new RevitTaskDispatcher("MyOperation", loggerFactory, new RevitTaskDispatcherOptions { MaxRequestsPerExecute = 25 })`.

### Running a Task with a Result

```csharp
int elementCount = await RevitTaskDispatcher.Run(context =>
{
    return context.Document.GetElementIds().Count;
});
```

### Running a Task without a Result

```csharp
await RevitTaskDispatcher.Run(context =>
{
    TaskDialog.Show("Revit", "Operation executed in Revit context!");
});
```

### Disposing

```csharp
RevitTaskDispatcher.Dispose();
```

Requests that are still queued and have not started are canceled on dispose, so awaiting callers receive a
`TaskCanceledException` instead of hanging. Calling `Run` or `Post` after dispose throws `ObjectDisposedException`.

### Fire and Forget with Post

Use `Post` when the caller does not need to wait for the result:

```csharp
RevitTaskDispatcher.Post(context =>
{
    TaskDialog.Show("Revit", "Posted to the Revit context.");
});
```

`Post` returns immediately and never blocks. Because nobody observes the outcome, exceptions thrown by the delegate are
logged instead of being propagated, provided the dispatcher was created with an `ILoggerFactory`. The dispatcher
registered with `AddRevitTaskDispatcher()` receives the factory from the container automatically. For a dispatcher created
manually, pass it to the constructor: `new RevitTaskDispatcher("MyOperation", loggerFactory)`. Without a factory, failures
of posted work are not reported.
`Post(Delegate, Action<IServiceCollection>?)` is available as well. `Post` itself throws only if the dispatcher is
disposed or Revit does not accept the external event request.


## DI-Based Usage

When a `Scotec.Revit` add-in is running, `RevitTaskDispatcher` can create a scoped DI lifetime scope for each execution.
Parameters of the delegate are resolved automatically from that scope. This mode requires the add-in to have a
registered DI container (provided by `RevitApp` or `RevitDbApp`).

### What Is Registered by Default

The following services are registered in the scope before your delegate is invoked:

| Type | Notes |
|------|-------|
| `IRevitContext` | Always registered — provides `Application` and `Document` |
| `IRevitUiContext` | Always registered — extends `IRevitContext` with `UiApplication`, `UiDocument`, and `ActiveView` |

The `Document` and `UiDocument` properties may be `null` when no document is currently open.

### Running a DI-Based Task with a Result

Declare a `Delegate` whose parameters are services. The framework resolves them from the scope:

```csharp
Delegate action = (IRevitUiContext context, IMyService myService) =>
{
    myService.ProcessDocument(context.Document);
    return context.Document.Title;
};

string title = await RevitTaskDispatcher.Run<string>(action);
```

### Running a DI-Based Task without a Result

```csharp
Delegate action = (IRevitUiContext context, IMyService myService) =>
{
    myService.ProcessDocument(context.Document);
};

await RevitTaskDispatcher.Run(action);
```

### Registering Additional Services

Pass an optional `configureServices` callback to add services that are not registered in the root container:

```csharp
Delegate action = (IRevitUiContext context, ITransientHelper helper) =>
{
    helper.Execute(context.Document);
};

await RevitTaskDispatcher.Run(action, services =>
{
    services.AddTransient<ITransientHelper, TransientHelper>();
});
```

### Optional Parameters

The framework distinguishes between required and optional parameters using the same conventions as `RevitCommand`
and `RevitApp`:

| Convention | Example | Behaviour |
|---|---|---|
| Nullable annotation | `IMyService? service` | Optional — receives `null` if not registered |
| Default value of `null` | `IMyService service = null` | Optional — receives `null` if not registered |
| No annotation, no default | `IMyService service` | Required — throws if not registered |

```csharp
Delegate action = (IRevitUiContext context, IMyService myService, IOptionalLogger? logger) =>
{
    logger?.Log("Starting");
    myService.ProcessDocument(context.Document);
};

await RevitTaskDispatcher.Run(action);
```

### Typed Services with RunWith and PostWith

If a callback needs a single service, use `RunWith<TService>`, `RunWith<TService, TResult>` or `PostWith<TService>`.
The signature is checked at compile time and no `Delegate` is involved:

```csharp
await RevitTaskDispatcher.RunWith<IMyService>(service => service.ProcessActiveDocument());

var count = await RevitTaskDispatcher.RunWith<IMyService, int>(service => service.CountElements());

RevitTaskDispatcher.PostWith<IMyService>(service => service.Refresh());
```

An optional `configureServices` callback works as in the `Delegate` overloads. Use `RunWith` when the callback needs
exactly one service; use `Run` with a `Delegate` when it needs several services, `IRevitUiContext` or optional
parameters.

Things to keep in mind:

- The scope is opened by the dispatcher **inside the Revit API context** and the service is resolved there, not at the
  time of the call. This is the difference to `IRevitScopeFactory` (see
  [RevitCrossAddinContext.md](RevitCrossAddinContext.md)), which must be used from code that already runs in a
  Revit API context.
- The scope also provides `IRevitUiContext` and `IRevitContext`.
- The scope is disposed when the callback returns. The callback must be synchronous; do not use the service or other
  scoped objects afterwards, and do not let the result reference them.
- Errors are reported like for `Run` and `Post`: through the task (wrapped in `InvalidOperationException`) or, for
  `PostWith`, through the logger.

### Declaring the Service in the Constructor with `IRevitTaskDispatcher<TService>`

Injecting `RevitTaskDispatcher` hides which services a class uses on the Revit thread. Inject
`IRevitTaskDispatcher<TService>` instead to state both needs in the constructor:

```csharp
public class ImportHandler(IRevitTaskDispatcher<IImportOperation> dispatcher)
{
    public Task HandleAsync() => dispatcher.Run(operation => operation.Execute());
}
```

`IRevitTaskDispatcher<TService>` offers `Run`, `Run<TResult>` and `Post` with the same optional `configureServices`
parameter. It is registered as an open generic singleton by `AddRevitTaskDispatcher()` and delegates to the shared
`RevitTaskDispatcher`, so no additional external event or queue is created. The service is still resolved per call, in a
new scope on the Revit thread, and the rules above apply. One injected dispatcher covers one service; inject several
or use `Run` with a `Delegate` if a class needs more.


## Threading and Context

Revit is single-threaded with respect to its API. Even if your code runs on the main Windows UI thread, that does not
automatically mean you are inside a valid Revit API context. `RevitTaskDispatcher` ensures your delegate is executed inside a
proper `IExternalEventHandler.Execute` call.

### Concurrency and Ordering

Every call to `Run` or `Post` creates its own request. Requests are queued and executed one after another inside
`Execute`, in the order in which they were queued. Each `Run` caller receives its own result or exception, so one
instance can safely be shared (for example as a singleton) and used from multiple threads. While the external event is
already pending, Revit ignores further raises (`Raise()` returns `Pending`), so the dispatcher keeps its own queue. One
`Execute` call processes the requests that were queued when it started; if more requests remain afterwards (for
example because they arrived during the call), the dispatcher raises the external event again. This keeps other
add-ins' external events from being starved by a continuous stream of requests.

### Avoiding Deadlocks

`Run` never blocks a thread. Always `await` the returned task. Do not block on it with `.Wait()` or `.Result` from the
UI thread or from within a Revit API context, because the delegate can only run after Revit returns to idle and the
blocked thread would prevent that. If you do not need the result, use `Post`.

Delegates run later, not at the time of the call. Do not capture objects with a limited lifetime (for example scoped
services) that may be disposed before the delegate runs.


## Error Handling

Exceptions thrown inside your delegate are captured and propagated to the returned `Task`. They are wrapped in an
`InvalidOperationException` ("An error occurred while executing the Revit task.") with the original exception as
`InnerException`. A failing request does not affect other queued requests.

If Revit does not accept the external event request (`ExternalEventRequest.Denied` or `TimedOut`), the call fails with an
`InvalidOperationException` instead of waiting indefinitely.

```csharp
try
{
    await RevitTaskDispatcher.Run(app =>
    {
        // Revit API code
    });
}
catch (Exception ex)
{
    // Handle exception
}
```


## Best Practices

### Reuse Instead of Recreate (Recommended)

The Revit API does not require `ExternalEvent` to be a singleton. However:

- There is no benefit to creating many instances.
- Lifecycle management becomes more complex.
- Disposing and recreating repeatedly is unnecessary.

Recommended pattern:

- Create one `RevitTaskDispatcher` per logical scope (e.g., per ViewModel, per tool window, or per add-in).
- Reuse it for multiple operations.
- Dispose it when the scope ends.

### Do Not Create Excessive Instances

While the API does not document a strict limit, `ExternalEvent` objects are managed internally by Revit. Creating many
instances provides no advantage and may complicate resource management.

### Always Dispose

Call `Dispose()` when the instance is no longer required.


## Design Considerations

### Direct Mode vs. DI Mode

Use **direct mode** when:

- The add-in does not use a DI container.
- The callback only needs `IRevitUiContext` and derives everything else from it.
- You want the simplest possible integration.

Use **DI mode** when:

- Services registered via `RevitApp` / `RevitDbApp` need to be injected into the callback.
- You want to keep the callback decoupled from `UIApplication`.
- You need optional service injection.

Use **typed DI** (`RunWith<TService>`, or `IRevitTaskDispatcher<TService>` injected in the constructor) when:

- The callback needs exactly one service and you want compile-time checking instead of a `Delegate`.
- You want the service dependency to be visible in the constructor of the consuming class.

### When a Singleton Makes Sense

Using a single shared `RevitTaskDispatcher` instance (application-wide singleton) can be beneficial when:

- Your add-in has multiple modeless windows that need coordinated access to the Revit API.
- You implement a centralized task queue or dispatcher service.
- You want strict serialization of all API access through one coordination layer.

This pattern simplifies debugging and ensures predictable execution order.

### When Scoped Instances Are Better

Scoped instances (e.g., per ViewModel or per tool window) are appropriate when:

- Tools are independent and have separate lifecycles.
- Windows can be opened and closed dynamically.
- You want clearer ownership and disposal semantics.

### Avoid Per-Operation Instantiation

Creating a new `RevitTaskDispatcher` for every single operation adds unnecessary object management and provides no architectural
benefit. Prefer reuse within a logical lifecycle boundary.


## Example: WPF Integration

```csharp
public class MyViewModel : IDisposable
{
    private readonly RevitTaskDispatcher _revitTask = new RevitTaskDispatcher("WPF Integration");

    // Direct mode — no DI container required
    public async Task ShowInfoAsync()
    {
        await _revitTask.Run(context =>
        {
            TaskDialog.Show("Info", context.Document.Title);
        });
    }

    // DI mode — services injected automatically
    public async Task ProcessDocumentAsync()
    {
        Delegate action = (IRevitUiContext context, IMyService myService) =>
        {
            myService.ProcessDocument(context.Document);
        };

        await _revitTask.Run(action);
    }

    public void Dispose()
    {
        _revitTask.Dispose();
    }
}
```
