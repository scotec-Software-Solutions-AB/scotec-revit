// Copyright © 2023 - 2026 Olaf Meyer
// Copyright © 2023 - 2026 scotec Software Solutions AB, www.scotec.com
// This file is licensed to you under the MIT license.

using System;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;

namespace Scotec.Revit;

/// <summary>
///     Creates DI scopes that never bind a Revit context on their own.
/// </summary>
/// <remarks>
///     <para>
///         Unlike <see cref="IRevitScopeFactory" />, this factory never consults the state of other
///         Scotec.Revit add-ins and never creates an <see cref="IRevitContext" /> from the active document.
///         It is intended for infrastructure code, for example a long-lived host scope that is created outside
///         of a Revit API context.
///     </para>
///     <para>
///         A scope is a child of the scope this factory was resolved from. It only sees
///         <see cref="IRevitContext" /> / <see cref="IRevitUiContext" /> if that scope already provides them.
///         The factory is registered with a scoped lifetime, so resolve it from a scope that has no Revit context
///         (for example the add-in's root scope) to get a scope without any context.
///     </para>
///     <para>
///         Registered by <see cref="RevitScopeFactoryServiceExtensions.AddRevitScopeFactory" />.
///     </para>
/// </remarks>
[PublicAPI]
public interface IRevitContextFreeScopeFactory
{
    /// <summary>
    ///     Creates a new DI scope that never binds a Revit context on its own.
    /// </summary>
    /// <param name="configure">
    ///     An optional callback to register additional services in the scope.
    /// </param>
    /// <returns>
    ///     A new <see cref="IServiceScope" />. The caller must dispose it when the operation is complete.
    /// </returns>
    IServiceScope CreateScope(Action<IServiceCollection>? configure = null);

    /// <summary>
    ///     Creates a scope with <see cref="CreateScope" /> and resolves <typeparamref name="TService" /> from it,
    ///     so that consumers do not need to use the scope's <see cref="IServiceProvider" /> as a service locator.
    /// </summary>
    /// <typeparam name="TService">The service to resolve.</typeparam>
    /// <param name="configure">
    ///     An optional callback to register additional services in the scope.
    /// </param>
    /// <returns>
    ///     A <see cref="ScopedService{TService}" /> that owns the scope. The caller must dispose it when the
    ///     operation is complete.
    /// </returns>
    /// <exception cref="System.InvalidOperationException">
    ///     Thrown when <typeparamref name="TService" /> is not registered.
    /// </exception>
    /// <remarks>
    ///     The remarks of <see cref="IRevitContextFreeScopeFactory" /> apply. If resolving fails, the scope is
    ///     disposed before the exception is propagated.
    /// </remarks>
    ScopedService<TService> CreateScopedService<TService>(Action<IServiceCollection>? configure = null)
        where TService : notnull;
}
