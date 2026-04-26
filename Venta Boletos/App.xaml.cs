using Venta_Boletos.Views;

namespace Venta_Boletos
{
    public partial class App : Application
    {
        public App(MainTabbedPage mainPage)
        {
            InitializeComponent();

            MainPage = new NavigationPage(mainPage);
        }
    }
}
