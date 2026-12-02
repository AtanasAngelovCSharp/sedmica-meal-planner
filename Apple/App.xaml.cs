namespace MealApp.Maui;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	// .NET 10 / scene lifecycle: the window is created here instead of
	// setting MainPage in the constructor (the Maui/ copy still does that).
	protected override Window CreateWindow(IActivationState? activationState)
		=> new Window(new MainPage());
}
