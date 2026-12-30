using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace KTYSoft.AdminTools.Views;

public partial class CommandLibraryView : UserControl
{
    private bool _scrollPending;

    public CommandLibraryView()
    {
        InitializeComponent();
        ((INotifyCollectionChanged)OutputList.Items).CollectionChanged += OnOutputChanged;
    }

    /// <summary>Yeni satırda sona kaydırır; art arda gelen satırlar tek kaydırmada birleşir.</summary>
    private void OnOutputChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_scrollPending || e.Action != NotifyCollectionChangedAction.Add)
        {
            return;
        }

        _scrollPending = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            _scrollPending = false;
            if (OutputList.Items.Count > 0)
            {
                OutputList.ScrollIntoView(OutputList.Items[^1]);
            }
        });
    }

    private void OnSelectAllClick(object sender, RoutedEventArgs e)
    {
        OutputList.SelectAll();
        OutputList.Focus();
    }
}
