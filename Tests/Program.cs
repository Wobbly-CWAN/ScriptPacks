using System;
using System.Linq;
using System.Reflection;
using WobblyScript.Core;

namespace ScriptPacks.Tests
{
    /// <summary>All cases, or those whose names are given.</summary>
    internal static partial class Program
    {
        private static int Main(string[] args)
        {
            MoonSharpSetup.Init(_ => { });
            var cases = typeof(Program).GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
                .Where(m => m.GetCustomAttribute<CaseAttribute>() != null)
                .Where(m => args.Length == 0 || args.Contains(m.Name))
                .OrderBy(m => m.Name, StringComparer.Ordinal).ToList();
            int failed = 0;
            foreach (var c in cases)
            {
                try
                {
                    c.Invoke(null, null);
                    Console.WriteLine("PASS " + c.Name);
                }
                catch (TargetInvocationException e)
                {
                    failed++;
                    Console.WriteLine("FAIL " + c.Name + ": " + e.InnerException.Message);
                }
            }
            Console.WriteLine("RESULT pass=" + (cases.Count - failed) + " fail=" + failed);
            return failed == 0 && cases.Count > 0 ? 0 : 1;
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    internal sealed class CaseAttribute : Attribute
    {
    }

    internal static class Expect
    {
        public static void That(bool ok, string what) => WobblyScript.GateTests.Check.That(ok, what);
        public static void Equal<T>(T expected, T actual, string what) => WobblyScript.GateTests.Check.Equal(expected, actual, what);
    }
}
