// ECET 230 Lab 7
// Tori B
// This code:
// - Uses a DLP-USB232M to communicate between the Meadow and laptop.
// - The Meadow sends data in packets to the laptop where it is recieved
//   and processed by the C# MAUI application.
// - Also, checksum is used to check for errors in the recieved data.
//---------------------------------------------------------------------------

using FTD2XX_NET;
using System.Diagnostics;
using System.Text;


namespace MauiUSBmeadowLab7
{
    public partial class MainPage : ContentPage
    {
        UInt32 ftdiDeviceCount = 0;
        FTDI.FT_STATUS ftStatus = FTDI.FT_STATUS.FT_OK;

        FTDI myFtdiDevice = new FTDI(); // create FTDI object

        // saves space for device list
        FTDI.FT_DEVICE_INFO_NODE[] ftdiDeviceList = new FTDI.FT_DEVICE_INFO_NODE[64];
        private uint packetSize = 39;   // the expected size of the recieved RX packet (bytes)
        private uint numBytesWritten;   // TX byte count

        private bool bPortOpen = false; // flag for Port status (open/closed)
        private bool sendDataOK = true; // flag for TX data status (ready/not ready)
        private string newPacket;       // lastest RX packet
        private int newPacketNumber;    // lastest RX packet number
        public MainPage()
        {
            InitializeComponent();      // init UI
        }

        private void btnOpenClose_Clicked(object sender, EventArgs e)
        {
            if (!bPortOpen)             // open Port
            {
                RefreshDeviceList();    // refresh device list 
                sendDataOK = false;     // reset TX flag
                SetupFTDIdeviceByAutoSerialNumber(); // auto-select first FTDI devie
                _ = MonitorUSBData();   // start USB monitoring 
                btnOpenClose.Text = "Close"; // changing the btn text
                bPortOpen = true;       // marks the Port open
            }
            else                        // close Port
                CloseFTDIdevice(); 
                btnOpenClose.Text = "Open";
                bPortOpen = false;
            }




        private async Task MonitorUSBData()     // monitor incoming USB data
        {
            while(myFtdiDevice.IsOpen)          // monitor while port is open
            {
                // Check RX buffer
                // Wait for a complete packet.
                UInt32 numBytesAvailable = 0;   // available RX bytes
                do //poll RX buffer
                {
                    ftStatus = myFtdiDevice.GetRxBytesAvailable(ref numBytesAvailable); // get RX byte count
                    if (ftStatus != FTDI.FT_STATUS.FT_OK) // check RX status
                    {
                        // Wait for a key press
                        Trace.WriteLine("Failed to get number of bytes available to read (error " + ftStatus.ToString() + ")"); // Log RX count error
                        return;
                    }
                    Thread.Sleep(10); //wait for 10 ms
                } while (numBytesAvailable < packetSize); //wait for full packet

                // Read avalibale RX data
                string readData;
                UInt32 numBytesRead = 0;
                // Read as string
                ftStatus = myFtdiDevice.Read(out readData, numBytesAvailable, ref numBytesRead);
                if (ftStatus != FTDI.FT_STATUS.FT_OK) //checking read status
                {
                    // Wait for a key press
                    Trace.WriteLine("Failed to read data (error " + ftStatus.ToString() + ")"); //log read error
                    return;
                }
                Trace.WriteLine("Read data: " + readData);              //log RX data
                newPacket = readData;                                   //save latest RX packet
                if (checkBoxHistory.IsChecked == true)                  // keep RX history if checkbox is checked
                {
                    labelRXdata.Text = newPacket + labelRXdata.Text;    //append the new packet to the existing data
                }
                else //if the history checkbox is not checked, replace the existing data with the new packet
                {
                    labelRXdata.Text = newPacket;                       //show latest RX packet only
                }
                await Task.Delay(90);                                   //wait for 90 ms
                if (newPacket.Length >= packetSize)                     //check packet length
                {
                    ParseNewPacket();                                   //parse new RX packet
                }
            }
        }

        private void ParseNewPacket()  // process recieved packet
        {
            if(newPacket.Substring(0,3)=="###") //if the new packet starts with "###", parse it
            {
                int calChkSum = 0;
                newPacketNumber = Convert.ToInt32(newPacket.Substring(3,3)); // extracts the packet number
                for (int i = 3; i < 34; i++) //calculates checksum of the new packet
                {
                    calChkSum += (byte)newPacket[i];
                }
                calChkSum %= 1000; // limits the checksum to 3 digits
                int recChkSum = Convert.ToInt32(newPacket.Substring(34, 3)); // extract RX checksum
                if (calChkSum == recChkSum) //if the calculated checksum matches the received checksum, display the packet number, checksum, and data
                {
                    Trace.WriteLine("Packet number: " + newPacketNumber); 
                    Trace.WriteLine("Checksum: " + recChkSum);
                    Trace.WriteLine("Data: " + newPacket.Substring(3, 31));
                    string parseData = $"{newPacket.Length,-14}" + //shows the length of the new packet
                                       $"{newPacket.Substring(0, 3),-14}" +
                                       $"{newPacket.Substring(3, 3),-14}" +
                                       $"{newPacket.Substring(6, 4),-14}" +
                                       $"{newPacket.Substring(10, 4),-14}" +
                                       $"{newPacket.Substring(14, 4),-14}" +
                                       $"{newPacket.Substring(18, 4),-14}" +
                                       $"{newPacket.Substring(22, 4),-14}" +
                                       $"{newPacket.Substring(26, 4),-14}" +
                                       $"{newPacket.Substring(30, 4),-14}" +
                                       $"{newPacket.Substring(34, 3),-14}" +
                                       $"{calChkSum,-14}\r\n";
                    if(checkBoxParsedHistory.IsChecked == true) //keep parsed history
                    {
                        labelParsedData.Text = parseData + labelParsedData.Text;
                    }
                    else //show latest parsed packet only
                    {
                        labelParsedData.Text = parseData;
                    }
                }
                else //checksum mismatch, log error
                {
                    Trace.WriteLine("Checksum error");
                }
            }
        }

        private void SetupFTDIdeviceByAutoSerialNumber() // configure first FTDI device
        {
            // Open using serial number
            ftStatus = myFtdiDevice.OpenBySerialNumber(ftdiDeviceList[0].SerialNumber);
            if (ftStatus != FTDI.FT_STATUS.FT_OK) // check open status
            {
                // Wait for a key press
                Trace.WriteLine("Failed to open device (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // Set Baud rate to 115200
            ftStatus = myFtdiDevice.SetBaudRate(115200);
            if (ftStatus != FTDI.FT_STATUS.FT_OK) // check baud rate status
            {
                // Wait for a key press
                Trace.WriteLine("Failed to set Baud rate (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // Set data characteristics - Data bits, Stop bits, Parity
            ftStatus = myFtdiDevice.SetDataCharacteristics(FTDI.FT_DATA_BITS.FT_BITS_8, FTDI.FT_STOP_BITS.FT_STOP_BITS_1, FTDI.FT_PARITY.FT_PARITY_NONE);
            if (ftStatus != FTDI.FT_STATUS.FT_OK) // check serial setting status
            {
                // Wait for a key press
                Trace.WriteLine("Failed to set data characteristics (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // Set read (RX) timeout to 5 seconds, write (TX) timeout to infinite
            ftStatus = myFtdiDevice.SetTimeouts(5000, 0);
            if (ftStatus != FTDI.FT_STATUS.FT_OK) //check timeout status
            {
                // Wait for a key press
                Trace.WriteLine("Failed to set timeouts (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // Check RX buffer
            // wait for a complete packet before reading
            UInt32 numBytesAvailable = 0;
            do //poll RX buffer
            {
                ftStatus = myFtdiDevice.GetRxBytesAvailable(ref numBytesAvailable);
                if (ftStatus != FTDI.FT_STATUS.FT_OK) // check RX status
                {
                    // Wait for a key press
                    Trace.WriteLine("Failed to get number of bytes available to read (error " + ftStatus.ToString() + ")");
                     
                    return;
                }

            } while (numBytesAvailable < packetSize); //wait for full packet

            //read available RX data
            string readData;
            UInt32 numBytesRead = 0;
            // read as a string
            ftStatus = myFtdiDevice.Read(out readData, numBytesAvailable, ref numBytesRead);
            if (ftStatus != FTDI.FT_STATUS.FT_OK) //check read status
            {
                // Wait for a key press
                Trace.WriteLine("Failed to read data (error " + ftStatus.ToString() + ")");
                 
                return;
            }
            Trace.WriteLine("Read data: " + readData); 
        }

        private void RefreshDeviceList() //scan for connected FTDI devices and display their information
        {
            // get device count
            ftStatus = myFtdiDevice.GetNumberOfDevices(ref ftdiDeviceCount);
            // Check device status
            if (ftStatus == FTDI.FT_STATUS.FT_OK) //device count recieved
            {
                Trace.WriteLine("Number of FTDI devices: " + ftdiDeviceCount.ToString());
                Trace.WriteLine("");
            }
            else // device count error
            {
                // Wait for a key press
                Trace.WriteLine("Failed to get number of devices (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // If no devices available, return
            if (ftdiDeviceCount == 0) // no devices detected
            {
                // Wait for a key press
                Trace.WriteLine("Failed to get number of devices (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // fill device list
            ftStatus = myFtdiDevice.GetDeviceList(ftdiDeviceList); //get the device info

            if (ftStatus == FTDI.FT_STATUS.FT_OK) //check device list status
            {
                for (UInt32 i = 0; i < ftdiDeviceCount; i++) //loop through the detected devices and display their information
                {
                    Trace.WriteLine("Device Index: " + i.ToString()); // device index
                    Trace.WriteLine("Flags: " + String.Format("{0:x}", ftdiDeviceList[i].Flags)); // device flags
                    Trace.WriteLine("Type: " + ftdiDeviceList[i].Type.ToString()); // device type
                    Trace.WriteLine("ID: " + String.Format("{0:x}", ftdiDeviceList[i].ID)); // device ID
                    Trace.WriteLine("Location ID: " + String.Format("{0:x}", ftdiDeviceList[i].LocId)); // location ID
                    Trace.WriteLine("Serial Number: " + ftdiDeviceList[i].SerialNumber.ToString()); // serial number
                    Trace.WriteLine("Description: " + ftdiDeviceList[i].Description.ToString()); // device description
                    Trace.WriteLine(""); // serperate device entries
                }
            }

        }

        private void btnClear_Clicked(object sender, EventArgs e) //clear the text in the labelRXdata and labelParsedData labels
        {

        }

        private void DeviceIndex_TextChanged(object sender, TextChangedEventArgs e) //handle the text changed event for the DeviceIndex entry
        {

        }

        private void btnSend_Clicked(object sender, EventArgs e) // send button handler
        {
            try //attempt TX
            {
                string messageOut = entrySend.Text; //get the text from the entrySend entry
                messageOut += "\r\n"; //add a carriage return and line feed to the end of the message
                byte[] messageBytes = Encoding.ASCII.GetBytes(messageOut); //convert the message to a ASCII bytes
                ftStatus = myFtdiDevice.Write(messageBytes, messageBytes.Length, ref numBytesWritten); // send bytes to device
                if (ftStatus != FTDI.FT_STATUS.FT_OK) //check TX status
                {
                    // Wait for a key press
                    Trace.WriteLine("Failed to write to device (error " + ftStatus.ToString() + ")");
                    return;
                }
            }
            catch (Exception ex) // handle TX exceptions
            {
                Trace.WriteLine(ex.Message);
            }
        }    
        
        private void CloseFTDIdevice() //close the FTDI device
        {
            // Close our device
            ftStatus = myFtdiDevice.Close();
        }

    }

}
