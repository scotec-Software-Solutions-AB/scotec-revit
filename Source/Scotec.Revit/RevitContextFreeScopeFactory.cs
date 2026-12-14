// Copyright © 2023 - 2026 Olaf Meyer
// Copyright © 2023 - 2026 scotec Software Solutions AB, www.scotec.com
// This file is licensed to you under the MIT license.

using System;
using Autofac;
using Microsoft.Extensions.DependencyInjection;

namespace Scotec.Revit;

/// <summary>
///     Default implementation of <see cref="IRevitContextFreeScopeFactory" />.
/// </summary>
/// <remarks>
///     Registered as a scoped service so that Autofac injects the <see cref="ILifetimeScope" /> of the
///     <em>current</em> scope at resolution time. Scopes created here are children of that scope.
/// </remarks>
internal sealed class RevitContextFreeScopeFactory : IRevitContextFreeScopeFactory
{
    private readonly ILifetimeScope _root;

    public RevitContextFreeScopeFactory(ILifetimeScope root)
    {
        ArgumentNullException.ThrowIfNull(root);
        _root = root;
    }

    /// <inheritdoc />
    public IServiceScope CreateScope(Action<IServiceCollection>? configure = null)
    {
        var lifetimeScope = configure is null
            ? _root.BeginLifetimeScope()
            : _root.BeginLifetimeScope(builder =>
            {
                var services = new ServiceCollection();
                configure(services);
                builder.PopulateRevit(services, _root);
            });

        return new RevitScopeFactory.RevitServiceScope(lifetimeScope);
    }

    /// <inheritdoc />
    public ScopedService<TService> CreateScopedService<TService>(Action<IServiceCollection>? configure = null)
        where TService : notnull
        => RevitScopeFactory.Resolve<TService>(CreateScope(configure));
}
