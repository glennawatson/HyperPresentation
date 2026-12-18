// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// These tests pack the release's packages and build real projects against them. The packing and the builds share the machine's NuGet packages
// cache and the build servers, so they run one at a time.
[assembly: NotInParallel]
