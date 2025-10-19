using NAudio.CoreAudioApi;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;

namespace win32_API
{

    public partial class Form1 : Form
    {
        private MMDeviceEnumerator enumerator;
        private MMDevice device;


        [DllImport("psapi.dll", SetLastError = true)]
        public static extern bool EnumProcesses([MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U4)][In][Out] uint[] processIds, uint arraySizeBytes, out uint bytesReturned);

        [DllImport("psapi.dll", SetLastError = true)]
        public static extern bool GetProcessMemoryInfo(IntPtr hProcess, out PROCESS_MEMORY_COUNTERS counters, uint size);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern IntPtr OpenProcess(uint processAccess, bool bInheritHandle, uint processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool CloseHandle(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential)]
        public struct PROCESS_MEMORY_COUNTERS
        {
            public uint cb;
            public uint PageFaultCount;
            public uint PeakWorkingSetSize;
            public uint WorkingSetSize;
            public uint QuotaPeakPagedPoolUsage;
            public uint QuotaPagedPoolUsage;
            public uint QuotaPeakNonPagedPoolUsage;
            public uint QuotaNonPagedPoolUsage;
            public uint PagefileUsage;
            public uint PeakPagefileUsage;
        }

        const int PROCESS_QUERY_INFORMATION = 0x0400;
        const int PROCESS_VM_READ = 0x0010;
        static readonly HttpClient client = new HttpClient();

        public Form1()
        {
            InitializeComponent();

            client.BaseAddress = new Uri("https://localhost:7007/api/StudentsAPI/");

            enumerator = new MMDeviceEnumerator();
            device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);

            // إعداد الـ TrackBar
            enumerator = new MMDeviceEnumerator();
            device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            UpdateLabel();
        }

        private void btnUp_Click(object sender, EventArgs e)
        {
            ChangeVolumeBy(10);
        }

        private void btnDown_Click(object sender, EventArgs e)
        {
            ChangeVolumeBy(-10);
        }

        private void ChangeVolumeBy(int deltaPercent)
        {
            int current = (int)(device.AudioEndpointVolume.MasterVolumeLevelScalar * 100);
            int next = current + deltaPercent;

            if (next > 100) next = 100;
            if (next < 0) next = 0;

            device.AudioEndpointVolume.MasterVolumeLevelScalar = next / 100f;
            UpdateLabel();
        }

        private void UpdateLabel()
        {
            int current = (int)(device.AudioEndpointVolume.MasterVolumeLevelScalar * 100);
            lblPercent.Text = current + " %";
        }

        void _ProccessShow()
        {
            DataTable table = new DataTable();
            table.Columns.Add("Process ID", typeof(uint));
            table.Columns.Add("Process Name", typeof(string));
            table.Columns.Add("Memory Usage (KB)", typeof(uint));

            uint[] processIds = new uint[1024];
            uint bytesReturned;

            if (EnumProcesses(processIds, (uint)processIds.Length * sizeof(uint), out bytesReturned))
            {
                for (int i = 0; i < bytesReturned / sizeof(uint); i++)
                {
                    uint pid = processIds[i];
                    IntPtr processHandle = OpenProcess(PROCESS_QUERY_INFORMATION | PROCESS_VM_READ, false, pid);

                    if (processHandle != IntPtr.Zero)
                    {
                        PROCESS_MEMORY_COUNTERS memCounters;
                        if (GetProcessMemoryInfo(processHandle, out memCounters, (uint)Marshal.SizeOf(typeof(PROCESS_MEMORY_COUNTERS))))
                        {
                            string processName = "Unknown";
                            try
                            {
                                Process proc = Process.GetProcessById((int)pid);
                                processName = proc.ProcessName;
                            }
                            catch
                            {
                                // Process might have exited or access denied
                            }

                            table.Rows.Add(pid, processName, memCounters.WorkingSetSize / 1024);
                        }
                        CloseHandle(processHandle);
                    }
                }

                dgvProcess.DataSource = table;
            }
            else
            {
                MessageBox.Show("فشل في جلب قائمة العمليات.");
            }
        }


        private void btnChange_Click(object sender, EventArgs e)
        {
            string wallpaperPath = pbPhoto.ImageLocation;
            WallpaperChanger changer = new WallpaperChanger();
            changer.SetWallpaper(wallpaperPath);
            label1.Text = "Image Changed Successfully";
        }


        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            openFileDialog1.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.gif;*.bmp";
            openFileDialog1.FilterIndex = 1;
            openFileDialog1.RestoreDirectory = true;

            if (openFileDialog1.ShowDialog() == DialogResult.OK)
            {
                string selectedFilePath = openFileDialog1.FileName;
                pbPhoto.Load(selectedFilePath);
                // pbPhoto.BackgroundImage = Image.FromFile(selectedFilePath);
                llRemove.Visible = true;

            }
        }

        private void llRemove_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            pbPhoto.ImageLocation = null;
        }

        private void btngetRes_Click(object sender, EventArgs e)
        {
            GetResolution getResolution = new GetResolution();
            int screenw = getResolution.ScreenWidth;
            int screenh = getResolution.ScreenHeight;

            MessageBox.Show(screenw.ToString() + "  " + screenh.ToString());
        }


        private async void Form1_Load(object sender, EventArgs e)
        {
            _ProccessShow();
            await StudentInfo();
           // await PassedStudentInfo();
            await AverageStudentsGrade();
        }




        //                                                                CRUD On API Using Desktop App

        async Task StudentInfo()
        {
            try
            {
                var response = await client.GetAsync("GetStudentInfo");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var students = JsonConvert.DeserializeObject<List<Students>>(json);
                    dgvStudents.DataSource = students;
                }
                else
                {
                    MessageBox.Show("API call failed: " + response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
        async Task PassedStudentInfo()
        {
            try
            {
                var response = await client.GetAsync("GetPassedStudents");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var students = JsonConvert.DeserializeObject<List<Students>>(json);
                    dgvStudents.DataSource = students;
                }
                else
                {
                    MessageBox.Show("API call failed: " + response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
        async Task AverageStudentsGrade()
        {
            try
            {
                var response = await client.GetAsync("GetAvgGrades");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var AvgGrade = JsonConvert.DeserializeObject<double>(json);
                    lblavgGrade.Text = AvgGrade.ToString();
                }
                else
                {
                    MessageBox.Show("API call failed: " + response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
        async Task GetStudentByID(int id)
        {
            try
            {
                var response = await client.GetAsync($"ID/{id}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var student = JsonConvert.DeserializeObject<Students>(json);

                    if (student != null)
                    {
                        dgvStudents.DataSource = new List<Students> { student };
                    }
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    MessageBox.Show($"Bad Request: Not accepted ID {id}");
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    MessageBox.Show($"Not Found: Student with ID {id} not found.");
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show($"{ex.Message}");
            }
        }
        static async Task AddNewStudent(Students students)
        {
          
            try
            {
                var json = JsonConvert.SerializeObject(students);

                // إنشاء HttpContent
                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                // إرسال POST
                var response = await client.PostAsync("", content); // ضع عنوان الـAPI الصحيح هنا

                if (response.IsSuccessStatusCode)
                {
                    // جلب الاستجابة كنص وتحويلها لكائن Students
                    var responseJson = await response.Content.ReadAsStringAsync();
                    var addedStudent = JsonConvert.DeserializeObject<Students>(responseJson);

                    MessageBox.Show($"Added Student - ID: {addedStudent.id}, Name: {addedStudent.Name}, Age: {addedStudent.Age}, Grade: {addedStudent.Grade}");
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    MessageBox.Show("Bad Request: Invalid student data.");
                }
                else
                {
                    MessageBox.Show($"Error: {response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}");
            }
        }
        async Task DeleteStudentByID(int id)
        {
            try
            {
                var response = await client.DeleteAsync($"ID/{id}");

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show($"Student with ID {id} has been deleted.");
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    MessageBox.Show($"Bad Request: Not accepted ID {id}");
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    MessageBox.Show($"Not Found: Student with ID {id} not found.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}");
            }
        }
        async Task UpdateStudent(int id , Students updatedStudent)
        {
            try
            {
                Console.WriteLine("\n_____________________________");
                Console.WriteLine($"\nUpdating student with ID {id}...\n");
                var json = JsonConvert.SerializeObject(updatedStudent);

                var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

                // إرسال PUT
                var response = await client.PutAsync($"ID/{id}", content);
                if (response.IsSuccessStatusCode)
                {
                    var responseJson = await response.Content.ReadAsStringAsync();
                    var student = JsonConvert.DeserializeObject<Students>(responseJson);
                    MessageBox.Show($"Updated Student: ID: {student.id}, Name: {student.Name}, Age: {student.Age}, Grade: {student.Grade}");
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    MessageBox.Show("Failed to update student: Invalid data.");
                }
                else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    MessageBox.Show($"Student with ID {id} not found.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}");
            }
        }

        //                                                                CRUD On API Using Desktop App



        private async void button3_Click(object sender, EventArgs e)
        {
            if (int.TryParse(textBox1.Text.Trim(), out int id))
            {
                await GetStudentByID(id);
            }
            else
            {
                MessageBox.Show("Please enter a valid numeric ID.");
            }
        }

        private async void btnAddStudent_Click(object sender, EventArgs e)
        {
            Students newStudent = new Students();
            newStudent.Name = tbName.Text;
            if (int.TryParse(tbAge.Text.Trim(), out int Age))
            {
                newStudent.Age = Age;
            }
            if (int.TryParse(tbGrade.Text.Trim(), out int Grade))
            {
                newStudent.Grade = Grade;
            }

           await AddNewStudent(newStudent);
        }

        private async void btnDeleteStudent_Click(object sender, EventArgs e)
        {
            if (int.TryParse(tbDeleteID.Text.Trim(), out int ID))
            {
               await DeleteStudentByID(ID);
            }
        }

        private async void btnUpdateStudent_Click(object sender, EventArgs e)
        {
            Students updatedStudent = new Students();
            updatedStudent.Name = tbName.Text;
            if (int.TryParse(tbAge.Text.Trim(), out int Age))
            {
                updatedStudent.Age = Age;
            }
            if (int.TryParse(tbGrade.Text.Trim(), out int Grade))
            {
                updatedStudent.Grade = Grade;
            }
            if (int.TryParse(tbUpdateStudentID.Text.Trim(), out int ID))
            {
                await UpdateStudent( ID, updatedStudent);
            }
        }


    }

    class Students
    {
        public int id { get; set; }
        public int Age { get; set; }
        public string Name { get; set; }
        public int Grade { get; set; }
    }

    public class WallpaperChanger
    {
        // Import the SystemParametersInfo function
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

        // Constants for SystemParametersInfo
        private const int SPI_SETDESKWALLPAPER = 20; // Sets the desktop wallpaper
        private const int SPIF_UPDATEINIFILE = 0x01; // Writes the new setting to the user profile
        private const int SPIF_SENDCHANGE = 0x02; // Broadcasts the change to all windows

        public void SetWallpaper(string imagePath)
        {
            // Combine flags for updating the INI file and sending change notifications
            int flags = SPIF_UPDATEINIFILE | SPIF_SENDCHANGE;
            // Call SystemParametersInfo to set the wallpaper
            SystemParametersInfo(SPI_SETDESKWALLPAPER, 0, imagePath, flags);
        }


    }
    class GetResolution
    {
        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        public int ScreenWidth = GetSystemMetrics(0);
        public int ScreenHeight = GetSystemMetrics(1);
    }
}