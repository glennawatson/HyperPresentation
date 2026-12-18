// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Platform.MacOS.Cocoa;

/// <summary>A window the application delegate can ask to close the way a person closes it, when the application is asked to quit.</summary>
internal interface ICocoaClosable
{
    /// <summary>Reports a request to close, which the app may refuse or take time over, such as to ask about unsaved work first.</summary>
    void AskToClose();
}
