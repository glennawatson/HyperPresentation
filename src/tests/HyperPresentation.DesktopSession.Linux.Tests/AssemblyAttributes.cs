// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;

// These tests read the process's environment variables, which every test in the process shares, so they run one at a time.
[assembly: NotInParallel]
[assembly: SupportedOSPlatform("linux")]
