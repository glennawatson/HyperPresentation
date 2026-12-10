// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// The other test projects run one test at a time through the shared testconfig.json, which this app bundle does not carry. Run
// alone, the Metal tests share the runner's virtual GPU with no other test; run in parallel, Metal sometimes made no frame texture.
[assembly: NotInParallel]
