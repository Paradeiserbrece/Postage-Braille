using System.IO;
using Data;
using UnityEngine;

namespace Serialization
{
    public static class SaveSystem
    {
        public static void SavePackageProgress(LetterPackages packages)
        {
            var save = new LetterPackagesSaveData
            {
                currentLanguage = packages.currentLanguage,
                currentUnit = packages.packageProgress
            };

            foreach (var unit in packages.currentLanguagePackage)
            {
                save.progress.Add(new LetterUnitProgress
                {
                    attempts = unit.attempts,
                    successes = unit.successes,
                    wordAttempts = unit.wordAttempts,
                    wordSuccesses = unit.wordSuccesses,
                    charAttempts = unit.characterAttempts,
                    charSuccesses = unit.characterSuccesses,
                });
            }

            string json = JsonUtility.ToJson(save, true);

            File.WriteAllText(
                Path.Combine(Application.persistentDataPath, packages.currentLanguage + "_save.json"),
                json);
        }

        public static void LoadPackageProgress(LetterPackages packages)
        {
            var path = Path.Combine(Application.persistentDataPath, packages.currentLanguage + "_save.json");

            if (!File.Exists(path))
                return;

            var save = JsonUtility.FromJson<LetterPackagesSaveData>(
                File.ReadAllText(path));

            for (int i = 0;
                 i < save.progress.Count &&
                 i < packages.Packages[save.currentLanguage].Count;
                 i++)
            {
                packages.Packages[save.currentLanguage][i].attempts =
                    save.progress[i].attempts;

                packages.Packages[save.currentLanguage][i].successes =
                    save.progress[i].successes;
                
                packages.Packages[save.currentLanguage][i].wordAttempts =
                    save.progress[i].wordAttempts;
                packages.Packages[save.currentLanguage][i].characterAttempts =
                    save.progress[i].charAttempts;
                packages.Packages[save.currentLanguage][i].characterSuccesses =
                    save.progress[i].charSuccesses;
                packages.Packages[save.currentLanguage][i].wordSuccesses =
                    save.progress[i].wordSuccesses;
            }
        }
        
        public static void DeleteProgress()
        {
            var path = Path.Combine(Application.persistentDataPath);

            if (Directory.Exists(path))
            {
                Directory.Delete(path, true);
            }

            LetterPackages.Instance.ResetLetterPackages();
            
        }
        
    }
}
