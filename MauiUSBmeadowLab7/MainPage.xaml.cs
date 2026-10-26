using FTD2XX_NET;


namespace MauiUSBmeadowLab7
{
    public partial class MainPage : ContentPage
    {
        int count = 0;

        public MainPage()
        {
            InitializeComponent();
        }

        private void btnOpenClose_Clicked(object sender, EventArgs e)
        {
            RefreshDeviceList();
        }

        private void RefreshDeviceList()
        {
            
        }

        private void btnClear_Clicked(object sender, EventArgs e)
        {

        }
    }

}
