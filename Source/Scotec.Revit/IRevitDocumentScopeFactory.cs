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
    ///     Creates a new DI scope that never binds a Revit context on its own.
    /// </summary>
    /// <param name="configure">
    ///     An optional callback to register additional services in the scope.
    /// </param>
    /// <returns>
    ///     A new <see cref="IServiceScope" />. The caller must dispose it when the operation is complete.
    /// </returns>
    /// <remarks>
    ///     <para>
    ///         Unlike <see cref="IRevitScopeFactory.CreateScope" />, this method never consults the state of other
    ///         Scotec.Revit add-ins and never creates an <see cref="IRevitContext" /> from the active document.
    ///         It is intended for infrastructure code, for example a long-lived host scope that is created outside
    ///         of a Revit API context.
    ///     </para>
    ///     <para>
    ///         The scope is a child of the scope this factory was resolved from. It only sees
    ///         <see cref="IRevitContext" /> / <see cref="IRevitUiContext" /> if that scope already provides them.
    ///         Resolve this factory from the add-in's root provider to get a scope without any context.
    ///     </para>
    /// </remarks>
    IServiceScope CreateContextFreeScope(Action<IServiceCollection>? configure = null);
}
