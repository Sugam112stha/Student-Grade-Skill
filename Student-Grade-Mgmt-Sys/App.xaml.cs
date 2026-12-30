namespace Student_Grade_Mgmt_Sys;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new MainPage()) { Title = "Student-Grade-Mgmt-Sys" };
    }
}