// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Testing;
using TUnit.Core.Executors;

// The test opens a real window on a headless compositor and types at it, so it runs alone.
[assembly: NotInParallel]
[assembly: SupportedOSPlatform("linux")]
[assembly: TestExecutor<DesktopSessionRestoringExecutor>]
