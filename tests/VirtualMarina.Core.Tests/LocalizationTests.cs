using System.Globalization;
using System.Reflection;
using VirtualMarina.Core.Api;
using VirtualMarina.Core.Design;
using VirtualMarina.Core.Domain;
using VirtualMarina.Core.Resources;
using VirtualMarina.Core.Serialization;
using VirtualMarina.SampleData;
using VirtualMarina.Tests;

namespace VirtualMarina.Core.Tests;

/// <summary>Displayed text comes from Strings.resx, and an untranslated culture falls back to it instead of breaking.</summary>
/// <remarks>
/// Switching <see cref="MarinaLocalization.Culture"/> changes the UI culture of the whole process, so the class runs
/// in <see cref="ProcessWideState"/>, alone, instead of beside tests that expect English.
/// </remarks>
[Collection(ProcessWideState.Name)]
public class LocalizationTests
{
    [Fact]
    public void DisplayedText_ComesFromTheResourceFile()
    {
        Assert.Equal("Temporarily Free", BerthStatus.TemporarilyFree.GetDisplayName());
        Assert.Equal("Motor Yacht", BoatTypeCatalog.GetDisplayName(BoatType.MotorYacht));
        Assert.Equal("Floating (wooden)", Pier.GetDisplayName(PierType.FloatingWooden));
        Assert.Equal("Non-occupied", BerthLabelMode.NonOccupied.GetDisplayName());
        Assert.Equal("Land berths", DesignTool.AddLandBerths.GetDisplayName());
        Assert.Equal("Dividers", DesignTool.PlaceDividers.GetDisplayName());
        Assert.Equal("Power and water", PierServices.PowerAndWater.GetDisplayName());
        Assert.Equal("Boats on the left only", PierSides.Left.GetDisplayName());
        Assert.Equal("Lawn or park", LandKind.Grass.GetDisplayName());
    }

    [Fact]
    public void EveryKeyTheCodeAsksFor_IsInTheResourceFile()
    {
        // Strings.Get returns the name itself when a resource is missing, so a property equal to its own name is a hole.
        var properties = typeof(Strings)
            .GetProperties(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Where(p => p.PropertyType == typeof(string))
            .ToArray();

        Assert.True(properties.Length > 50, $"expected the whole string table, found {properties.Length} entries");
        Assert.All(properties, property =>
        {
            var value = (string)property.GetValue(null)!;
            Assert.False(string.IsNullOrWhiteSpace(value), $"{property.Name} is empty");
            Assert.True(value != property.Name, $"{property.Name} has no entry in Strings.resx");
        });
    }

    [Fact]
    public void AnUntranslatedCulture_FallsBackToTheNeutralText()
    {
        var previous = MarinaLocalization.Culture;
        var previousDefault = CultureInfo.DefaultThreadCurrentUICulture;
        var previousCurrent = CultureInfo.CurrentUICulture;
        try
        {
            MarinaLocalization.Culture = new CultureInfo("fr-FR");
            Assert.Equal("Occupied", BerthStatus.Occupied.GetDisplayName());
            Assert.Equal(new CultureInfo("fr-FR"), MarinaLocalization.Culture);
            Assert.Equal(new CultureInfo("fr-FR"), CultureInfo.DefaultThreadCurrentUICulture);
        }
        finally
        {
            // The setter changes three things; put all three back, not only the one it was handed.
            MarinaLocalization.Culture = previous;
            CultureInfo.DefaultThreadCurrentUICulture = previousDefault;
            CultureInfo.CurrentUICulture = previousCurrent;
        }
    }

    [Fact]
    public void AvailableCultures_StartsWithTheNeutralLanguage()
    {
        var cultures = MarinaLocalization.AvailableCultures();
        Assert.Equal(CultureInfo.InvariantCulture, cultures[0]);
    }

    [Fact]
    public void ToolHintsAndUndoSteps_AreRealSentences()
    {
        var marina = new MarinaVisualizer();
        var designer = marina.Designer;
        designer.IsActive = true;

        designer.Tool = DesignTool.AddBerths;
        Assert.Equal("Click beside a pier where the first berth goes.", designer.ToolHint);

        marina.AddPier(new Pier("A", "Pier A", System.Numerics.Vector2.Zero, 0f, 40f));
        designer.CreateBerths("A", PierSide.Left, 2f, 2f);
        Assert.Equal("Add berth A-L01", designer.UndoDescription);
    }

    [Fact]
    public void AComputerSetUpForGreece_GetsGreek_EvenWithAnEnglishWindows()
    {
        Assert.Equal("en-US", CultureInfo.CurrentUICulture.Name);
        Assert.Equal("Κατειλημμένη", TestCulture.InGreece(() => BerthStatus.Occupied.GetDisplayName()));
        Assert.Equal("Occupied", BerthStatus.Occupied.GetDisplayName());
    }

    [Fact]
    public void ACurrentCultureWithNoTranslation_LeavesTheChoiceToTheUiCulture()
    {
        var current = CultureInfo.CurrentCulture;
        var ui = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal("Occupied", BerthStatus.Occupied.GetDisplayName());

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("el-CY");
            Assert.Equal("Κατειλημμένη", BerthStatus.Occupied.GetDisplayName());
        }
        finally
        {
            CultureInfo.CurrentCulture = current;
            CultureInfo.CurrentUICulture = ui;
        }
    }

    [Fact]
    public void AnApplicationThatAsksForEnglish_GetsIt_OnAComputerSetUpForGreece()
    {
        var previousDefault = CultureInfo.DefaultThreadCurrentUICulture;
        var previousCurrent = CultureInfo.CurrentUICulture;
        try
        {
            MarinaLocalization.Culture = new CultureInfo("en");
            Assert.Equal("Occupied", TestCulture.InGreece(() => BerthStatus.Occupied.GetDisplayName()));

            // In the other assemblies too, which have resources of their own.
            Assert.Equal("Boatyard", TestCulture.InGreece(() => MockMarinaFactory.CreateSampleMarina().LandAreas.Single(land => land.Id == MockMarinaFactory.BoatyardId).Name));
        }
        finally
        {
            MarinaLocalization.Culture = null;
            CultureInfo.DefaultThreadCurrentUICulture = previousDefault;
            CultureInfo.CurrentUICulture = previousCurrent;
        }
    }

    [Fact]
    public void AvailableCultures_HasGreek() =>
        Assert.Contains(CultureInfo.GetCultureInfo("el"), MarinaLocalization.AvailableCultures());

    [Fact]
    public void Greek_ReachesPluralsNamesMessagesAndTheSample()
    {
        Assert.Equal("Προσθήκη 1 θέσης", TestCulture.InGreece(() => Strings.Plural("UndoAddBerths", 1, 1)));
        Assert.Equal("Προσθήκη 3 θέσεων", TestCulture.InGreece(() => Strings.Plural("UndoAddBerths", 3, 3)));
        Assert.Equal("Προβλήτα {pier}", TestCulture.InGreece(() => new MarinaVisualizer().Designer.PierNamePattern));
        Assert.Equal("Η θέση «X» δεν υπάρχει.", TestCulture.InGreece(() => Assert.Throws<KeyNotFoundException>(() => new MarinaVisualizer().ReleaseBerth("X")).Message));
        Assert.Equal("Καρνάγιο", TestCulture.InGreece(() => MockMarinaFactory.CreateSampleMarina().LandAreas.Single(land => land.Id == MockMarinaFactory.BoatyardId).Name));
    }

    [Fact]
    public void FileDialogFilter_IsTranslated_AndItsPatternsAreNot()
    {
        Assert.Equal(MarinaDocument.FileDialogFilter, MarinaDocument.LocalizedFileDialogFilter);

        var greek = TestCulture.InGreece(() => MarinaDocument.LocalizedFileDialogFilter).Split('|');
        Assert.StartsWith("Σχέδιο μαρίνας", greek[0], StringComparison.Ordinal);
        Assert.Equal(["*.marina.json", "*.json", "*.*"], new[] { greek[1], greek[3], greek[5] });
    }

    [Fact]
    public void AGreekSampleMarina_IsAsSoundAsTheEnglishOne()
    {
        var english = MockMarinaFactory.CreateSampleMarina();
        var greek = TestCulture.InGreece(() => MockMarinaFactory.CreateSampleMarina());

        Assert.Equal(english.Berths.Select(berth => berth.Id), greek.Berths.Select(berth => berth.Id));
        Assert.Equal(english.Piers.Select(pier => pier.Id), greek.Piers.Select(pier => pier.Id));
        Assert.Empty(greek.Validate());
    }
}
