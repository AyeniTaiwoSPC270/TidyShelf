using Tidyshelf.Core.Model;

namespace Tidyshelf.App.Boxes;

public partial class BoxManager
{
    public void AddPage()
    {
        State.Layout.Pages.Add(new Page { Name = L.F("Page {0}", State.Layout.Pages.Count + 1) });
        GoToPage(State.Layout.Pages.Count - 1);
    }

    public void RenamePage()
    {
        if (Ui.Prompt(L.T("Page name"), Page.Name) is not { Length: > 0 } name) return;
        Page.Name = name;
        Changed();
    }

    public void DeletePage()
    {
        if (State.Layout.Pages.Count == 1) { Ui.Error(L.T("The only page cannot be deleted.")); return; }
        if (!Ui.Confirm(L.F("Delete the page \"{0}\" and its boxes? Your files are not touched.", Page.Name))) return;
        var ids = Page.Boxes.Select(b => b.Id).ToHashSet();
        State.Rules.RemoveAll(r => ids.Contains(r.BoxId));
        State.Layout.DeletePage(Page.Id);
        Changed();
        ShowPage();
    }

    public void GoToPage(int index)
    {
        State.Layout.CurrentPage = index;
        Changed();
        ShowPage();
    }

    public void NextPage()
    {
        State.Layout.NextPage();
        Changed();
        ShowPage();
    }
}
