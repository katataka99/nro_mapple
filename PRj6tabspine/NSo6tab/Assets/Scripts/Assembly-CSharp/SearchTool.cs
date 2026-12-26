using System;
using System.IO;
using System.Text;

class Program
{
    static void Main(string[] args)
    {
        string path = args[0];
        string term = args[1];
        try
        {
            string content = File.ReadAllText(path, Encoding.UTF8);
            if (content.Contains("\0")) {
                content = File.ReadAllText(path, Encoding.Unicode);
            }
            string[] lines = content.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Console.WriteLine(String.Format("{0}: {1}", i + 1, lines[i].Trim()));
                }
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
    }
}
