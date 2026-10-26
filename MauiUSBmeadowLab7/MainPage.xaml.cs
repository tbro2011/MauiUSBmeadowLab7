using FTD2XX_NET;
using System.Diagnostics;


namespace MauiUSBmeadowLab7
{
    public partial class MainPage : ContentPage
    {
        //https://ftdichip.com/software-examples/code-examples/csharp-examples/]
        //example 3: loopback for windows

        UInt32 ftdiDeviceCount = 0;
        FTDI.FT_STATUS ftStatus = FTDI.FT_STATUS.FT_OK;

        // Create new instance of the FTDI device class
        FTDI myFtdiDevice = new FTDI();

        // Allocate storage for device info list
        FTDI.FT_DEVICE_INFO_NODE[] ftdiDeviceList = new FTDI.FT_DEVICE_INFO_NODE[64];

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
            // Determine the number of FTDI devices connected to the machine
            ftStatus = myFtdiDevice.GetNumberOfDevices(ref ftdiDeviceCount);
            // Check status
            if (ftStatus == FTDI.FT_STATUS.FT_OK)
            {
                Trace.WriteLine("Number of FTDI devices: " + ftdiDeviceCount.ToString());
                Trace.WriteLine("");
            }
            else
            {
                // Wait for a key press
                Trace.WriteLine("Failed to get number of devices (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // If no devices available, return
            if (ftdiDeviceCount == 0)
            {
                // Wait for a key press
                Trace.WriteLine("Failed to get number of devices (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // Populate our device list
            ftStatus = myFtdiDevice.GetDeviceList(ftdiDeviceList);

            if (ftStatus == FTDI.FT_STATUS.FT_OK)
            {
                for (UInt32 i = 0; i < ftdiDeviceCount; i++)
                {
                    Trace.WriteLine("Device Index: " + i.ToString());
                    Trace.WriteLine("Flags: " + String.Format("{0:x}", ftdiDeviceList[i].Flags));
                    Trace.WriteLine("Type: " + ftdiDeviceList[i].Type.ToString());
                    Trace.WriteLine("ID: " + String.Format("{0:x}", ftdiDeviceList[i].ID));
                    Trace.WriteLine("Location ID: " + String.Format("{0:x}", ftdiDeviceList[i].LocId));
                    Trace.WriteLine("Serial Number: " + ftdiDeviceList[i].SerialNumber.ToString());
                    Trace.WriteLine("Description: " + ftdiDeviceList[i].Description.ToString());
                    Trace.WriteLine("");
                }
            }

        }

        private void btnClear_Clicked(object sender, EventArgs e)
        {

        }
    }

}
