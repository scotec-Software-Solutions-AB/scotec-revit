// Copyright © 2023 - 2026 Olaf Meyer
// Copyright © 2023 - 2026 scotec Software Solutions AB, www.scotec.com
// This file is licensed to you under the MIT license.

using System;
using Autodesk.Revit.DB;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;

namespace Scotec.Revit;

/// <summary>
///     Creates a DI scope whose <see cref="IRevitContext" /> is bound to an explicitly supplied
///     <see cref="Document" />, independent of the active document.
/// </summary>
/// <remarks>
///     <para>
///         Use this factory when code runs inside an already valid Revit API context that was not created by
///         this add-in's entry points (for example a cross-add-in call), and the services to resolve depend on
///         <see cref="IRevitContext" /> for a specific document.
///     </para>
///     <para>
///         The factory does <em>not</em> create, validate or marshal to a Revit API context. The caller must be on
///         the Revit thread inside a valid API context, as with every other Revit API call. The scope must be
///         disposed on the same thread, and no <c>await</c> may span its lifetime.
///     </para>
///     <para>
///         Registered by <see cref="RevitScopeFactoryServiceExtensions.AddRevitScopeFactory" />.
///     </para>
/// </remarks>
[PublicAPI]
public interface IRevitDocumentScopeFactory
{
    /// <summary>
    ///     Creates a new DI scope in which <see cref="IRevitContext" /> is bound to <paramref name="document" />.
    /// </summary>
    /// <param name="document">
    ///     The document the scope operates on. It is never replaced by the active document.
    /// </param>
    /// <param name="options">
    ///     Optional settings. When <see langword="null" />, only <see cref="IRevitContext" /> is registered.
    /// </param>
    /// <returns>
    ///     A new <see cref="IServiceScope" />. The caller must dispose it when the operation is complete.
    /// </returns>
    /// <exception cref="System.ArgumentNullException">
    ///     Thrown when <paramref name="document" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="System.ArgumentException">
    ///     Thrown when <paramref name="document" /> is no longer valid.
    /// </exception>
    /// <exception cref="System.InvalidOperationException">
    ///     Thrown when <see cref="RevitDocumentScopeOptions.UiContext" /> is
    ///     <see cref="RevitUiContextPolicy.Required" /> and <see cref="IRevitUiContext" /> cannot be provided
    ///     for <paramref name="document" />.
    /// </exception>
    /// <remarks>
    ///     <para>
    ///         The scope is created from the add-in's root container. Context registrations of the calling
    ///         scope (which may belong to a different document) are never inherited. Nested scopes for
    ///         different documents are supported.
    ///     </para>
    ///     <para>
    ///         While the scope is alive, other Scotec.Revit add-ins that call a plain
    ///         <see cref="IRevitScopeFactory.CreateScope" /> are treated as running inside an event handler:
    ///         they receive no context rather than a context bound to the active document.
    ///     </para>
    /// </remarks>
    IServiceScope CreateScope(Document document, RevitDocumentScopeOptions? options = null);

    /// <summary>
    ///     Creates a scope with <see cref="CreateScope(Document, RevitDocumentScopeOptions)" /> and resolves
    ///     <typeparamref name="TService" /> from it, so that consumers do not need to use the scope's
    ///     <see cref="IServiceProvider" /> as a service locator.
    /// </summary>
    /// <typeparam name="TService">The service to resolve.</typeparam>
    /// <param name="document">
    ///     The document the scope operates on. It is never replaced by the active document.
    /// </param>
    /// <param name="options">
    ///     Optional settings. When <see langword="null" />, only <see cref="IRevitContext" /> is registered.
    /// </param>
    /// <returns>
    ///     A <see cref="ScopedService{TService}" /> that owns the scope. The caller must dispose it when the
    ///     operation is complete.
    /// </returns>
    /// <exception cref="System.ArgumentNullException">
    ///     Thrown when <paramref name="document" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="System.ArgumentException">
    ///     Thrown when <paramref name="document" /> is no longer valid.
    /// </exception>
    /// <exception cref="System.InvalidOperationException">
    ///     Thrown when <typeparamref name="TService" /> is not registered, or when a required
    ///     <see cref="IRevitUiContext" /> cannot be provided for <paramref name="document" />.
    /// </exception>
    /// <remarks>
    ///     The remarks of <see cref="CreateScope(Document, RevitDocumentScopeOptions)" /> apply. If resolving fails,
    ///     the scope is disposed before the exception is propagated.
    /// </remarks>
    ScopedService<TService> CreateScopedService<TService>(Document document, RevitDocumentScopeOptions? options = null)
        where TService : notnull;
}
