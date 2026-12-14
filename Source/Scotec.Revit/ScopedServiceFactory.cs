// Copyright © 2023 - 2026 Olaf Meyer
// Copyright © 2023 - 2026 scotec Software Solutions AB, www.scotec.com
// This file is licensed to you under the MIT license.

using System;
using Microsoft.Extensions.DependencyInjection;

namespace Scotec.Revit;

/// <summary>
///     Default <see cref="IScopedServiceFactory{TService}" /> implementation that delegates to
///     <see cref="IRevitScopeFactory" />.
/// </summary>
/// <typeparam name="TService">The type of the service to create.</typeparam>
internal sealed class ScopedServiceFactory<TService> : IScopedServiceFactory<TService>
    where TService : notnull
{
    private readonly IRevitScopeFactory _scopeFactory;

    public ScopedServiceFactory(IRevitScopeFactory scopeFactory)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        _scopeFactory = scopeFactory;
    }

    /// <inheritdoc />
    public ScopedService<TService> Create(Action<IServiceCollection>? configure = null)
    {
        return _scopeFactory.CreateScopedService<TService>(configure);
    }
}
