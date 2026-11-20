using System;
using UnityEngine;

public enum GameLanguage
{
    English = 0,
    Ukrainian = 1,
    Spanish = 2,
    German = 3,
    Italian = 4,
    Polish = 5,
    Chinese = 6
}

/// <summary>
/// База перекладів. Один рядок = один ключ і текст для кожної мови.
/// Файл бази лежить у Assets/Resources/Localization.asset — LocalizationManager завантажує його сам.
/// </summary>
[CreateAssetMenu(fileName = "Localization", menuName = "Tycoon/Localization Database")]
public class LocalizationData : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [Tooltip("Унікальний ключ, наприклад ui_settings_title")]
        public string key;
        [TextArea] public string english;
        [TextArea] public string ukrainian;
        [TextArea] public string spanish;
        [TextArea] public string german;
        [TextArea] public string italian;
        [TextArea] public string polish;
        [TextArea] public string chinese;
        [Tooltip("Необов'язково: текст, як він зараз набраний у сцені (якщо відрізняється від english). " +
                 "За ним LocalizationManager сам знаходить написи в сцені й чіпляє до них LocalizedText.")]
        public string sceneText;

        public string Get(GameLanguage language)
        {
            string value = language switch
            {
                GameLanguage.Ukrainian => ukrainian,
                GameLanguage.Spanish => spanish,
                GameLanguage.German => german,
                GameLanguage.Italian => italian,
                GameLanguage.Polish => polish,
                GameLanguage.Chinese => chinese,
                _ => english
            };
            return string.IsNullOrEmpty(value) ? english : value;
        }
    }

    public Entry[] entries = Array.Empty<Entry>();
}
