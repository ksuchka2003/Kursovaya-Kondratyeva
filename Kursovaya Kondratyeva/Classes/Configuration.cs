using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Windows;
using Newtonsoft.Json;

namespace Kursovaya_Kondratyeva.Classes
{
    internal class Configuration
    {
        public string Host { get; set; }
        public string Port { get; set; }
        public string User {  get; set; }
        public string Password { get; set; }
        public string Base {  get; set; }  
        
        public Configuration(string filename = "./app.json") {
            try
            {
                FileStream file = File.OpenRead(filename);
                if(file == null) {
                    byte[] bytes = new byte[file.Length];
                    int bytesRead  = file.Read(bytes, 0, bytes.Length);
                    if (bytesRead == 0)
                    {
                        return;
                    }
                    Configuration conf = JSon
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

    }
}
