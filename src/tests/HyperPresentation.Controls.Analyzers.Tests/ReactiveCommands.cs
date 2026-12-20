// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Analyzers.Tests;

/// <summary>A stand-in for ReactiveUI's typed commands, which are known by the name of their interface.</summary>
internal static class ReactiveCommands
{
    /// <summary>ReactiveUI's command, in the namespace of each of its packages, and the unit type of System.Reactive.</summary>
    internal const string Source = """
        #nullable enable
        namespace ReactiveUI
        {
            public interface IReactiveCommand<in TParam, out TResult> : System.IObservable<TResult>
            {
            }

            public sealed class ReactiveCommand<TParam, TResult> : IReactiveCommand<TParam, TResult>, System.Windows.Input.ICommand
            {
                event System.EventHandler? System.Windows.Input.ICommand.CanExecuteChanged { add { } remove { } }
                public System.IObservable<TResult> Execute(TParam parameter) => this;
                public System.IObservable<TResult> Execute() => this;
                public System.IDisposable Subscribe(System.IObserver<TResult> observer) => null!;
                bool System.Windows.Input.ICommand.CanExecute(object? parameter) => true;
                void System.Windows.Input.ICommand.Execute(object? parameter) { }
            }
        }

        namespace ReactiveUI.Reactive
        {
            public interface IReactiveCommand<in TParam, out TResult>
            {
            }

            public interface IRunCommand<TParam> : IReactiveCommand<TParam, int>, System.Windows.Input.ICommand
            {
            }
        }

        namespace System.Reactive
        {
            public struct Unit
            {
            }
        }
        """;
}
