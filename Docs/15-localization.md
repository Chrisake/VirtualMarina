# Localization

Every piece of text the libraries and the Designer applications display comes from a resource file, one per assembly, so a host can ship the marina view in any language without touching the code. English (the neutral language) and Greek come with it.

## Choosing the language

On a machine set to Greek everything is in Greek, with no code; anywhere else it is in English. The language of a text is the first of these that applies:

1. `MarinaLocalization.Culture`, when the application sets it.
2. `CultureInfo.CurrentCulture` (the regional format), when there is a translation for it.
3. `CultureInfo.CurrentUICulture` (the language of Windows or of the browser), when there is a translation for it.
4. English.

The regional format comes before the UI language because an English Windows with Greek regional settings is common: there `CurrentCulture` is `el-GR` while `CurrentUICulture` is `en-US`, and looking only at the second, as .NET does by itself, would show English beside Greek dates and decimals. The translation is filed under the language (`el`), not the country, so Greek of Cyprus (`el-CY`) gets it too.

`MarinaLocalization` chooses the language for the whole application in one line, including threads started later. This is also how an application stays in English on a Greek machine:

```csharp
using System.Globalization;
using VirtualMarina.Core.Api;

MarinaLocalization.Culture = new CultureInfo("en"); // before the first window is shown
```

| Member | What it does |
|---|---|
| `MarinaLocalization.Culture` | The culture text is looked up in. Null (the default) follows the current culture, as above |
| `MarinaLocalization.AvailableCultures()` | The neutral language plus every culture a translation was found for — ready for a language picker |

A culture without a translation falls back to the neutral English text, and a single missing entry falls back on its own, so a partial translation is safe: nothing ever comes out blank.

`MarinaLocalization.Culture` is one setting for the whole process (it also sets `CultureInfo.DefaultThreadCurrentUICulture`), which suits a desktop application. A Blazor Server application serving users in different languages should leave it null and set `CultureInfo.CurrentCulture` and `CurrentUICulture` per request or circuit, as ASP.NET Core's request localization does.

**Blazor WebAssembly.** Both cultures start as the browser's language, so the view and the Blazor Designer follow it with no code. To choose another, set `MarinaLocalization.Culture` in `Program.cs` before `RunAsync`: the runtime loads the satellite assemblies for the culture that is current when the app starts, so changing it later takes a reload of the page. A browser does not reveal the regional format of Windows, so on an English Windows with Greek regional settings a page is in English unless Greek comes first in the browser's languages. The Blazor Designer also takes the language from its address (`?culture=el`), which is how its [desktop launcher](14-designer-app.md#the-desktop-launcher) gives it the computer's.

## Where the text lives

Each file below has its Greek translation beside it, as `Strings.el.resx`.

| Assembly | Resource file | What it holds |
|---|---|---|
| `VirtualMarina.Core` | `src/VirtualMarina.Core/Resources/Strings.resx` | Status, boat, pier, separator and scenery names, the default tooltip, the camera preset names and descriptions, the designer tool hints and the measurements written in the designer's preview, the undo step descriptions, the names new elements get in the designer, and the messages of the exceptions and validation results the API raises (layout, multi-berths, marina files) |
| `VirtualMarina.Rendering.OpenGL` | `src/VirtualMarina.Rendering.OpenGL/Resources/Strings.resx` | The messages shown when the graphics driver refuses a shader |
| `VirtualMarina.WinForms` | `src/VirtualMarina.WinForms/Resources/Strings.resx` | `MarinaDesignerPanel`, the selection popup, the image file dialog filter, and the placeholder the view shows when OpenGL cannot start or in the Visual Studio designer |
| `VirtualMarina.Blazor` | `src/VirtualMarina.Blazor/Resources/Strings.resx` | `<MarinaDesignerPanel>`, the view's accessible name (its `aria-label`, unless the host passes `AriaLabel`), and the message shown over the view when drawing keeps failing |
| `VirtualMarina.Designer.Common` | `apps/VirtualMarina.Designer.Common/Resources/Strings.resx` | Both Designer applications, WinForms and Blazor: menus, toolbar, inspector, Look and Cameras panels, dialogs, log, the Shortcuts help, the window title, and the console messages of the desktop launcher |
| The samples | `Resources/Strings.resx` in `samples/VirtualMarina.SampleData`, `VirtualMarina.TestHost.WinForms` and `VirtualMarina.TestHost.Blazor` | The test hosts' windows, and the actions, tooltips and pier names of the sample marina |

`VirtualMarina.WinFormsFramework` (.NET Framework 4.8) compiles the core, OpenGL and WinForms files into its own assembly, so its Greek is one file: `el/VirtualMarina.WinFormsFramework.resources.dll`. Deploy the `el` folder with the application; without it the text is English.

The two Designer applications have no resource file of their own: everything they display is in `VirtualMarina.Designer.Common`, so one translation covers both.

The names of the settings themselves are in the core library, reached through `DisplayNames`, so the WinForms panel, the Blazor panel and the Designer application all offer the same words:

```csharp
using VirtualMarina.Core.Api;

comboBox.Items.Add(DividerType.SinglePile.GetDisplayName()); // "Single pile"
comboBox.Items.Add(PierSides.Left.GetDisplayName());                  // "Boats on the left only"
label.Text = berth.Status.GetDisplayName();                           // "Temporarily Free"
```

`GetDisplayName()` is an extension method for `BerthStatus`, `BerthLabelMode`, `PierLabelMode`, `QuayLabelMode`, `PierServices`, `PierSides`, `LandKind`, `HinterlandScenery`, `DividerType`, `MooringStyle` and `DesignTool`. Boat and pier types have static ones: `BoatTypeCatalog.GetDisplayName(type)` and `Pier.GetDisplayName(type)`.

## Adding a language

1. Copy `Strings.resx` next to itself as `Strings.<culture>.resx` — for example `Resources/Strings.it.resx` for Italian or `Strings.it-CH.resx` for one country only. Do this in every assembly whose text you want translated; they are independent.
2. Translate the `<value>` elements. **Leave the `name` attributes untouched** — they are the keys the code asks for.
3. Keep the placeholders (`{0}`, `{1:0.0}`) and their meaning; each entry's `<comment>` says what they stand for. They may be reordered when the target language needs it.
   - **Plurals.** A text that depends on a count comes in two entries, `<name>_One` and `<name>_Other` (for example `UndoAddBerths_One`, "Add {0} berth", and `UndoAddBerths_Other`, "Add {0} berths"). Translate both. The singular is used for 1, and for 0 as well in French and Portuguese; a language with more forms (Polish, Russian, Arabic) gets its nearest two until more keys are added.
   - **The designer's preview text** (the `Overlay…` entries, such as `{0} M` and `LAND THIS SIDE`) is drawn in the built-in stroke font, which has only `A`–`Z`, the Greek capitals, `0`–`9` and `- _ + . , : / ( ) # ?`. Lowercase is drawn as capitals and Greek accents are dropped, but any other character shows as `?`, so these few entries have to stay within that set.
4. Build. The SDK compiles each file into a satellite assembly under `<culture>/VirtualMarina.*.resources.dll` next to the application, and `AvailableCultures()` picks it up.

Nothing else is needed: no code generation step, no project file edit, and entries that are not translated fall back to English. (`VirtualMarina.WinFormsFramework` is the exception: list the new files in its project file, as the Greek ones are.)

`TranslationTests` in `tests/VirtualMarina.Core.Tests` checks the Greek files against the English ones: no key missing or left over, the same placeholders, nothing blank or left in English by accident. A text added in English alone fails the build's tests, not the user.

### Greek terms

Use the same word for the same thing everywhere:

| English | Greek | | English | Greek |
|---|---|---|---|---|
| berth | θέση | | free / occupied | ελεύθερη / κατειλημμένη |
| multi-berth | πολλαπλή θέση | | reserved / temporarily free | κρατημένη / προσωρινά ελεύθερη |
| pier | προβλήτα | | check in / check out | άφιξη / αναχώρηση |
| quay | κρηπίδωμα | | haul out / launch | ανέλκυση / καθέλκυση |
| mole / breakwater | μώλος / κυματοθραύστης | | storage ashore | φύλαξη στην ξηρά |
| divider | διαχωριστικό | | land area / mainland | χερσαία περιοχή / ενδοχώρα |
| finger pier | βραχίονας πρόσδεσης | | draft / bow | βύθισμα / πλώρη |
| mooring pile | πάσσαλος πρόσδεσης | | alongside | πλαγιοδέτηση |
| pedestal | πίλαρ | | id | κωδικός |

### What not to translate

- Ids (`A-L01`, `Pier A`) and names already given to piers, berths and boats — they are data, and the file format stores them as written.
- The application name `VirtualMarina Designer`, unless the product is renamed too.
- The keyboard shortcuts. They are in the command table (`DesignerCommands`), not in the resources, and are the same in every language; the menus and the Shortcuts help show them from there.
- The `[Description]` and `[Category]` texts in the Visual Studio property grid, the messages that only a programmer's mistake can raise, and the event names and values in the test hosts' event log. They are for developers and stay in English.
- The file extension and the JSON keys of a `.marina.json` design; those are the same in every language ([marina files](13-marina-file-format.md)).

## Numbers and dates

Sizes, coordinates and times are formatted with `CultureInfo.CurrentCulture` (the *formatting* culture), so a machine set to Greek shows `12,5 m`. `MarinaLocalization.Culture` changes the words only. Set both when you choose the language yourself and want them to agree:

```csharp
var culture = new CultureInfo("el-GR");
MarinaLocalization.Culture = culture;                      // the words
CultureInfo.DefaultThreadCurrentCulture = culture;         // the numbers and dates
```

The `.marina.json` format is unaffected: it always writes invariant numbers, so a design drawn on one machine reads the same on any other.
