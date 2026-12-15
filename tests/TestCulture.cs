using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace VirtualMarina.Tests;

/// <summary>
/// Runs every test in English, wherever the machine is: the tests assert English text and numbers, and a computer set up
/// for Greece would otherwise give them Greek ones. The tests about Greek switch to it themselves.
/// </summary>
/// <remarks>Compiled into each test project by tests/Directory.Build.props.</remarks>
internal static class TestCulture
{
    /// <summary>Sets the culture of the thread that loads the tests, and of every thread started afterwards.</summary>
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255:The 'ModuleInitializer' attribute should not be used in libraries", Justification = "A test project is loaded by its runner and by nothing else.")]
    internal static void UseEnglish()
    {
        var english = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentCulture = english;
        CultureInfo.DefaultThreadCurrentUICulture = english;
        CultureInfo.CurrentCulture = english;
        CultureInfo.CurrentUICulture = english;
    }

    /// <summary>
    /// Runs something as on an English Windows set up for Greece: el-GR for the current culture, en-US for the UI.
    /// Only the calling thread is switched, so the tests running beside this one are not.
    /// </summary>
    internal static T InGreece<T>(Func<T> read)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("el-GR");
            return read();
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }
}
