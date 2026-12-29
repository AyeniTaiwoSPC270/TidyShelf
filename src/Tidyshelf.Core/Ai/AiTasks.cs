namespace Tidyshelf.Core.Ai;

public enum AiMode { Chat, Translate, Write, Summarise }

public static class AiTasks
{
    public static List<Message> Messages(AiMode mode, string text, string language)
    {
        var instruction = mode switch
        {
            AiMode.Translate => $"Translate the user's text into {language}. Reply with the translation only.",
            AiMode.Write => "Improve the user's text: fix mistakes and make it read clearly, keeping its meaning and language. Reply with the text only.",
            AiMode.Summarise => "Summarise the user's text briefly, in the language of the text.",
            _ => "You are a helpful assistant.",
        };
        return [new("system", instruction), new("user", text)];
    }
}
