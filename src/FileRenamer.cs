using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Xml;

namespace JarvaRename
{
    class FileRenamer
    {
        Dictionary<string, string> dictionary ;
        bool dictionaryPopulated = false;
        bool helpRequested = false;
        bool displayOnly = false;
        bool firstCapital = false;
        bool renFiles = false;
        bool renDirs = false;
        bool deepProcess = false;
        string pattern = "";

        bool stringInsert = false;
        string stringToInsert = "";
        Int32 pointofInsert = 0;
        
        string startingDirectory = "";
        string currentDirectory = "";

        public void ValidateCommands(string[] args)
        {
            IEnumerable<string> commandArgs;
            List<string> commands = new List<string>();
            commandArgs = args;
            if (commandArgs.Count() != 0)
                commands.AddRange(commandArgs);
            else
                commands = new List<string>();

            if (commands.Count() == 0)
                commands.Add("/?");

            foreach (string command in commands)
            {
                if (command.StartsWith("/d:"))
                {
                    string dictionaryFile = command.Substring(3);
                    if (!dictionaryPopulated)
                        dictionary = new Dictionary<string, string>();

                    foreach (KeyValuePair<string, string> kvp in ReadDictionary(dictionaryFile))
                        dictionary.Add(kvp.Key, kvp.Value);

                    dictionaryPopulated = true;
                    List<string> dictCommands = ReadDictionaryCommands(dictionaryFile);
                    if (dictCommands.Count() > 0)
                    {
                        string[] newargs = dictCommands.ToArray<string>();
                        ValidateCommands(newargs);
                    }
                }
                else if (command.StartsWith("/p:"))
                    pattern = command.Substring(3);
                else if (command.StartsWith("/sr:"))
                {
                    if (!dictionaryPopulated)
                    { dictionary = new Dictionary<string, string>(); }

                    string[] splitter = new String[1];
                    splitter[0] = "/";
                    string[] keys = command.Substring(4).Split(splitter, System.StringSplitOptions.None);
                    dictionary.Add(keys[0], keys[1]);
                    dictionaryPopulated = true;
                }
                else if (command.StartsWith("/sd:"))
                {
                    if (!dictionaryPopulated)
                        dictionary = new Dictionary<string, string>();

                    string keys = command.Substring(4).TrimEnd('\'');
                    dictionary.Add(keys, "");
                    dictionaryPopulated = true;
                }
                else if (command.StartsWith("/si:"))
                {
                    String[] splitter = new String[1];
                    splitter[0] = "/";
                    string[] keys = command.Substring(4).Split(splitter, System.StringSplitOptions.None);
                    stringToInsert = keys[0];
                    if (!Int32.TryParse(keys[1], out pointofInsert))
                        throw new ApplicationException("Numeric Value needed for command /si:");

                    stringInsert = true;
                }
                else if (command.Equals("/Deep"))
                    deepProcess = true;
                else if (command.Equals("/DisplayOnly"))
                    displayOnly = true;
                else if (command.Equals("/FirstCapital"))
                    firstCapital = true;
                else if (command.Equals("/Files"))
                    renFiles = true;
                else if (command.Equals("/Folders"))
                    renDirs = true;
                else if (command.Equals("/?"))
                {
                    Console.WriteLine("Help File Version 00.02");
                    Console.WriteLine("/d:<dictionary full filename>");
                    Console.WriteLine("/p:<pattern (*.mp3)>");
                    Console.WriteLine("/sr:<string to replace>/<replacement>");
                    Console.WriteLine("/sd:'<string to delete>'");
                    Console.WriteLine("/si:<string to insert>/<number of begining character");
                    Console.WriteLine("/Deep");
                    Console.WriteLine("/DisplayOnly");
                    Console.WriteLine("/FirstCapital");
                    Console.WriteLine("/Files");
                    Console.WriteLine("/Folders");
                    Console.WriteLine("For any bugs, comments , thanks contact jarva@freemail.gr");
                    helpRequested = true;
                }
                else
                    throw new ApplicationException(string.Format(" {0} is not an identified command", command));
            }
            if (!renFiles && !renDirs)
                helpRequested = true;
        }
        public void Process()
        {
            if (!helpRequested)
            {
                startingDirectory = Directory.GetCurrentDirectory();
                currentDirectory = startingDirectory;

                if (renDirs)
                    this.ProcessDirectories(pattern, dictionary, displayOnly);
                if (renFiles)
                    ProcessFiles(pattern, dictionary, displayOnly);

                Directory.SetCurrentDirectory(startingDirectory);
            }
        }

        IEnumerable<FileInfo> GetDirectoryFiles(string patern, string directoryName)
        {
            DirectoryInfo curDirInfo = new DirectoryInfo(directoryName);
            IEnumerable<FileInfo> curDirFiles = curDirInfo.GetFiles(patern,
                 deepProcess ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);
            return curDirFiles;
        }
        IEnumerable<DirectoryInfo> GetSubDirectories(string patern, string directoryName)
        {
            DirectoryInfo curDirInfo = new DirectoryInfo(directoryName);
            IEnumerable<DirectoryInfo> curDirSubs = curDirInfo.GetDirectories(patern,
                 deepProcess ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);
            return curDirSubs;
        }
        void ProcessFiles(string patern, Dictionary<string, string> dict, bool dodisplay)
        {
            foreach (FileInfo fi in GetDirectoryFiles(patern, currentDirectory))
            {
                string newname = ProcessName(fi.Name, dict);
                if (!fi.Name.Equals(newname))
                    if (!dodisplay)
                        fi.MoveTo(ProcessName(fi.Name, dict));
                    else
                        Console.WriteLine(string.Format("rename {0} to {1}", fi.Name, newname));
            }
        }
        void ProcessDirectories (string patern, Dictionary<string, string> dict, bool dodisplay)
        {
            foreach (DirectoryInfo di in GetSubDirectories(patern, currentDirectory))
            {
                string newname = ProcessName(di.Name, dict);
                if (!di.Name.Equals(newname))
                    if (dodisplay)
                        di.MoveTo(ProcessName(di.Name, dict));
                    else
                        Console.WriteLine(string.Format("rename {0} to {1}", di.Name, newname));
            }
        }
        List<string> ReadDictionaryCommands(string dictName)
        {
            List<string> dictCommands = new List<string>();

            XmlTextReader reader = new XmlTextReader(dictName);
            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.Load(reader);
            XmlNodeList nodeList = xmlDoc.GetElementsByTagName("Command");
            IEnumerable<XmlNode> nodes = nodeList.Cast<XmlNode>();
            List<XmlNode> nodesList = new List<XmlNode>();
            nodesList.AddRange(nodes);

            foreach (XmlNode node in nodesList)
            {
                string oldtext = node.Attributes.GetNamedItem("text").Value;
                dictCommands.Add(oldtext);
            }
            return dictCommands;
        }
        Dictionary<string, string> ReadDictionary(string dictName)
        {
            Dictionary<string, string> dict = new Dictionary<string, string>();

            XmlTextReader reader = new XmlTextReader(dictName);
            XmlDocument xmlDoc = new XmlDocument();
            xmlDoc.Load(reader);
            XmlNodeList nodeList = xmlDoc.GetElementsByTagName("DictEntry");
            IEnumerable<XmlNode> nodes = nodeList.Cast<XmlNode>();
            List<XmlNode> nodesList = new List<XmlNode>();
            nodesList.AddRange(nodes);

            foreach (XmlNode node in nodesList)
            {
                string oldtext = node.Attributes.GetNamedItem("oldtext").Value;
                string newtext = node.Attributes.GetNamedItem("newtext").Value;
                dict.Add(oldtext, newtext);
            }

            return dict;
        }
        string ProcessName(string name, Dictionary<string, string> dict)
        {
            string newname = name;

            if (stringInsert)
                newname = newname.Substring(0, pointofInsert) + stringToInsert + newname.Substring(pointofInsert ); 

            foreach (KeyValuePair<string, string> kvp in dict)
            {
                newname = newname.Replace(kvp.Key, kvp.Value);
            }

            if (firstCapital)
                newname = CamelName(newname, " ");

            return newname;
        }
        string CamelName(string name, string delimiter)
        {
            string newName = name;
            newName = newName.ToLower();
            string[] splitter = new string[1];
            splitter[0] = delimiter;
            string[] nameParts = newName.Split(splitter, StringSplitOptions.RemoveEmptyEntries);
            newName = "";
            for (int i = 0; i <= nameParts.Count()-1; i++)
            {
                string s = nameParts[i];
                s = s.TrimStart();
                s = s.Substring(0, 1).ToUpper() + s.Substring(1);
                newName += s + delimiter;
            }
            newName = newName.Substring(0,newName.Length - delimiter.Length);
            return newName;
        }
    }
    
    
}