// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Testing;
using TUnit.Core.Executors;

// These tests open real Win32 windows, create Direct3D devices and use the desktop's clipboard and UI Automation, which belong to the whole
// machine, so they run one at a time. RunOnSystem.cs limits them to Windows.
[assembly: NotInParallel]
[assembly: SupportedOSPlatform("windows")]
[assembly: TestExecutor<DesktopSessionRestoringExecutor>]
