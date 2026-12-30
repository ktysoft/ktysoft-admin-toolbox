using System.Windows.Controls;

namespace KTYSoft.AdminTools.Views;

public partial class RepairCenterView : UserControl
{
    public RepairCenterView()
    {
        InitializeComponent();
    }

    private void OnOutputChanged(object sender, TextChangedEventArgs e) => ((TextBox)sender).ScrollToEnd();
}
