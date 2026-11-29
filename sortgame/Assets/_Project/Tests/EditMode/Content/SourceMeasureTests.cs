using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Hourglass.Tests.Content
{
    /// <summary>Pins the size gate's scanner on the constructs it could misread (02-CODE_RULES §2a, D25).</summary>
    public sealed class SourceMeasureTests
    {
        private const string Declarations = @"class A
{
    private int[] _x = new int[] { 1 };

    [Attr(""{"")]
    public A(int a) : base(a)
    {
        if (a > 0)
        {
            F(""}"");
        }
    }

    public int P { get { return 1; } }

    private (int, int) Pair<T>(T t) where T : class
    {
    }
}
";

        private const string Interpolation = @"class C
{
    void F()
    {
        var s = $""{Label(""it's"")}"";
        var t = $""{string.Join(""}"", xs)}"";
        var u = $""{{literal}} {x}"";
    }

    void G()
    {
    }
}
";

        private const string Literals = @"class D
{
#if UNITY_EDITOR
    [MenuItem(""a"", priority = 1)]
#endif
    static void H()
    {
        var a = @""x""""{"";
        var b = '{';
        /* { */
    }
}
";

        private const string Members = @"class E : B
{
    public E(int a) : base(new X { Y = 1 })
    {
        a++;
    }

    T Make<T>() where T : new()
    {
        return new T();
    }

    public static E operator +(E a, E b)
    {
        return a;
    }

    public Sprite S => Get(""s"", () =>
    {
        return null;
    });

    private readonly Func<int> _f = () =>
    {
        return 1;
    };
}
";

        private const string DefaultValues = @"class G
{
    void F(int a = 1) => Run(() =>
    {
    });
}
";

        [Test]
        public void Methods_CountsBodiesAndAccessors_SkipsStatementsAndInitializers()
        {
            Assert.That(Describe(Declarations), Is.EqualTo("A:6 get:1 Pair:2"));
            Assert.That(SourceMeasure.LineCount(Declarations), Is.EqualTo(19));
        }

        [Test]
        public void Methods_InterpolationHolesWithNestedLiterals_StayInsideTheString()
        {
            Assert.That(Describe(Interpolation), Is.EqualTo("F:5 G:2"));
        }

        [Test]
        public void Methods_VerbatimStringsCharsCommentsAndDirectives_AreBlanked()
        {
            Assert.That(Describe(Literals), Is.EqualTo("H:5"));
        }

        [Test]
        public void Methods_ConstraintsOperatorsLambdaMembersAndBaseInitializers_AreMeasured()
        {
            Assert.That(Describe(Members), Is.EqualTo("E:3 Make:3 operator+:3 S:3 _f:3"));
        }

        [Test]
        public void Methods_LambdaMemberWithDefaultParameter_IsNamedAfterTheMember()
        {
            Assert.That(Describe(DefaultValues), Is.EqualTo("F:2"));
        }

        [Test]
        public void Methods_UnbalancedBraces_Throw()
        {
            Assert.Throws<FormatException>(() => SourceMeasure.Methods("class Z\n{\n    void F()\n    {\n"));
        }

        private static string Describe(string source)
        {
            List<MethodBody> bodies = SourceMeasure.Methods(source);
            return string.Join(" ", bodies.ConvertAll(b => b.Name + ":" + b.Length));
        }
    }
}
