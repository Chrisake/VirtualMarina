using VirtualMarina.WinForms.Resources;
using VirtualMarina.Tests;

namespace VirtualMarina.WinForms.Tests;

/// <summary>This assembly carries its own Greek text, and finds it on a computer set up for Greece.</summary>
public class GreekTextTests
{
    [Fact]
    public void AComputerSetUpForGreece_GetsGreek()
    {
        Assert.Equal("Undo (Ctrl+Z)", Strings.Undo);
        Assert.Equal("Αναίρεση (Ctrl+Z)", TestCulture.InGreece(() => Strings.Undo));
        Assert.Contains(Strings.AvailableCultures(), culture => culture.Name == "el");
    }
}
