// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Text.Fonts;

/// <summary>
/// Runs Type 2 charstrings (Adobe Technical Note #5177) and sends the outline to a sink. The argument stack and
/// transient array live inline, so a run does not allocate.
/// </summary>
[System.Diagnostics.DebuggerDisplay("Type2Interpreter: {_data.Length} bytes, width only {_widthOnly}")]
public ref struct Type2Interpreter
{
    /// <summary>The first byte that starts an operand.</summary>
    private const int FirstOperandByte = 32;

    /// <summary>The prefix of a 16-bit integer.</summary>
    private const int ShortInt = 28;

    /// <summary>The prefix of a 16.16 fixed-point number.</summary>
    private const int Fixed = 255;

    /// <summary>The last single-byte integer.</summary>
    private const int SmallIntEnd = 246;

    /// <summary>The bias of single-byte integers.</summary>
    private const int SmallIntBias = 139;

    /// <summary>The first negative two-byte integer prefix.</summary>
    private const int NegativeStart = 251;

    /// <summary>The first positive two-byte integer prefix.</summary>
    private const int PositiveStart = 247;

    /// <summary>The bias of two-byte integers.</summary>
    private const int TwoByteBias = 108;

    /// <summary>The bits in a byte.</summary>
    private const int ByteBits = 8;

    /// <summary>The scale of a 16.16 fixed-point number.</summary>
    private const float FixedScale = 65536F;

    /// <summary>The size of a 16.16 fixed-point number.</summary>
    private const int FixedSize = 4;

    /// <summary>The number of stems one hint mask byte covers.</summary>
    private const int StemsPerMaskByte = 8;

    /// <summary>The arguments of the accented-character form of endchar.</summary>
    private const int SeacArguments = 4;

    /// <summary>The subroutine bias for small subroutine counts.</summary>
    private const int SmallBias = 107;

    /// <summary>The subroutine bias for medium subroutine counts.</summary>
    private const int MediumBias = 1131;

    /// <summary>The subroutine bias for large subroutine counts.</summary>
    private const int LargeBias = 32_768;

    /// <summary>The largest count that uses the small bias.</summary>
    private const int SmallBiasLimit = 1240;

    /// <summary>The largest count that uses the medium bias.</summary>
    private const int MediumBiasLimit = 33_900;

    /// <summary>The and operator.</summary>
    private const int OpAnd = 3;

    /// <summary>The or operator.</summary>
    private const int OpOr = 4;

    /// <summary>The not operator.</summary>
    private const int OpNot = 5;

    /// <summary>The abs operator.</summary>
    private const int OpAbs = 9;

    /// <summary>The add operator.</summary>
    private const int OpAdd = 10;

    /// <summary>The sub operator.</summary>
    private const int OpSub = 11;

    /// <summary>The neg operator.</summary>
    private const int OpNeg = 14;

    /// <summary>The eq operator.</summary>
    private const int OpEq = 15;

    /// <summary>The drop operator.</summary>
    private const int OpDrop = 18;

    /// <summary>The put operator.</summary>
    private const int OpPut = 20;

    /// <summary>The get operator.</summary>
    private const int OpGet = 21;

    /// <summary>The ifelse operator.</summary>
    private const int OpIfElse = 22;

    /// <summary>The random operator.</summary>
    private const int OpRandom = 23;

    /// <summary>The mul operator.</summary>
    private const int OpMul = 24;

    /// <summary>The dup operator.</summary>
    private const int OpDup = 27;

    /// <summary>The exch operator.</summary>
    private const int OpExch = 28;

    /// <summary>The roll operator.</summary>
    private const int OpRoll = 30;

    /// <summary>The hflex operator.</summary>
    private const int OpHFlex = 34;

    /// <summary>The flex operator.</summary>
    private const int OpFlex = 35;

    /// <summary>The hflex1 operator.</summary>
    private const int OpHFlex1 = 36;

    /// <summary>The flex1 operator.</summary>
    private const int OpFlex1 = 37;

    /// <summary>The value random returns; any value in (0, 1] is allowed, and a fixed one keeps output stable.</summary>
    private const float RandomValue = 0.5F;

    /// <summary>The arguments of ifelse.</summary>
    private const int IfElseArguments = 4;

    /// <summary>The arguments of hflex.</summary>
    private const int HFlexArguments = 7;

    /// <summary>The arguments of flex.</summary>
    private const int FlexArguments = 13;

    /// <summary>The arguments of hflex1.</summary>
    private const int HFlex1Arguments = 9;

    /// <summary>The arguments of flex1.</summary>
    private const int Flex1Arguments = 11;

    /// <summary>The index of the seventh argument.</summary>
    private const int Seventh = 6;

    /// <summary>The index of the eighth argument.</summary>
    private const int Eighth = 7;

    /// <summary>The index of the ninth argument.</summary>
    private const int Ninth = 8;

    /// <summary>The index of the tenth argument.</summary>
    private const int Tenth = 9;

    /// <summary>The index of the eleventh argument.</summary>
    private const int Eleventh = 10;

    /// <summary>The largest difference eq treats as equal: half the step of a 16.16 fixed-point number.</summary>
    private const float EqualTolerance = 1F / 131_072F;

    /// <summary>The rmoveto operator.</summary>
    private const int RMoveTo = 21;

    /// <summary>The hmoveto operator.</summary>
    private const int HMoveTo = 22;

    /// <summary>The rlineto operator.</summary>
    private const int RLineTo = 5;

    /// <summary>The hlineto operator.</summary>
    private const int HLineTo = 6;

    /// <summary>The rrcurveto operator.</summary>
    private const int RRCurveTo = 8;

    /// <summary>The rcurveline operator.</summary>
    private const int RCurveLine = 24;

    /// <summary>The rlinecurve operator.</summary>
    private const int RLineCurve = 25;

    /// <summary>The vvcurveto operator.</summary>
    private const int VVCurveTo = 26;

    /// <summary>The hhcurveto operator.</summary>
    private const int HHCurveTo = 27;

    /// <summary>The hvcurveto operator.</summary>
    private const int HVCurveTo = 31;

    /// <summary>The arguments of one curve.</summary>
    private const int CurveArguments = 6;

    /// <summary>The arguments of one short curve in the h/v forms.</summary>
    private const int ShortCurveArguments = 4;

    /// <summary>The arguments left for the final curve of an alternating run that carries one extra coordinate.</summary>
    private const int LastCurveArguments = 5;

    /// <summary>The arguments of one line segment.</summary>
    private const int LineArguments = 2;

    /// <summary>The index of the third curve argument.</summary>
    private const int Third = 2;

    /// <summary>The index of the fourth curve argument.</summary>
    private const int Fourth = 3;

    /// <summary>The index of the fifth curve argument.</summary>
    private const int Fifth = 4;

    /// <summary>The index of the sixth curve argument.</summary>
    private const int Sixth = 5;

    /// <summary>The CFF data the subroutine indexes refer to.</summary>
    private readonly ReadOnlySpan<byte> _data;

    /// <summary>The global subroutines.</summary>
    private readonly CffIndex _globalSubrs;

    /// <summary>The local subroutines.</summary>
    private readonly CffIndex _localSubrs;

    /// <summary>The width added to an explicit width operand.</summary>
    private readonly float _nominalWidth;

    /// <summary>The width when a charstring gives none.</summary>
    private readonly float _defaultWidth;

    /// <summary>Whether the run stops once the width is known.</summary>
    private readonly bool _widthOnly;

    /// <summary>The argument stack.</summary>
    private readonly Span<float> _stack;

    /// <summary>The transient array.</summary>
    private readonly Span<float> _transient;

    /// <summary>The number of arguments on the stack.</summary>
    private int _count;

    /// <summary>The current x.</summary>
    private float _x;

    /// <summary>The current y.</summary>
    private float _y;

    /// <summary>The number of stem hints declared.</summary>
    private int _stems;

    /// <summary>Whether the width has been read.</summary>
    private bool _widthParsed;

    /// <summary>Whether a contour is open.</summary>
    private bool _open;

    /// <summary>Whether the run has finished.</summary>
    private bool _done;

    /// <summary>Initializes a new instance of the <see cref="Type2Interpreter"/> struct.</summary>
    /// <param name="data">The CFF data.</param>
    /// <param name="globalSubrs">The global subroutines.</param>
    /// <param name="widths">The local subroutines and the default and nominal widths.</param>
    /// <param name="widthOnly">Whether to stop once the width is known.</param>
    /// <param name="scratch">Space for the stack and transient array, at least <see cref="CharstringLimits.ScratchSize"/> values.</param>
    public Type2Interpreter(ReadOnlySpan<byte> data, CffIndex globalSubrs, CffPrivate widths, bool widthOnly, Span<float> scratch)
    {
        _data = data;
        _globalSubrs = globalSubrs;
        _localSubrs = widths.Subrs;
        _stack = scratch[..CharstringLimits.StackDepth];
        _transient = scratch.Slice(CharstringLimits.StackDepth, CharstringLimits.TransientSize);

        // The scratch comes from a shared pool, and the get operator can read a slot no put wrote: that reads zero, not
        // whatever an earlier glyph or thread left.
        _transient.Clear();
        _nominalWidth = widths.NominalWidth;
        _defaultWidth = widths.DefaultWidth;
        _widthOnly = widthOnly;
        Outcome = new(widths.DefaultWidth, false, 0, 0, 0, 0);
    }

    /// <summary>The outcome of one operator.</summary>
    private enum Flow
    {
        /// <summary>Carry on with the next byte.</summary>
        Continue = 0,

        /// <summary>Return from the current subroutine.</summary>
        Return = 1,

        /// <summary>Stop the whole run.</summary>
        End = 2,
    }

    /// <summary>The operator families of the one-byte operators.</summary>
    private enum Family
    {
        /// <summary>A reserved operator, which clears the stack.</summary>
        Reserved = 0,

        /// <summary>A stem hint operator.</summary>
        Stem = 1,

        /// <summary>A hint or counter mask operator.</summary>
        Mask = 2,

        /// <summary>A moveto operator.</summary>
        Move = 3,

        /// <summary>A line operator.</summary>
        Line = 4,

        /// <summary>A curve operator.</summary>
        Curve = 5,

        /// <summary>A local subroutine call.</summary>
        CallSubr = 6,

        /// <summary>A global subroutine call.</summary>
        CallGlobalSubr = 7,

        /// <summary>A subroutine return.</summary>
        Return = 8,

        /// <summary>The end of the charstring.</summary>
        EndChar = 9,

        /// <summary>A two-byte operator.</summary>
        Escape = 10,
    }

    /// <summary>The kind of a two-byte operator.</summary>
    private enum EscapeKind
    {
        /// <summary>The dotsection operator or a reserved operator, which clears the stack.</summary>
        Clear = 0,

        /// <summary>An operator with one argument.</summary>
        Unary = 1,

        /// <summary>An operator with two arguments.</summary>
        Binary = 2,

        /// <summary>A stack or storage operator.</summary>
        Stack = 3,

        /// <summary>A flex operator.</summary>
        Flex = 4,
    }

    /// <summary>Gets the width and any accented-character request the run found.</summary>
    public CharstringOutcome Outcome { get; private set; }

    /// <summary>Gets the family of each one-byte operator.</summary>
    private static ReadOnlySpan<byte> Families =>
    [
        0x00, 0x01, 0x00, 0x01, 0x03, 0x04, 0x04, 0x04, 0x05, 0x00, 0x06, 0x08, 0x0A, 0x00, 0x09, 0x00,
        0x00, 0x00, 0x01, 0x02, 0x02, 0x03, 0x03, 0x01, 0x05, 0x05, 0x05, 0x05, 0x00, 0x07, 0x05, 0x05,
    ];

    /// <summary>Gets the kind of each two-byte operator, indexed by its second byte.</summary>
    private static ReadOnlySpan<byte> EscapeKinds =>
    [
        0x00, 0x00, 0x00, 0x02, 0x02, 0x01, 0x00, 0x00, 0x00, 0x01, 0x02, 0x02, 0x02, 0x00, 0x01, 0x02,
        0x00, 0x00, 0x03, 0x00, 0x03, 0x03, 0x03, 0x03, 0x02, 0x00, 0x01, 0x03, 0x02, 0x03, 0x03, 0x00,
        0x00, 0x00, 0x04, 0x04, 0x04, 0x04,
    ];

    /// <summary>Gets the subroutine bias for a subroutine count.</summary>
    /// <param name="count">The count.</param>
    /// <returns>The bias.</returns>
    public static int Bias(int count) => count switch
    {
        < SmallBiasLimit => SmallBias,
        < MediumBiasLimit => MediumBias,
        _ => LargeBias,
    };

    /// <summary>Runs a charstring from a starting point.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="charstring">The charstring.</param>
    /// <param name="startX">The starting x, used to place an accent.</param>
    /// <param name="startY">The starting y.</param>
    /// <param name="sink">The sink.</param>
    public void Run<TSink>(ReadOnlySpan<byte> charstring, float startX, float startY, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        _x = startX;
        _y = startY;
        _ = Execute(charstring, 0, ref sink);
        ClosePath(ref sink);
    }

    /// <summary>Computes add, sub, mul or div.</summary>
    /// <param name="op">The operator.</param>
    /// <param name="a">The first operand.</param>
    /// <param name="b">The second operand.</param>
    /// <returns>The result; division by zero gives zero.</returns>
    private static float Calculate(int op, float a, float b) => op switch
    {
        OpAdd => a + b,
        OpSub => a - b,
        OpMul => a * b,
        _ => b is 0F ? 0F : a / b,
    };

    /// <summary>Computes the logical operators and eq, which give one for true and zero for false.</summary>
    /// <param name="op">The operator.</param>
    /// <param name="a">The first operand.</param>
    /// <param name="b">The second operand.</param>
    /// <returns>The result.</returns>
    private static float CompareValues(int op, float a, float b)
    {
        var truth = op switch
        {
            OpAnd => a is not 0F && b is not 0F,
            OpOr => a is not 0F || b is not 0F,
            _ => MathF.Abs(a - b) <= EqualTolerance,
        };

        return truth ? 1F : 0F;
    }

    /// <summary>Executes a charstring or subroutine.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="code">The bytes.</param>
    /// <param name="depth">The subroutine depth.</param>
    /// <param name="sink">The sink.</param>
    /// <returns>How the caller continues.</returns>
    private Flow Execute<TSink>(ReadOnlySpan<byte> code, int depth, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var position = 0;
        while (position < code.Length)
        {
            int b = code[position];
            if (b >= FirstOperandByte || b == ShortInt)
            {
                position = ReadNumber(code, position);
                continue;
            }

            position++;
            var family = (Family)Families[b];
            var flow = family <= Family.Curve
                ? RunPathOperator(family, b, code, ref position, ref sink)
                : RunFlowOperator(family, code, ref position, depth, ref sink);
            if (flow != Flow.Continue || _done)
            {
                return _done ? Flow.End : flow;
            }
        }

        return Flow.Continue;
    }

    /// <summary>Runs a hint or path operator.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="family">The operator family.</param>
    /// <param name="op">The operator.</param>
    /// <param name="code">The bytes.</param>
    /// <param name="position">The read position, after the operator.</param>
    /// <param name="sink">The sink.</param>
    /// <returns>Always <see cref="Flow.Continue"/>.</returns>
    private Flow RunPathOperator<TSink>(Family family, int op, ReadOnlySpan<byte> code, ref int position, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        switch (family)
        {
            case Family.Stem:
            {
                AddStems();
                break;
            }

            case Family.Mask:
            {
                AddStems();
                position = Math.Min(code.Length, position + ((_stems + StemsPerMaskByte - 1) / StemsPerMaskByte));
                break;
            }

            case Family.Move:
            {
                Move(op, ref sink);
                break;
            }

            case Family.Line:
            {
                Lines(op, ref sink);
                break;
            }

            case Family.Curve:
            {
                Curves(op, ref sink);
                break;
            }

            default:
            {
                _count = 0;
                break;
            }
        }

        return Flow.Continue;
    }

    /// <summary>Runs a subroutine, return, endchar or two-byte operator.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="family">The operator family.</param>
    /// <param name="code">The bytes.</param>
    /// <param name="position">The read position, after the operator.</param>
    /// <param name="depth">The subroutine depth.</param>
    /// <param name="sink">The sink.</param>
    /// <returns>How the caller continues.</returns>
    private Flow RunFlowOperator<TSink>(Family family, ReadOnlySpan<byte> code, ref int position, int depth, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        switch (family)
        {
            case Family.CallSubr:
            {
                return CallSubroutine(_localSubrs, depth, ref sink);
            }

            case Family.CallGlobalSubr:
            {
                return CallSubroutine(_globalSubrs, depth, ref sink);
            }

            case Family.Return:
            {
                return Flow.Return;
            }

            case Family.EndChar:
            {
                EndChar();
                return Flow.End;
            }

            default:
            {
                var op = FontBytes.U8(code, position);
                position++;
                RunEscape(op, ref sink);
                return Flow.Continue;
            }
        }
    }

    /// <summary>Calls a subroutine numbered by the top of the stack.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="subrs">The subroutines.</param>
    /// <param name="depth">The current depth.</param>
    /// <param name="sink">The sink.</param>
    /// <returns><see cref="Flow.End"/> when the subroutine ended the charstring.</returns>
    private Flow CallSubroutine<TSink>(CffIndex subrs, int depth, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        if (_count == 0 || depth >= CharstringLimits.MaxSubrDepth)
        {
            _count = 0;
            return Flow.Continue;
        }

        _count--;
        var index = (int)_stack[_count] + Bias(subrs.Count);
        var subr = subrs.Get(_data, index);
        if (subr.IsEmpty)
        {
            return Flow.Continue;
        }

        return Execute(subr, depth + 1, ref sink) == Flow.End ? Flow.End : Flow.Continue;
    }

    /// <summary>Handles endchar, including the accented-character form.</summary>
    private void EndChar()
    {
        TakeWidth(_count is 1 or SeacArguments + 1);
        if (_count >= SeacArguments)
        {
            Outcome = Outcome with
            {
                HasSeac = true,
                AccentX = _stack[0],
                AccentY = _stack[1],
                BaseCode = (int)_stack[Third],
                AccentCode = (int)_stack[SeacArguments - 1],
            };
        }

        _count = 0;
    }

    /// <summary>Reads an operand and pushes it.</summary>
    /// <param name="code">The bytes.</param>
    /// <param name="position">The operand's first byte.</param>
    /// <returns>The position after the operand.</returns>
    private int ReadNumber(ReadOnlySpan<byte> code, int position)
    {
        int b = code[position];
        float value;
        int size;
        if (b == ShortInt)
        {
            value = FontBytes.S16(code, position + 1);
            size = 1 + FontBytes.U16Size;
        }
        else if (b <= SmallIntEnd)
        {
            value = b - SmallIntBias;
            size = 1;
        }
        else if (b == Fixed)
        {
            value = (int)FontBytes.U32(code, position + 1) / FixedScale;
            size = 1 + FixedSize;
        }
        else
        {
            var next = FontBytes.U8(code, position + 1);
            value = b < NegativeStart ? ((b - PositiveStart) << ByteBits) + next + TwoByteBias : -((b - NegativeStart) << ByteBits) - next - TwoByteBias;
            size = FontBytes.U16Size;
        }

        Push(value);
        return position + size;
    }

    /// <summary>Pushes a value, dropping it when the stack is full.</summary>
    /// <param name="value">The value.</param>
    private void Push(float value)
    {
        if (_count >= CharstringLimits.StackDepth)
        {
            return;
        }

        _stack[_count] = value;
        _count++;
    }

    /// <summary>Reads the width the first stack-clearing operator may carry.</summary>
    /// <param name="hasExtra">Whether the stack has one more argument than the operator takes.</param>
    private void TakeWidth(bool hasExtra)
    {
        var parsed = _widthParsed;
        _widthParsed = true;
        if (parsed)
        {
            return;
        }

        if (hasExtra && _count > 0)
        {
            Outcome = Outcome with { Width = _nominalWidth + _stack[0] };
            _stack[1.._count].CopyTo(_stack);
            _count--;
        }
        else
        {
            Outcome = Outcome with { Width = _defaultWidth };
        }

        _done = _widthOnly;
    }

    /// <summary>Counts stem hints, including the implied vstems before a hint mask.</summary>
    private void AddStems()
    {
        TakeWidth((_count & 1) != 0);
        _stems += _count / LineArguments;
        _count = 0;
    }

    /// <summary>Runs a two-byte operator.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="op">The second byte.</param>
    /// <param name="sink">The sink.</param>
    private void RunEscape<TSink>(int op, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var kind = (uint)op < (uint)EscapeKinds.Length ? (EscapeKind)EscapeKinds[op] : EscapeKind.Clear;
        switch (kind)
        {
            case EscapeKind.Unary:
            {
                RunUnary(op);
                break;
            }

            case EscapeKind.Binary:
            {
                RunBinary(op);
                break;
            }

            case EscapeKind.Stack:
            {
                RunStackOperator(op);
                break;
            }

            case EscapeKind.Flex:
            {
                Flex(op, ref sink);
                _count = 0;
                break;
            }

            default:
            {
                _count = 0;
                break;
            }
        }
    }

    /// <summary>Runs a one-argument operator.</summary>
    /// <param name="op">The operator.</param>
    private void RunUnary(int op)
    {
        if (_count == 0)
        {
            return;
        }

        var value = _stack[_count - 1];
        _stack[_count - 1] = op switch
        {
            OpAbs => MathF.Abs(value),
            OpNeg => -value,
            OpNot => value is 0F ? 1F : 0F,
            _ => MathF.Sqrt(MathF.Max(value, 0)),
        };
    }

    /// <summary>Runs a two-argument operator.</summary>
    /// <param name="op">The operator.</param>
    private void RunBinary(int op)
    {
        if (_count < LineArguments)
        {
            return;
        }

        var a = _stack[_count - LineArguments];
        var b = _stack[_count - 1];
        if (op == OpExch)
        {
            _stack[_count - LineArguments] = b;
            _stack[_count - 1] = a;
            return;
        }

        _count--;
        _stack[_count - 1] = op is OpAnd or OpOr or OpEq ? CompareValues(op, a, b) : Calculate(op, a, b);
    }

    /// <summary>Runs a stack or storage operator.</summary>
    /// <param name="op">The operator.</param>
    private void RunStackOperator(int op)
    {
        switch (op)
        {
            case OpDrop:
            {
                _count = Math.Max(_count - 1, 0);
                break;
            }

            case OpDup:
            {
                Push(_count > 0 ? _stack[_count - 1] : 0);
                break;
            }

            case OpRandom:
            {
                Push(RandomValue);
                break;
            }

            case OpPut or OpGet:
            {
                Store(op == OpPut);
                break;
            }

            case OpIfElse:
            {
                IfElse();
                break;
            }

            default:
            {
                Reorder(op == OpRoll);
                break;
            }
        }
    }

    /// <summary>Runs put or get on the transient array.</summary>
    /// <param name="put">Whether the operator is put.</param>
    private void Store(bool put)
    {
        if (_count < (put ? LineArguments : 1))
        {
            _count = 0;
            return;
        }

        var slot = (int)_stack[_count - 1];
        if (put)
        {
            if ((uint)slot < CharstringLimits.TransientSize)
            {
                _transient[slot] = _stack[_count - LineArguments];
            }

            _count -= LineArguments;
            return;
        }

        _stack[_count - 1] = (uint)slot < CharstringLimits.TransientSize ? _transient[slot] : 0;
    }

    /// <summary>Runs ifelse.</summary>
    private void IfElse()
    {
        if (_count < IfElseArguments)
        {
            _count = 0;
            return;
        }

        var bottom = _count - IfElseArguments;
        var choice = _stack[bottom + Third] <= _stack[bottom + Fourth] ? _stack[bottom] : _stack[bottom + 1];
        _count = bottom + 1;
        _stack[bottom] = choice;
    }

    /// <summary>Runs index or roll.</summary>
    /// <param name="roll">Whether the operator is roll.</param>
    private void Reorder(bool roll)
    {
        if (!roll)
        {
            if (_count > 0)
            {
                var back = Math.Max((int)_stack[_count - 1], 0);
                _stack[_count - 1] = _count - LineArguments >= back ? _stack[_count - LineArguments - back] : 0;
            }

            return;
        }

        if (_count < LineArguments)
        {
            _count = 0;
            return;
        }

        var shift = (int)_stack[_count - 1];
        var size = (int)_stack[_count - LineArguments];
        _count -= LineArguments;
        if (size <= 0 || size > _count)
        {
            return;
        }

        var window = _stack.Slice(_count - size, size);
        var amount = ((shift % size) + size) % size;
        window.Reverse();
        window[..amount].Reverse();
        window[amount..].Reverse();
    }

    /// <summary>Runs one of the flex operators, which draw two curves.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="op">The operator.</param>
    /// <param name="sink">The sink.</param>
    private void Flex<TSink>(int op, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var startY = _y;
        if (op == OpFlex && _count >= FlexArguments)
        {
            RelativeCurve(0, ref sink);
            RelativeCurve(CurveArguments, ref sink);
        }
        else if (op == OpHFlex && _count >= HFlexArguments)
        {
            HFlex(startY, ref sink);
        }
        else if (op == OpHFlex1 && _count >= HFlex1Arguments)
        {
            HFlex1(startY, ref sink);
        }
        else if (op == OpFlex1 && _count >= Flex1Arguments)
        {
            Flex1(ref sink);
        }
    }

    /// <summary>Runs hflex.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="startY">The y at the start of the flex.</param>
    /// <param name="sink">The sink.</param>
    private void HFlex<TSink>(float startY, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var x1 = _x + _stack[0];
        var x2 = x1 + _stack[1];
        var y2 = _y + _stack[Third];
        var x3 = x2 + _stack[Fourth];
        CurveTo(x1, _y, x2, y2, x3, y2, ref sink);
        var x4 = _x + _stack[Fifth];
        var x5 = x4 + _stack[Sixth];
        CurveTo(x4, y2, x5, startY, x5 + _stack[Seventh], startY, ref sink);
    }

    /// <summary>Runs hflex1.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="startY">The y at the start of the flex.</param>
    /// <param name="sink">The sink.</param>
    private void HFlex1<TSink>(float startY, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var x1 = _x + _stack[0];
        var y1 = _y + _stack[1];
        var x2 = x1 + _stack[Third];
        var y2 = y1 + _stack[Fourth];
        CurveTo(x1, y1, x2, y2, x2 + _stack[Fifth], y2, ref sink);
        var x4 = _x + _stack[Sixth];
        var x5 = x4 + _stack[Seventh];
        var y5 = _y + _stack[Eighth];
        CurveTo(x4, _y, x5, y5, x5 + _stack[Ninth], startY, ref sink);
    }

    /// <summary>Runs flex1, whose last point moves along the axis the flex travels most.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="sink">The sink.</param>
    private void Flex1<TSink>(ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var startX = _x;
        var startY = _y;
        var x1 = _x + _stack[0];
        var y1 = _y + _stack[1];
        var x2 = x1 + _stack[Third];
        var y2 = y1 + _stack[Fourth];
        var x3 = x2 + _stack[Fifth];
        var y3 = y2 + _stack[Sixth];
        CurveTo(x1, y1, x2, y2, x3, y3, ref sink);
        var x4 = x3 + _stack[Seventh];
        var y4 = y3 + _stack[Eighth];
        var x5 = x4 + _stack[Ninth];
        var y5 = y4 + _stack[Tenth];
        var last = _stack[Eleventh];
        var horizontal = MathF.Abs(x5 - startX) > MathF.Abs(y5 - startY);
        CurveTo(x4, y4, x5, y5, horizontal ? x5 + last : startX, horizontal ? startY : y5 + last, ref sink);
    }

    /// <summary>Closes the open contour, if any.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="sink">The sink.</param>
    private void ClosePath<TSink>(ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        if (!_open)
        {
            return;
        }

        sink.Close();
        _open = false;
    }

    /// <summary>Starts a contour at the current point when none is open.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="sink">The sink.</param>
    private void EnsureOpen<TSink>(ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var wasOpen = _open;
        _open = true;
        if (!wasOpen)
        {
            sink.MoveTo(_x, _y);
        }
    }

    /// <summary>Draws a line to an absolute point.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coordinate.</param>
    /// <param name="sink">The sink.</param>
    private void LineTo<TSink>(float x, float y, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        EnsureOpen(ref sink);
        _x = x;
        _y = y;
        sink.LineTo(x, y);
    }

    /// <summary>Draws a cubic curve through absolute points.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="x1">The first control x.</param>
    /// <param name="y1">The first control y.</param>
    /// <param name="x2">The second control x.</param>
    /// <param name="y2">The second control y.</param>
    /// <param name="x3">The end x.</param>
    /// <param name="y3">The end y.</param>
    /// <param name="sink">The sink.</param>
    private void CurveTo<TSink>(float x1, float y1, float x2, float y2, float x3, float y3, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        EnsureOpen(ref sink);
        _x = x3;
        _y = y3;
        sink.CubicTo(x1, y1, x2, y2, x3, y3);
    }

    /// <summary>Draws a curve from six relative arguments starting at a stack index.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="i">The first argument.</param>
    /// <param name="sink">The sink.</param>
    private void RelativeCurve<TSink>(int i, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var x1 = _x + _stack[i];
        var y1 = _y + _stack[i + 1];
        var x2 = x1 + _stack[i + Third];
        var y2 = y1 + _stack[i + Fourth];
        CurveTo(x1, y1, x2, y2, x2 + _stack[i + Fifth], y2 + _stack[i + Sixth], ref sink);
    }

    /// <summary>Runs rmoveto, hmoveto or vmoveto.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="op">The operator.</param>
    /// <param name="sink">The sink.</param>
    private void Move<TSink>(int op, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        TakeWidth(_count > (op == RMoveTo ? LineArguments : 1));
        var dx = op is RMoveTo or HMoveTo ? _stack[0] : 0;
        var dy = op switch
        {
            RMoveTo => _stack[1],
            HMoveTo => 0,
            _ => _stack[0],
        };

        ClosePath(ref sink);
        _x += dx;
        _y += dy;
        sink.MoveTo(_x, _y);
        _open = true;
        _count = 0;
    }

    /// <summary>Runs rlineto, hlineto or vlineto.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="op">The operator.</param>
    /// <param name="sink">The sink.</param>
    private void Lines<TSink>(int op, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        if (op == RLineTo)
        {
            for (var i = 0; i + 1 < _count; i += LineArguments)
            {
                LineTo(_x + _stack[i], _y + _stack[i + 1], ref sink);
            }
        }
        else
        {
            var horizontal = op == HLineTo;
            for (var i = 0; i < _count; i++)
            {
                if (horizontal)
                {
                    LineTo(_x + _stack[i], _y, ref sink);
                }
                else
                {
                    LineTo(_x, _y + _stack[i], ref sink);
                }

                horizontal = !horizontal;
            }
        }

        _count = 0;
    }

    /// <summary>Runs one of the curve operators.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="op">The operator.</param>
    /// <param name="sink">The sink.</param>
    private void Curves<TSink>(int op, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        switch (op)
        {
            case RRCurveTo:
            {
                for (var i = 0; i + CurveArguments <= _count; i += CurveArguments)
                {
                    RelativeCurve(i, ref sink);
                }

                break;
            }

            case RCurveLine:
            {
                CurveLine(ref sink);
                break;
            }

            case RLineCurve:
            {
                LineCurve(ref sink);
                break;
            }

            case VVCurveTo or HHCurveTo:
            {
                SameDirectionCurves(op == HHCurveTo, ref sink);
                break;
            }

            default:
            {
                AlternatingCurves(op == HVCurveTo, ref sink);
                break;
            }
        }

        _count = 0;
    }

    /// <summary>Runs rcurveline: curves, then one line.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="sink">The sink.</param>
    private void CurveLine<TSink>(ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var i = 0;
        for (; _count - i >= CurveArguments + LineArguments; i += CurveArguments)
        {
            RelativeCurve(i, ref sink);
        }

        if (_count - i >= LineArguments)
        {
            LineTo(_x + _stack[i], _y + _stack[i + 1], ref sink);
        }
    }

    /// <summary>Runs rlinecurve: lines, then one curve.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="sink">The sink.</param>
    private void LineCurve<TSink>(ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var i = 0;
        for (; _count - i >= CurveArguments + LineArguments; i += LineArguments)
        {
            LineTo(_x + _stack[i], _y + _stack[i + 1], ref sink);
        }

        if (_count - i >= CurveArguments)
        {
            RelativeCurve(i, ref sink);
        }
    }

    /// <summary>Runs hhcurveto or vvcurveto, whose curves start and end in the same direction.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="horizontal">Whether the curves are horizontal.</param>
    /// <param name="sink">The sink.</param>
    private void SameDirectionCurves<TSink>(bool horizontal, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var i = _count & 1;
        var across = i == 1 ? _stack[0] : 0;
        for (; i + ShortCurveArguments <= _count; i += ShortCurveArguments)
        {
            float x1;
            float y1;
            if (horizontal)
            {
                x1 = _x + _stack[i];
                y1 = _y + across;
            }
            else
            {
                x1 = _x + across;
                y1 = _y + _stack[i];
            }

            var x2 = x1 + _stack[i + 1];
            var y2 = y1 + _stack[i + Third];
            var end = _stack[i + Fourth];
            CurveTo(x1, y1, x2, y2, horizontal ? x2 + end : x2, horizontal ? y2 : y2 + end, ref sink);
            across = 0;
        }
    }

    /// <summary>Runs hvcurveto or vhcurveto, whose curves alternate between horizontal and vertical tangents.</summary>
    /// <typeparam name="TSink">The sink type.</typeparam>
    /// <param name="horizontal">Whether the first curve starts horizontally.</param>
    /// <param name="sink">The sink.</param>
    private void AlternatingCurves<TSink>(bool horizontal, ref TSink sink)
        where TSink : IGlyphOutlineSink, allows ref struct
    {
        var i = 0;
        while (i + ShortCurveArguments <= _count)
        {
            var last = _count - i == LastCurveArguments;
            var extra = last ? _stack[i + Fifth] : 0;
            var x1 = horizontal ? _x + _stack[i] : _x;
            var y1 = horizontal ? _y : _y + _stack[i];
            var x2 = x1 + _stack[i + 1];
            var y2 = y1 + _stack[i + Third];
            var x3 = horizontal ? x2 + extra : x2 + _stack[i + Fourth];
            var y3 = horizontal ? y2 + _stack[i + Fourth] : y2 + extra;
            CurveTo(x1, y1, x2, y2, x3, y3, ref sink);
            i += last ? LastCurveArguments : ShortCurveArguments;
            horizontal = !horizontal;
        }
    }
}
