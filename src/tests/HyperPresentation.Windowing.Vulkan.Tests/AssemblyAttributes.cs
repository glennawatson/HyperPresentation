// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;
using TUnit.Core.Executors;

// These tests create Vulkan instances and devices on the machine's GPU, which the whole machine shares, so they run one at a time. Vulkan runs on
// any system, so the assembly has no operating system gate. A machine with no Vulkan driver skips the tests that need one.
[assembly: NotInParallel]
[assembly: TestExecutor<DesktopSessionRestoringExecutor>]
