// Copyright © 2023 - 2026 Olaf Meyer
// Copyright © 2023 - 2026 scotec Software Solutions AB, www.scotec.com
// This file is licensed to you under the MIT license.

using System;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;

namespace Scotec.Revit;

/// <summary>
///     Creates instances of <typeparamref name="TService" /> that live in their own, Revit-aware DI scope.
/// </summary>
/// <typeparam name="TService">The type of the service to create.</typeparam>
/// <remarks>
///     <para>
///         Inject this interface instead of <see cref="IRevitScopeFactory" /> when a class needs a fresh scoped
///         instance of one specific service. The constructor then states the dependency explicitly, and the
///         consumer never sees an <see cref="IServiceProvider" />.
///     </para>
///     <para>
///         The factory delegates to <see cref="IRevitScopeFactory.CreateScopedService{TService}" /> and follows the
///         same rules for the Revit context, scope disposal and threading. It is registered with a scoped
///         lifetime by <see cref="RevitScopeFactoryServiceExtensions.AddRevitScopeFactory" /> so that it observes the
///         Revit context of the scope it is resolved in. It holds no scope itself.
///     </para>
/// </remarks>
/// <example>
///     <code>
///     public class ImportHandler(IScopedServiceFactory&lt;IImportOperation&gt; operations)
///     {
///         public void Handle()
///         {
///             using var operation = operations.Create();
///             operation.Value.Run();
///         }
///     }
///     </code>
/// </example>
[PublicAPI]
public interface IScopedServiceFactory<TService>
    where TService : notnull
{
    /// <summary>
    ///     Creates a new scope and resolves <typeparamref name="TService" /> from it.
    /// </summary>
    /// <param name="configure">
    ///     Optional callback to register additional services in the new scope.
    /// </param>
    /// <returns>
    ///     A lease holding the service. Dispose it to dispose the scope and all services created in it.
    /// </returns>
    /// <exception cref="System.InvalidOperationException">
    ///     <typeparamref name="TService" /> is not registered, or no valid Revit context could be established.
    /// </exception>
    ScopedService<TService> Create(Action<IServiceCollection>? configure = null);
}
