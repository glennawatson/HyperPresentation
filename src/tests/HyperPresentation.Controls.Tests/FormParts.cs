// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>A small form and the controls of it a test reaches.</summary>
/// <param name="Form">The form.</param>
/// <param name="Field">Its text field.</param>
/// <param name="Save">Its button.</param>
[DebuggerDisplay("FormParts")]
internal sealed record FormParts(Column Form, TextField Field, Button Save);
