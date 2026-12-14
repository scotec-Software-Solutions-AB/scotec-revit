// Copyright © 2023 - 2026 Olaf Meyer
// Copyright © 2023 - 2026 scotec Software Solutions AB, www.scotec.com
// This file is licensed to you under the MIT license.

using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace Scotec.Revit;

/// <summary>
///     Default <see cref="IRevitTaskDispatcher{TService}" /> implementation that delegates to the shared
///     <see cref="RevitTaskDispatcher" />.
/// </summary>
/// <typeparam name="TService">The type of the service passed to the work.</typeparam>
internal sealed class RevitTaskDispatcher<TService> : IRevitTaskDispatcher<TService>
    where TService : notnull
{
    private readonly RevitTaskDispatcher _dispatcher;

    public RevitTaskDispatcher(RevitTaskDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        _dispatcher = dispatcher;
    }

    /// <inheritdoc />
    public Task Run(Action<TService> action, Action<IServiceCollection>? configureServices = null)
    {
        return _dispatcher.RunWith(action, configureServices);
    }

    /// <inheritdoc />
    public Task<TResult> Run<TResult>(Func<TService, TResult> action, Action<IServiceCollection>? configureServices = null)
    {
        return _dispatcher.RunWith(action, configureServices);
    }

    /// <inheritdoc />
    public void Post(Action<TService> action, Action<IServiceCollection>? configureServices = null)
    {
        _dispatcher.PostWith(action, configureServices);
    }
}
