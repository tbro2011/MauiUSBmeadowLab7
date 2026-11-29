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
        //https://ftdichip.com/software-examples/code-examples/csharp-examples/]
        // loopback for windows

        UInt32 ftdiDeviceCount = 0;
        FTDI.FT_STATUS ftStatus = FTDI.FT_STATUS.FT_OK;

        // Create new instance of the FTDI device class
        FTDI myFtdiDevice = new FTDI();

        // Allocate storage for device info list
        FTDI.FT_DEVICE_INFO_NODE[] ftdiDeviceList = new FTDI.FT_DEVICE_INFO_NODE[64];
        private uint packetSize = 39; //the size of the packet we are expecting to receive from the device
        private uint numBytesWritten; //the number of bytes written to the device

        private bool bPortOpen = false; //flag to indicate if the port is open or closed
        private bool sendDataOK = true; //flag to indicate if the data was sent successfully
        private string newPacket; //the new packet received from the device
        private int newPacketNumber; //the packet number of the new packet received from the device

        public MainPage()
        {
            InitializeComponent(); // Initialize the UI components
        }

        private void btnOpenClose_Clicked(object sender, EventArgs e)
        {
            if (!bPortOpen) //if the port is not open, open it
            {
                RefreshDeviceList(); //refresh the list of devices connected to the computer
                sendDataOK = false; //set the flag to false to indicate that we are not ready to send data yet
                SetupFTDIdeviceByAutoSerialNumber(); //setup the FTDI device by automatically selecting the first device in the list
                _ = MonitorUSBData(); //start monitoring the USB data in a separate task
                btnOpenClose.Text = "Close"; //change the button text to "Close" to indicate that the port is open
                bPortOpen = true; //set the flag to true to indicate that the port is open
            }
            else //if the port is open, close it
            {
                CloseFTDIdevice(); 
                btnOpenClose.Text = "Open";
                bPortOpen = false;
            }


        }

        private async Task MonitorUSBData() //monitor the USB data in a separate task
        {
            while(myFtdiDevice.IsOpen) //while the device is open, keep monitoring the data
            {
                //Check the amount of data available to read
                //In this case we know how much data we are expecting,
                //so wait until we have all of the bytes we have sent.
                UInt32 numBytesAvailable = 0; //the number of bytes available to read
                do //wait until we have all of the bytes we have sent
                {
                    ftStatus = myFtdiDevice.GetRxBytesAvailable(ref numBytesAvailable); //get the number of bytes available to read
                    if (ftStatus != FTDI.FT_STATUS.FT_OK) //if there was an error getting the number of bytes available to read
                    {
                        // Wait for a key press
                        Trace.WriteLine("Failed to get number of bytes available to read (error " + ftStatus.ToString() + ")"); //write the error to the trace
                        return;
                    }
                    Thread.Sleep(10); //wait for 10 milliseconds before checking again
                } while (numBytesAvailable < packetSize); //wait until we have all of the bytes we have sent

                // Now that we have the amount of data we want available, read it
                string readData;
                UInt32 numBytesRead = 0;
                // Note that the Read method is overloaded, so can read string or byte array data
                ftStatus = myFtdiDevice.Read(out readData, numBytesAvailable, ref numBytesRead);
                if (ftStatus != FTDI.FT_STATUS.FT_OK) //if there was an error reading the data
                {
                    // Wait for a key press
                    Trace.WriteLine("Failed to read data (error " + ftStatus.ToString() + ")"); //write the error to the trace
                    return;
                }
                Trace.WriteLine("Read data: " + readData); //write the data read to the trace
                newPacket = readData;//store the data read in the newPacket variable
                if (checkBoxHistory.IsChecked == true) //if the history checkbox is checked, append the new packet to the existing data
                {
                    labelRXdata.Text = newPacket + labelRXdata.Text; //append the new packet to the existing data
                }
                else //if the history checkbox is not checked, replace the existing data with the new packet
                {
                    labelRXdata.Text = newPacket; //replace the existing data with the new packet
                }
                await Task.Delay(90); //wait for 90 milliseconds before checking again
                if (newPacket.Length >= packetSize) //if the new packet is the expected size, parse it
                {
                    ParseNewPacket();//parse the new packet
                }
            }
        }

        private void ParseNewPacket()  //parse the new packet received from the device
        {
            if(newPacket.Substring(0,3)=="###") //if the new packet starts with "###", parse it
            {
                int calChkSum = 0;
                newPacketNumber = Convert.ToInt32(newPacket.Substring(3,3)); //get the packet number from the new packet
                for (int i = 3; i < 34; i++) //calculate the checksum of the new packet
                {
                    calChkSum += (byte)newPacket[i];
                }
                calChkSum %= 1000; //
                int recChkSum = Convert.ToInt32(newPacket.Substring(34, 3)); //get the checksum from the new packet
                if (calChkSum == recChkSum) //if the calculated checksum matches the received checksum, display the packet number, checksum, and data
                {
                    Trace.WriteLine("Packet number: " + newPacketNumber); 
                    Trace.WriteLine("Checksum: " + recChkSum);
                    Trace.WriteLine("Data: " + newPacket.Substring(3, 31));
                    string parseData = $"{newPacket.Length,-14}" + //display the length of the new packet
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
                    if(checkBoxParsedHistory.IsChecked == true) //if the parsed history checkbox is checked, append the parsed data to the existing parsed data
                    {
                        labelParsedData.Text = parseData + labelParsedData.Text;
                    }
                    else //if the parsed history checkbox is not checked, replace the existing parsed data with the new parsed data
                    {
                        labelParsedData.Text = parseData;
                    }
                }
                else //if the calculated checksum does not match the received checksum, display a checksum error
                {
                    Trace.WriteLine("Checksum error");
                }
            }
        }

        private void SetupFTDIdeviceByAutoSerialNumber() //setup the FTDI device by automatically selecting the first device in the list
        {
            // Open first device in our list by serial number
            ftStatus = myFtdiDevice.OpenBySerialNumber(ftdiDeviceList[0].SerialNumber);
            if (ftStatus != FTDI.FT_STATUS.FT_OK) //if there was an error opening the device
            {
                // Wait for a key press
                Trace.WriteLine("Failed to open device (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // Set up device data parameters
            // Set Baud rate to 115200
            ftStatus = myFtdiDevice.SetBaudRate(115200);
            if (ftStatus != FTDI.FT_STATUS.FT_OK) //if there was an error setting the baud rate
            {
                // Wait for a key press
                Trace.WriteLine("Failed to set Baud rate (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // Set data characteristics - Data bits, Stop bits, Parity
            ftStatus = myFtdiDevice.SetDataCharacteristics(FTDI.FT_DATA_BITS.FT_BITS_8, FTDI.FT_STOP_BITS.FT_STOP_BITS_1, FTDI.FT_PARITY.FT_PARITY_NONE);
            if (ftStatus != FTDI.FT_STATUS.FT_OK) //if there was an error setting the data characteristics
            {
                // Wait for a key press
                Trace.WriteLine("Failed to set data characteristics (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // Set read timeout to 5 seconds, write timeout to infinite
            ftStatus = myFtdiDevice.SetTimeouts(5000, 0);
            if (ftStatus != FTDI.FT_STATUS.FT_OK) //if there was an error setting the timeouts
            {
                // Wait for a key press
                Trace.WriteLine("Failed to set timeouts (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // Check the amount of data available to read
            // In this case we know how much data we are expecting, 
            // so wait until we have all of the bytes we have sent.
            UInt32 numBytesAvailable = 0;
            do //wait until we have all of the bytes we have sent
            {
                ftStatus = myFtdiDevice.GetRxBytesAvailable(ref numBytesAvailable);
                if (ftStatus != FTDI.FT_STATUS.FT_OK) //if there was an error getting the number of bytes available to read
                {
                    // Wait for a key press
                    Trace.WriteLine("Failed to get number of bytes available to read (error " + ftStatus.ToString() + ")");
                     
                    return;
                }
                //Thread.Sleep(10);
            } while (numBytesAvailable < packetSize); //wait until we have all of the bytes we have sent

            // Now that we have the amount of data we want available, read it
            string readData;
            UInt32 numBytesRead = 0;
            // Note that the Read method is overloaded, so can read string or byte array data
            ftStatus = myFtdiDevice.Read(out readData, numBytesAvailable, ref numBytesRead);
            if (ftStatus != FTDI.FT_STATUS.FT_OK) //if there was an error reading the data
            {
                // Wait for a key press
                Trace.WriteLine("Failed to read data (error " + ftStatus.ToString() + ")");
                 
                return;
            }
            Trace.WriteLine("Read data: " + readData); 
        }

        private void RefreshDeviceList() //refresh the list of devices connected to the computer
        {
            // Determine the number of FTDI devices connected to the machine
            ftStatus = myFtdiDevice.GetNumberOfDevices(ref ftdiDeviceCount);
            // Check status
            if (ftStatus == FTDI.FT_STATUS.FT_OK) //if there was no error getting the number of devices
            {
                Trace.WriteLine("Number of FTDI devices: " + ftdiDeviceCount.ToString());
                Trace.WriteLine("");
            }
            else //if there was an error getting the number of devices
            {
                // Wait for a key press
                Trace.WriteLine("Failed to get number of devices (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // If no devices available, return
            if (ftdiDeviceCount == 0) //if there are no devices connected to the computer
            {
                // Wait for a key press
                Trace.WriteLine("Failed to get number of devices (error " + ftStatus.ToString() + ")");
                 
                return;
            }

            // Populate our device list
            ftStatus = myFtdiDevice.GetDeviceList(ftdiDeviceList); //get the list of devices connected to the computer

            if (ftStatus == FTDI.FT_STATUS.FT_OK) //if there was no error getting the list of devices
            {
                for (UInt32 i = 0; i < ftdiDeviceCount; i++) //loop through the list of devices and display their information
                {
                    Trace.WriteLine("Device Index: " + i.ToString()); //display the index of the device in the list
                    Trace.WriteLine("Flags: " + String.Format("{0:x}", ftdiDeviceList[i].Flags)); //display the flags of the device in the list
                    Trace.WriteLine("Type: " + ftdiDeviceList[i].Type.ToString()); //display the type of the device in the list
                    Trace.WriteLine("ID: " + String.Format("{0:x}", ftdiDeviceList[i].ID)); //display the ID of the device in the list
                    Trace.WriteLine("Location ID: " + String.Format("{0:x}", ftdiDeviceList[i].LocId)); //display the location ID of the device in the list
                    Trace.WriteLine("Serial Number: " + ftdiDeviceList[i].SerialNumber.ToString()); //display the serial number of the device in the list
                    Trace.WriteLine("Description: " + ftdiDeviceList[i].Description.ToString()); //display the description of the device in the list
                    Trace.WriteLine(""); //display a blank line to separate the information of each device in the list
                }
            }

        }

        private void btnClear_Clicked(object sender, EventArgs e) //clear the text in the labelRXdata and labelParsedData labels
        {

        }

        private void DeviceIndex_TextChanged(object sender, TextChangedEventArgs e) //handle the text changed event for the DeviceIndex entry
        {

        }

        private void btnSend_Clicked(object sender, EventArgs e) //handle the click event for the btnSend button
        {
            try //try to send the data in the entrySend entry to the device
            {
                string messageOut = entrySend.Text; //get the text from the entrySend entry
                messageOut += "\r\n"; //add a carriage return and line feed to the end of the message
                byte[] messageBytes = Encoding.ASCII.GetBytes(messageOut); //convert the message to a byte array
                ftStatus = myFtdiDevice.Write(messageBytes, messageBytes.Length, ref numBytesWritten); //   write the message to the device
                if (ftStatus != FTDI.FT_STATUS.FT_OK) //if there was an error writing the message to the device
                {
                    // Wait for a key press
                    Trace.WriteLine("Failed to write to device (error " + ftStatus.ToString() + ")");
                    return;
                }
            }
            catch (Exception ex) //catch any exceptions that occur while trying to send the data to the device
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
