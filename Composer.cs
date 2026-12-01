using System;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

internal sealed class Composer : Window
{
    private const string Instructions = "Ctrl+Enter adds a line  •  Enter submits to AdiIRC";
    private readonly TextBox draft;
    private readonly TextBlock status;
    private bool submitOnRelease;

    private Composer()
    {
        Title = "AdiIRC Composer";
        using (var iconStream = typeof(Composer).Assembly.GetManifestResourceStream("AdiIRC.ico"))
            Icon = BitmapFrame.Create(iconStream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Width = 525;
        Height = 255;
        MinWidth = 365;
        MinHeight = 190;

        var layout = new Grid { Margin = new Thickness(12) };
        layout.RowDefinitions.Add(new RowDefinition());
        layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var language = CultureInfo.CurrentCulture.IetfLanguageTag;
        draft = new TextBox {
            AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Padding = new Thickness(6), FontSize = 14,
            Language = XmlLanguage.GetLanguage(language.Length == 0 ? "en-US" : language)
        };
        SpellCheck.SetIsEnabled(draft, true);
        AutomationProperties.SetName(draft, "Message");
        status = new TextBlock {
            Margin = new Thickness(0, 9, 0, 0), TextWrapping = TextWrapping.Wrap,
            Text = Instructions
        };
        Grid.SetRow(status, 1);
        layout.Children.Add(draft);
        layout.Children.Add(status);
        Content = layout;

        Loaded += delegate { draft.Focus(); };
        draft.PreviewKeyDown += OnDraftKeyDown;
        draft.PreviewKeyUp += OnDraftKeyUp;
        draft.LostKeyboardFocus += delegate { submitOnRelease = false; };
        draft.TextChanged += delegate { status.Text = Instructions; };
    }

    private void OnDraftKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        e.Handled = true;
        if (!e.IsRepeat)
            PressEnter(Keyboard.Modifiers);
    }

    private void PressEnter(ModifierKeys modifiers)
    {
        if (modifiers == ModifierKeys.Control)
        {
            int caret = draft.SelectionStart;
            draft.SelectedText = Environment.NewLine;
            draft.Select(caret + Environment.NewLine.Length, 0);
        }
        else if (modifiers == ModifierKeys.None)
            submitOnRelease = true;
    }

    private void OnDraftKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || !submitOnRelease)
            return;

        e.Handled = true;
        submitOnRelease = false;
        if (string.IsNullOrWhiteSpace(draft.Text))
            return;

        string error = AdiIrc.Submit(draft.Text);
        if (error == null)
        {
            draft.Clear();
            status.Text = "Submitted in AdiIRC.";
        }
        else
        {
            status.Text = error;
            Activate();
            draft.Focus();
        }
    }

    [STAThread]
    private static void Main()
    {
        // Keep the named mutex alive for the lifetime of the window.
        bool firstInstance;
        using (var instance = new Mutex(false, @"Local\AdiIRCComposer-899C67F0-E69E-4CFA-85F7-F8DF37C46CC4", out firstInstance))
        {
            if (firstInstance)
                new Application().Run(new Composer());
        }
    }
}
