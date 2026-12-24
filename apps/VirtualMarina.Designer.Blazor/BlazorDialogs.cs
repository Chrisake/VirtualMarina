using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using VirtualMarina.Core.Serialization;
using VirtualMarina.Designer.Resources;

namespace VirtualMarina.Designer.Blazor;

/// <summary>What kind of question the modal is asking.</summary>
public enum ModalKind
{
    /// <summary>Save, Don't save, Cancel.</summary>
    SaveChanges = 0,

    /// <summary>Yes, No.</summary>
    Confirm = 1,

    /// <summary>Text fields, OK, Cancel.</summary>
    Prompt = 2,

    /// <summary>A message and OK.</summary>
    Alert = 3,
}

/// <summary>Which button closed the modal.</summary>
public enum ModalButton
{
    /// <summary>Save, Yes or OK.</summary>
    Accept = 0,

    /// <summary>Don't save, or No.</summary>
    Decline = 1,

    /// <summary>Cancel, Esc, or the modal was dismissed.</summary>
    Cancel = 2,
}

/// <summary>One question on the modal, and the answer it is waiting for.</summary>
public sealed class ModalRequest(ModalKind kind, string title, string message, IReadOnlyList<DesignerPromptField> fields, DesignerMessageKind tone)
{
    private readonly TaskCompletionSource<ModalButton> _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public ModalKind Kind { get; } = kind;

    public string Title { get; } = title;

    public string Message { get; } = message;

    public DesignerMessageKind Tone { get; } = tone;

    /// <summary>What the modal shows instead of a message (the shortcuts, the About box), or null.</summary>
    public RenderFragment? Content { get; init; }

    /// <summary>A class for the modal showing <see cref="Content"/>, or null.</summary>
    public string? CssClass { get; init; }

    public IReadOnlyList<DesignerPromptField> Fields { get; } = fields;

    /// <summary>What the fields hold now; the modal's inputs are bound to it.</summary>
    public IList<string> Values { get; } = fields.Select(field => field.Value).ToList();

    public Task<ModalButton> Answer => _answer.Task;

    public void Resolve(ModalButton button) => _answer.TrySetResult(button);
}

/// <summary>
/// The Blazor designer's way of asking: one modal at a time for questions and messages, and the browser's file pickers
/// for designs — the File System Access API where the browser has it, so Save goes back to the same file, and an
/// ordinary file input and a download where it does not.
/// </summary>
public sealed class BlazorDialogs(IJSRuntime js) : IDesignerDialogs, IDisposable
{
    private readonly SemaphoreSlim _modal = new(1, 1);

    /// <summary>The modal to show, or null.</summary>
    public ModalRequest? Current { get; private set; }

    /// <summary>The modal opened, or closed.</summary>
    public event EventHandler? Changed;

    public async Task<SaveChangesChoice> AskToSaveChangesAsync(string message) =>
        await AskAsync(ModalKind.SaveChanges, Strings.AppName, message, [], DesignerMessageKind.Information) switch
        {
            (ModalButton.Accept, _) => SaveChangesChoice.Save,
            (ModalButton.Decline, _) => SaveChangesChoice.Discard,
            _ => SaveChangesChoice.Cancel,
        };

    public async Task<bool> ConfirmAsync(string title, string message) =>
        (await AskAsync(ModalKind.Confirm, title, message, [], DesignerMessageKind.Information)).Button == ModalButton.Accept;

    public async Task<IReadOnlyList<string>?> PromptAsync(DesignerPrompt prompt)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        var (button, values) = await AskAsync(ModalKind.Prompt, prompt.Title, string.Empty, prompt.Fields, DesignerMessageKind.Information);
        return button == ModalButton.Accept ? values : null;
    }

    public async Task AlertAsync(string title, string message, DesignerMessageKind kind) =>
        await AskAsync(ModalKind.Alert, title, message, [], kind);

    /// <summary>Shows something laid out by a component, such as the shortcuts, and waits until it is dismissed.</summary>
    /// <param name="title">The dialog's title.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="cssClass">The class that sizes the modal for it.</param>
    public async Task ShowContentAsync(string title, RenderFragment content, string cssClass) =>
        await AskAsync(new ModalRequest(ModalKind.Alert, title, string.Empty, [], DesignerMessageKind.Information) { Content = content, CssClass = cssClass });

    public async Task<DesignerOpenedFile?> PickDesignAsync()
    {
        var picked = await js.InvokeAsync<PickedDesignFile?>("vmDesigner.openDesign", Strings.DesignFileType);
        if (picked is null) return null;
        var text = picked.Text;
        return new DesignerOpenedFile(picked.Name, picked.Key, () => MarinaDocument.Parse(text));
    }

    public async Task<DesignerSavedFile?> SaveDesignAsync(DesignerSaveRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        SavedDesignFile? saved;
        try
        {
            saved = await js.InvokeAsync<SavedDesignFile?>(
                "vmDesigner.saveDesign", request.SuggestedName, request.Document.ToJson(), request.Location, Strings.DesignFileType, Strings.FileWriteRefused);
        }
        catch (JSException ex)
        {
            // Permission refused, the disk full, the file locked: the session tells the user and keeps the changes.
            throw new IOException(ex.Message, ex);
        }

        return saved is null ? null : new DesignerSavedFile(saved.Name, saved.Key);
    }

    public IReadOnlyList<RecentDesign> RecentDesigns { get; private set; } = [];

    /// <summary>Reads the recent designs the browser kept from earlier visits.</summary>
    public async Task LoadRecentDesignsAsync() => ShowRecent(await js.InvokeAsync<RecentDesignFile[]>("vmDesigner.recentDesigns"));

    public async Task RememberDesignAsync(string location) =>
        ShowRecent(await js.InvokeAsync<RecentDesignFile[]>("vmDesigner.rememberDesign", location));

    public async Task<DesignerOpenedFile> OpenRecentDesignAsync(RecentDesign recent)
    {
        ArgumentNullException.ThrowIfNull(recent);
        var read = await js.InvokeAsync<ReadDesignFile>("vmDesigner.readRecentDesign", recent.Location, Strings.FileReadRefused, Strings.FileMissing);

        // Permission refused, or the file is gone: the session tells the user when it goes to read it.
        return new DesignerOpenedFile(recent.Name, recent.Location, () => MarinaDocument.Parse(read.Text ?? throw new IOException(read.Error)));
    }

    public void Dispose() => _modal.Dispose();

    private void ShowRecent(RecentDesignFile[] files)
    {
        RecentDesigns = files.Select(file => new RecentDesign(file.Name, file.Key)).ToList();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Shows a question on the modal and waits for its answer. Questions asked meanwhile wait their turn.</summary>
    private Task<(ModalButton Button, IReadOnlyList<string> Values)> AskAsync(
        ModalKind kind, string title, string message, IReadOnlyList<DesignerPromptField> fields, DesignerMessageKind tone) =>
        AskAsync(new ModalRequest(kind, title, message, fields, tone));

    private async Task<(ModalButton Button, IReadOnlyList<string> Values)> AskAsync(ModalRequest request)
    {
        await _modal.WaitAsync();
        try
        {
            Current = request;
            Changed?.Invoke(this, EventArgs.Empty);
            var button = await request.Answer;
            return (button, request.Values.ToList());
        }
        finally
        {
            Current = null;
            Changed?.Invoke(this, EventArgs.Empty);
            _modal.Release();
        }
    }
}

/// <summary>A design the script read: its name, a key to its file handle (or null), and its text.</summary>
public sealed record PickedDesignFile(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("key")] string? Key,
    [property: JsonPropertyName("text")] string Text);

/// <summary>A recent design the script kept: its name, and a key to its file handle.</summary>
public sealed record RecentDesignFile(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("key")] string Key);

/// <summary>What the script read of a recent design: its text, or why there is none.</summary>
public sealed record ReadDesignFile(
    [property: JsonPropertyName("text")] string? Text,
    [property: JsonPropertyName("error")] string? Error);

/// <summary>Where the script wrote a design: its name, and a key to its file handle (null for a download).</summary>
public sealed record SavedDesignFile(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("key")] string? Key);
