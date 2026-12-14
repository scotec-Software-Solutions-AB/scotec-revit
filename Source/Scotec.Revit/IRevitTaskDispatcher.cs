// Copyright © 2023 - 2026 Olaf Meyer
// Copyright © 2023 - 2026 scotec Software Solutions AB, www.scotec.com
// This file is licensed to you under the MIT license.

using System;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;

namespace Scotec.Revit;

/// <summary>
///     Runs work inside the Revit API context and hands it an instance of <typeparamref name="TService" /> that is
///     resolved from a new scope inside that context.
/// </summary>
/// <typeparam name="TService">The type of the service passed to the work.</typeparam>
/// <remarks>
///     <para>
///         Inject this interface instead of <see cref="RevitTaskDispatcher" /> when a class needs the Revit thread for
///         one specific service. The constructor then states both the need for the Revit API context and the service
///         that is used there, and the consumer never sees an <see cref="IServiceProvider" />.
///     </para>
///     <para>
///         The implementation delegates to <see cref="RevitTaskDispatcherBase.RunWith{TService}(Action{TService}, Action{IServiceCollection})" />
///         and <see cref="RevitTaskDispatcherBase.PostWith{TService}" /> of the shared <see cref="RevitTaskDispatcher" />
///         and follows the same rules: the service is resolved on the Revit thread for every call, the scope is disposed
///         when the callback returns, and callbacks must complete synchronously. No additional external event is created.
///     </para>
/// </remarks>
/// <example>
///     <code>
///     public class ImportHandler(IRevitTaskDispatcher&lt;IImportOperation&gt; dispatcher)
///     {
///         public Task HandleAsync()
///         {
///             return dispatcher.Run(operation => operation.Execute());
///         }
///     }
///     </code>
/// </example>
[PublicAPI]
public interface IRevitTaskDispatcher<TService>
    where TService : notnull
{
    /// <summary>
    ///     Executes an action inside the Revit API context. The service is resolved from a new scope that is disposed
    ///     after the action has returned.
    /// </summary>
    /// <param name="action">The action that receives the resolved service. It must complete synchronously.</param>
    /// <param name="configureServices">
    ///     An optional callback to register additional services into the scope before the service is resolved.
    /// </param>
    /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
    /// <exception cref="System.ArgumentNullException">Thrown if <paramref name="action" /> is <c>null</c>.</exception>
    /// <exception cref="System.ObjectDisposedException">Thrown (through the task) if the dispatcher has been disposed.</exception>
    /// <exception cref="System.InvalidOperationException">
    ///     Thrown (through the task) if the service cannot be resolved, <paramref name="action" /> fails or Revit does not
    ///     accept the external event request.
    /// </exception>
    Task Run(Action<TService> action, Action<IServiceCollection>? configureServices = null);

    /// <summary>
    ///     Executes a function inside the Revit API context and returns its result. The service is resolved from a new
    ///     scope that is disposed after the function has returned.
    /// </summary>
    /// <typeparam name="TResult">The type of the result returned by the function.</typeparam>
    /// <param name="action">The function that receives the resolved service. It must complete synchronously.</param>
    /// <param name="configureServices">
    ///     An optional callback to register additional services into the scope before the service is resolved.
    /// </param>
    /// <returns>A <see cref="Task{TResult}" /> containing the function's return value.</returns>
    /// <remarks>
    ///     The result must not reference scoped objects, because the scope is disposed before the task completes.
    /// </remarks>
    /// <exception cref="System.ArgumentNullException">Thrown if <paramref name="action" /> is <c>null</c>.</exception>
    /// <exception cref="System.ObjectDisposedException">Thrown (through the task) if the dispatcher has been disposed.</exception>
    /// <exception cref="System.InvalidOperationException">
    ///     Thrown (through the task) if the service cannot be resolved, <paramref name="action" /> fails or Revit does not
    ///     accept the external event request.
    /// </exception>
    Task<TResult> Run<TResult>(Func<TService, TResult> action, Action<IServiceCollection>? configureServices = null);

    /// <summary>
    ///     Schedules an action to run inside the Revit API context without waiting for its completion (fire and forget).
    /// </summary>
    /// <param name="action">The action that receives the resolved service. It must complete synchronously.</param>
    /// <param name="configureServices">
    ///     An optional callback to register additional services into the scope before the service is resolved.
    /// </param>
    /// <remarks>
    ///     The method returns immediately and never blocks the caller. Exceptions, including a failed service resolution,
    ///     cannot be observed by the caller and are logged instead.
    /// </remarks>
    /// <exception cref="System.ArgumentNullException">Thrown if <paramref name="action" /> is <c>null</c>.</exception>
    /// <exception cref="System.ObjectDisposedException">Thrown if the dispatcher has been disposed.</exception>
    /// <exception cref="System.InvalidOperationException">Thrown if Revit denied the external event request.</exception>
    void Post(Action<TService> action, Action<IServiceCollection>? configureServices = null);
}
