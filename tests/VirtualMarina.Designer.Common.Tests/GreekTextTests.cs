using VirtualMarina.Designer.Resources;
using VirtualMarina.Tests;

namespace VirtualMarina.Designer.Common.Tests;

/// <summary>This assembly carries its own Greek text, and finds it on a computer set up for Greece.</summary>
public class GreekTextTests
{
    [Fact]
    public void AComputerSetUpForGreece_GetsGreek()
    {
        Assert.Equal("Open a marina design", Strings.OpenDesignTitle);
        Assert.Equal("Άνοιγμα σχεδίου μαρίνας", TestCulture.InGreece(() => Strings.OpenDesignTitle));
        Assert.Contains(Strings.AvailableCultures(), culture => culture.Name == "el");
    }

    [Fact]
    public void TheCultureTheLauncherHandsToThePage_IsTheOneTextIsIn()
    {
        Assert.Equal("en-US", Strings.DisplayCulture.Name);
        Assert.Equal("el-GR", TestCulture.InGreece(() => Strings.DisplayCulture.Name));
    }

    [Fact]
    public void CompassLetters_FollowTheLanguage_AndTheirHeadingsDoNot()
    {
        Assert.Equal("NESW", string.Concat(DesignerChoices.CompassHeadings.Select(choice => choice.Text)));

        var greek = TestCulture.InGreece(() => DesignerChoices.CompassHeadings);
        Assert.Equal("ΒΑΝΔ", string.Concat(greek.Select(choice => choice.Text)));
        Assert.Equal(DesignerChoices.CompassHeadings.Select(choice => choice.Heading), greek.Select(choice => choice.Heading));
    }
}
