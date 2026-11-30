using System.Windows.Controls;
using PandaPad.Services;

namespace PandaPad.Views.Pages;

/// <summary>
/// The Pro area: Sequential macros (several commands in a row) and Scripts (JavaScript for power
/// users). Both come later with PandaPad Pro; for now each tab says what it will hold.
/// </summary>
public partial class MacrosPage : Page
{
    public MacrosPage()
    {
        InitializeComponent();
        ShowTexts();
        // The tab texts are set from code, so refresh them when the language changes.
        Loc.Instance.LanguageChanged += ShowTexts;
        Unloaded += (_, _) => Loc.Instance.LanguageChanged -= ShowTexts;
    }

    private void ShowTexts()
    {
        SequencesContent.Content = new { Title = Loc.Instance["SequencesTitle"], Text = Loc.Instance["SequencesText"] };
        ScriptsContent.Content = new { Title = Loc.Instance["ScriptsTitle"], Text = Loc.Instance["ScriptsText"] };
    }
}
