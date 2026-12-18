// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the small stand-ins: tags, avatars and skeletons.</summary>
public sealed class ElementTokensTests
{
    /// <summary>The frame's width.</summary>
    private const int Width = 640;

    /// <summary>The frame's height.</summary>
    private const int Height = 480;

    /// <summary>The side of a test picture.</summary>
    private const int PictureSide = 8;

    /// <summary>An opaque red in premultiplied BGRA.</summary>
    private const uint Red = 0xFFFF0000;

    /// <summary>A name of three words.</summary>
    private const string FullName = "ada king lovelace";

    /// <summary>The lines of a text skeleton.</summary>
    private const int Lines = 4;

    /// <summary>Checks a checkable tag turns over by click and key, and signals only the user's changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tag_Checkable_TurnsOverByClickAndKey()
    {
        var tag = new Tag { Text = "Urgent", IsCheckable = true };
        using var driver = new ElementDriver(tag, Width, Height);
        var changes = new List<bool>();
        using var watch = tag.IsCheckedChanged.SubscribeSafe(changes.Add);

        driver.Click(tag);
        var clicked = tag.IsChecked;
        driver.Host.Focus(tag);
        _ = driver.Key(Key.Space);
        var spaced = tag.IsChecked;
        _ = driver.Key(Key.Enter);
        var unused = driver.Key(Key.Delete);
        tag.IsChecked = false;

        await Assert.That(clicked).IsTrue();
        await Assert.That(spaced).IsFalse();
        await Assert.That(unused).IsFalse();
        await Assert.That(changes).IsEquivalentTo([true, false, true]);
        await Assert.That(ElementKinds.Role(tag)).IsEqualTo(AccessibleRole.ToggleButton);
        await Assert.That(ElementKinds.NameOf(tag)).IsEqualTo("Urgent");
        await Assert.That(ElementKinds.Actions(tag)).IsEquivalentTo(ActionSets.Toggle);
        await Assert.That(ElementKinds.Act(tag)).IsTrue();
        await Assert.That(ElementKinds.States(tag) & AccessibleStates.Checked).IsEqualTo(AccessibleStates.Checked);
    }

    /// <summary>Checks a removable tag signals its removal from its cross and from Delete and Backspace, and lights its cross under the pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tag_Removable_SignalsRemoval()
    {
        var tag = new Tag { Text = "Draft", IsRemovable = true };
        using var driver = new ElementDriver(tag, Width, Height);
        var removed = 0;
        using var watch = tag.Removed.SubscribeSafe(_ => removed++);
        var cross = TokenPainter.RemoveBounds(driver.Host.Look, tag.Bounds);
        var middle = ElementDriver.MiddleY(tag);

        var lit = driver.Move(cross.X + 1, middle);
        var still = driver.Move(cross.X + 1 + 1, middle);
        driver.Paint();
        var off = driver.Move(tag.Bounds.X + 1, middle);
        driver.ClickAt(tag.Bounds.X + 1, middle);
        var notRemoved = removed;
        driver.ClickAt(cross.X + 1, middle);
        driver.Host.Focus(tag);
        _ = driver.Key(Key.Delete);
        _ = driver.Key(Key.Back);
        _ = driver.Leave();
        var hoverAfter = tag.HoverRemove;
        var role = ElementKinds.Role(tag);
        _ = ElementKinds.Act(tag);

        await Assert.That(lit).IsTrue();
        await Assert.That(still).IsFalse();
        await Assert.That(off).IsTrue();
        await Assert.That(notRemoved).IsEqualTo(0);
        await Assert.That(removed).IsEqualTo(1 + 1 + 1 + 1);
        await Assert.That(hoverAfter).IsFalse();
        await Assert.That(tag.IsChecked).IsFalse();
        await Assert.That(role).IsEqualTo(AccessibleRole.Button);
        await Assert.That(ElementKinds.Actions(tag)).IsEquivalentTo(ActionSets.Click);
    }

    /// <summary>Checks a tag that is neither checkable nor removable, or is disabled, ignores the user and is only a label.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Tag_Plain_OrDisabled_IgnoresTheUser()
    {
        var plain = new Tag { Text = "Note" };
        var disabled = new Tag { Text = "Off", IsCheckable = true, IsRemovable = true, IsEnabled = false };
        using var row = new Row();
        row.Add(plain);
        row.Add(disabled);
        using var driver = new ElementDriver(row, Width, Height);
        var removed = 0;
        using var watch = disabled.Removed.SubscribeSafe(_ => removed++);

        driver.Click(plain);
        disabled.Toggle();
        disabled.Remove();
        driver.Paint();

        await Assert.That(plain.IsChecked).IsFalse();
        await Assert.That(disabled.IsChecked).IsFalse();
        await Assert.That(removed).IsEqualTo(0);
        await Assert.That(ElementKinds.TakesKeyboard(plain)).IsFalse();
        await Assert.That(ElementKinds.Role(plain)).IsEqualTo(AccessibleRole.Label);
        await Assert.That(ElementKinds.Actions(plain)).IsNull();
        await Assert.That(ElementKinds.Act(plain)).IsFalse();
        await Assert.That(ElementTokens.Hover(driver.Host.Look, plain, 0)).IsFalse();
        await Assert.That(ElementTokens.Key(plain, Key.Space)).IsFalse();
    }

    /// <summary>Checks an avatar's initials and colour come from the name, and the same name always gives the same colour.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Avatar_InitialsAndColourComeFromTheName()
    {
        var avatar = new Avatar { Text = FullName };
        using var driver = new ElementDriver(avatar, Width, Height);
        var look = driver.Host.Look;

        await Assert.That(avatar.Initials).IsEqualTo("AL");
        await Assert.That(TokenPainter.Initials("Grace")).IsEqualTo("G");
        await Assert.That(TokenPainter.Initials("  ")).IsEqualTo(string.Empty);
        await Assert.That(TokenPainter.Initials(null)).IsEqualTo(string.Empty);
        await Assert.That(TokenPainter.Initials("@ #")).IsEqualTo(string.Empty);
        await Assert.That(TokenPainter.Initials("😀 émile")).IsEqualTo("É");
        await Assert.That(TokenPainter.AvatarColor(look, FullName)).IsEqualTo(TokenPainter.AvatarColor(look, FullName));
        await Assert.That(TokenPainter.AvatarColor(look, null)).IsEqualTo(TokenPainter.AvatarColor(look, string.Empty));
        await Assert.That(ElementKinds.Role(avatar)).IsEqualTo(AccessibleRole.Image);
        await Assert.That(ElementKinds.NameOf(avatar)).IsEqualTo(FullName);
    }

    /// <summary>
    /// Checks an avatar's picture is drawn as a circle, its corners covered in the colour behind it, and its surface is kept between
    /// frames and let go when the element is disposed.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Avatar_Picture_IsDrawnAsACircle()
    {
        using var frame = new CpuFrame(Width, Height);
        var look = TestLook.For(frame.Shapes);
        var avatar = new Avatar { Text = FullName, Image = Picture(), Width = Width >> 2, Height = Width >> 2 };
        using var card = new Card();
        card.Add(avatar);
        var grouped = new Avatar();
        using var group = new Group();
        group.Add(grouped);
        using var driver = new ElementDriver(card, Width, Height);
        driver.Paint();
        var kept = avatar.Surface;
        driver.Paint();
        var same = avatar.Surface;
        avatar.Image = Picture();
        driver.Paint();
        var replaced = avatar.Surface;

        await Assert.That(kept).IsNotNull();
        await Assert.That(same).IsSameReferenceAs(kept);
        await Assert.That(replaced).IsNotSameReferenceAs(kept);
        await Assert.That(ElementTokens.BackdropOf(look, avatar)).IsEqualTo(look.Palette.View.Background);
        await Assert.That(ElementTokens.BackdropOf(look, new Avatar())).IsEqualTo(look.Palette.Window.Background);
        await Assert.That(ElementTokens.BackdropOf(look, grouped)).IsEqualTo(SurfacePainter.GroupFill(look));
    }

    /// <summary>Checks the circle mask leaves a picture's middle and covers its corners in the colour behind it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AvatarPainter_MasksThePicturesCorners()
    {
        const uint Backdrop = 0xFF00FF00;
        const int Side = 64;
        using var frame = new CpuFrame(Width, Height);
        var look = TestLook.For(frame.Shapes);
        using var picture = ElementImages.Upload(frame.Shapes.Surfaces, Picture());
        using (var pass = frame.Backend.BeginFrame())
        {
            pass.Clear(Backdrop);
            TokenPainter.Avatar(pass, look, new(0, 0, Side, Side), "AL", Red, picture, Backdrop);
            TokenPainter.Avatar(pass, look, new(Side, 0, 0, Side), "AL", Red, picture, Backdrop);
        }

        await Assert.That(frame.Pixel(Side >> 1, Side >> 1)).IsEqualTo(Red);
        await Assert.That(frame.Pixel(1, 1)).IsEqualTo(Backdrop);
        await Assert.That(frame.Pixel(Side - 1 - 1, Side - 1 - 1)).IsEqualTo(Backdrop);
    }

    /// <summary>Checks a skeleton measures and draws each shape, stretches unless round, and tells a reader the content is loading.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Skeleton_ShapesAndLoadingState()
    {
        var text = new Skeleton { Lines = Lines, Text = "Loading comments" };
        var block = new Skeleton { Shape = SkeletonShape.Block };
        var circle = new Skeleton { Shape = SkeletonShape.Circle };
        using var column = new Column();
        column.Add(text);
        column.Add(block);
        column.Add(circle);
        using var driver = new ElementDriver(column, Width, Height);
        var look = driver.Host.Look;
        driver.Paint();
        text.Lines = AtRunTime.Value(int.MaxValue);
        var most = text.Lines;
        text.Lines = AtRunTime.Value(0);

        await Assert.That(most).IsEqualTo(Skeleton.MostLines);
        await Assert.That(text.Lines).IsEqualTo(1);
        await Assert.That(TokenPainter.MeasureSkeleton(look, SkeletonShape.Text, Lines).Height).IsEqualTo((double)look.Metrics.RowHeight * Lines);
        await Assert.That(TokenPainter.MeasureSkeleton(look, SkeletonShape.Circle, 1)).IsEqualTo(TokenPainter.MeasureAvatar(look));
        await Assert.That(ElementKinds.Stretches(text)).IsTrue();
        await Assert.That(ElementKinds.Stretches(block)).IsTrue();
        await Assert.That(ElementKinds.Stretches(circle)).IsFalse();
        await Assert.That(ElementKinds.Role(text)).IsEqualTo(AccessibleRole.ProgressBar);
        await Assert.That(ElementKinds.NameOf(text)).IsEqualTo("Loading comments");
        await Assert.That(ElementKinds.States(text)).IsEqualTo(AccessibleStates.Busy);
    }

    /// <summary>Checks the family leaves other kinds alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OtherKinds_AreLeftAlone()
    {
        using var label = new Label();
        using var driver = new ElementDriver(label, Width, Height);
        var look = driver.Host.Look;
        ElementTokens.Leave(label);

        await Assert.That(ElementTokens.Measure(look, label)).IsNull();
        await Assert.That(ElementTokens.Click(look, label, 0)).IsFalse();
        await Assert.That(ElementTokens.Key(label, Key.Space)).IsFalse();
        await Assert.That(ElementTokens.Hover(look, label, 0)).IsFalse();
        await Assert.That(ElementTokens.RoleOf(label)).IsNull();
        await Assert.That(ElementTokens.NameOf(label)).IsNull();
        await Assert.That(ElementTokens.StatesOf(label)).IsEqualTo(AccessibleStates.None);
    }

    /// <summary>Draws each stand-in with the soft light scheme and writes the picture.</summary>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gallery_DrawsTokens(CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(Width, Height);
        using var root = new Column();
        using var tags = new Row();
        tags.Add(new Tag { Text = "Plain" });
        tags.Add(new Tag { Text = "Filter", IsCheckable = true, IsChecked = true });
        tags.Add(new Tag { Text = "Removable", IsRemovable = true });
        tags.Add(new Tag { Text = "Disabled", IsRemovable = true, IsEnabled = false });
        root.Add(tags);
        using var people = new Row();
        people.Add(new Avatar { Text = FullName });
        people.Add(new Avatar { Text = "Grace Hopper" });
        people.Add(new Avatar { Text = "Alan Turing", Image = Picture() });
        root.Add(people);
        root.Add(new Skeleton { Lines = Lines });
        root.Add(new Skeleton { Shape = SkeletonShape.Circle });
        using var host = await ElementsGallery.DrawAsync(frame, Theming.SoftPalettes.Light, "elements-tokens.png", root, cancellationToken);

        foreach (var child in root.Children)
        {
            await Assert.That(child.Bounds.Height).IsGreaterThan(0);
        }
    }

    /// <summary>Makes a small opaque red picture.</summary>
    /// <returns>The picture.</returns>
    private static ImagePixels Picture()
    {
        var pixels = new byte[PictureSide * PictureSide * sizeof(uint)];
        for (var i = 0; i < pixels.Length; i += sizeof(uint))
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(pixels.AsSpan(i), Red);
        }

        return new(PictureSide, PictureSide, pixels);
    }
}
