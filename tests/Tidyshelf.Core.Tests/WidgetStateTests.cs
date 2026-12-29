using Tidyshelf.Core.Model;
using Tidyshelf.Core.Storage;

namespace Tidyshelf.Core.Tests;

public sealed class WidgetStateTests : IDisposable
{
    private readonly TempFolder _temp = new();

    public void Dispose() => _temp.Dispose();

    private AppState Restart(AppState state)
    {
        new Store(_temp.Path).Save(state);
        return new Store(_temp.Path).Load().State;
    }

    [Fact]
    public void Widget_settings_survive_save_and_load()
    {
        var state = AppState.CreateDefault();
        state.Widgets["clock"] = new WidgetState { Enabled = true, BoundsByResolution = { ["k"] = new Rect(1, 2, 3, 4) } };
        var loaded = Restart(state);
        Assert.True(loaded.Widgets["clock"].Enabled);
        Assert.Equal(new Rect(1, 2, 3, 4), loaded.Widgets["clock"].BoundsByResolution["k"]);
    }

    [Fact]
    public void Note_text_survives_restart()
    {
        var state = AppState.CreateDefault();
        state.Notes.Add(new StickyNote { Text = "line one\nline two" });
        Assert.Equal("line one\nline two", Assert.Single(Restart(state).Notes).Text);
    }
}
