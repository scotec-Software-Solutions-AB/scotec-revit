// Copyright © 2023 - 2026 Olaf Meyer
// Copyright © 2023 - 2026 scotec Software Solutions AB, www.scotec.com
// This file is licensed to you under the MIT license.

using System;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;

namespace Scotec.Revit;

/// <summary>
///     Options for <see cref="IRevitDocumentScopeFactory.CreateScope" />.
/// </summary>
[PublicAPI]
public sealed class RevitDocumentScopeOptions
{
    /// <summary>
    ///     Gets the policy that controls whether <see cref="IRevitUiContext" /> is registered in the new scope.
    ///     The default is <see cref="RevitUiContextPolicy.Never" />.
    /// </summary>
    public RevitUiContextPolicy UiContext { get; init; } = RevitUiContextPolicy.Never;

    /// <summary>
    ///     Gets an optional callback that registers additional services in the new scope.
    /// </summary>
    public Action<IServiceCollection>? ConfigureServices { get; init; }
}

/// <summary>
///     Controls whether <see cref="IRevitDocumentScopeFactory" /> registers <see cref="IRevitUiContext" /> in a
///     document scope.
/// </summary>
/// <remarks>
///     <see cref="IRevitUiContext" /> exposes <see cref="IRevitUiContext.UiDocument" /> and
///     <see cref="IRevitUiContext.ActiveView" />, which must describe the same document as
///     <see cref="IRevitContext.Document" />. It can therefore only be provided when all of the following hold:
///     the add-in is a UI add-in (<see cref="IGlobalRevitUiContext" /> is registered), and the requested document
///     is the document currently open in the active <see cref="Autodesk.Revit.UI.UIDocument" />.
/// </remarks>
[PublicAPI]
public enum RevitUiContextPolicy
{
    /// <summary>
    ///     Only <see cref="IRevitContext" /> is registered.
    /// </summary>
    Never,

    /// <summary>
    ///     <see cref="IRevitUiContext" /> is registered when it can be provided for the requested document;
    ///     otherwise it is silently omitted.
    /// </summary>
    IfAvailable,

    /// <summary>
    ///     <see cref="IRevitUiContext" /> is registered when it can be provided for the requested document;
    ///     otherwise <see cref="System.InvalidOperationException" /> is thrown.
    /// </summary>
    Required
}
