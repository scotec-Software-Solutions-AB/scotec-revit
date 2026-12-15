// Copyright © 2023 - 2026 Olaf Meyer
// Copyright © 2023 - 2026 scotec Software Solutions AB, www.scotec.com
// This file is licensed to you under the MIT license.

using System;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;

namespace Scotec.Revit;

/// <summary>
///     A service instance together with the DI scope it was resolved from.
///     Disposing the lease disposes the scope and with it all scoped and transient services created in it.
/// </summary>
/// <typeparam name="TService">The type of the resolved service.</typeparam>
/// <remarks>
///     <para>
///         Returned by <c>CreateScopedService</c> on <see cref="IRevitScopeFactory" />,
///         <see cref="IRevitDocumentScopeFactory" /> and <see cref="IRevitContextFreeScopeFactory" />, and by
///         <see cref="IScopedServiceFactory{TService}.Create" />. It lets consumers obtain a service that lives in
///         a new scope without resolving it from the scope's service provider themselves.
///     </para>
///     <para>
///         The same threading rules as for the underlying scope apply: dispose the lease on the thread that created
///         it, inside the Revit API context it was created in, and do not let an <c>await</c> span its lifetime.
///         Do not use <see cref="Value" /> after the lease was disposed.
///     </para>
/// </remarks>
[PublicAPI]
public sealed class ScopedService<TService> : IDisposable
    where TService : notnull
{
    private readonly TService _value;
    private IServiceScope? _scope;

    internal ScopedService(IServiceScope scope, TService value)
    {
        _scope = scope;
        _value = value;
    }

    /// <summary>
    ///     Gets the service instance resolved from the scope.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The lease was already disposed.</exception>
    public TService Value
    {
        get
        {
            ObjectDisposedException.ThrowIf(_scope is null, this);
            return _value;
        }
    }

    /// <summary>
    ///     Disposes the scope. Calling this method more than once has no effect.
    /// </summary>
    public void Dispose()
    {
        var scope = _scope;
        _scope = null;
        scope?.Dispose();
    }
}
