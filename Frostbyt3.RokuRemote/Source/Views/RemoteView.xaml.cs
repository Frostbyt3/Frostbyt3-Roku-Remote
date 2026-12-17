using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Frostbyt3.RokuRemote.Source.Views;

public partial class RemoteView : UserControl
{
    public RemoteView()
    {
        InitializeComponent();
    }

    private void KeyboardPanel_IsVisibleChanged(
        object sender,
        DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is not true)
            return;

        Dispatcher.BeginInvoke(
            DispatcherPriority.Input,
            () => KeyboardTextBox.Focus()
        );
    }
}
