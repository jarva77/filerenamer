using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml;

namespace JarvaRename
{
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                FileRenamer fr = new FileRenamer();
                fr.ValidateCommands(args);
                fr.Process();
            }
            catch (Exception ex)
            {
                Console.WriteLine(string.Format("{0}", ex.Message));
            }
           Console.ReadLine();
        }
    }
}