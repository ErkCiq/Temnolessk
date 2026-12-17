using System;
using System.IO;

namespace Temnolessk.Gameplay.Narrative
{
    // Path is provided by PrototypeSaves, never by story content. No dependency on Unity UI.
    public static class DialogueFiles
    {
        public static void Commit(string path, string json, Func<string, bool> validate)
        {
            if (validate == null) throw new ArgumentNullException(nameof(validate));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temp, json);
                var actual = File.ReadAllText(temp);
                if (actual != json || !validate(actual))
                    throw new InvalidDataException("Save failed round trip validation.");
                if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
                else File.Move(temp, path);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
