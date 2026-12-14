using System.Text.RegularExpressions;

namespace AmsRecords.Assistant;

// Transcription is input only. It never executes an assistant instruction.
public sealed record AssistantAudioDto(string Base64, string ContentType);
public sealed record AssistantTranscriptDto(string Text);

public enum AssistantDialogCommand { None, Greet, End }

public static class AssistantDialogCommands
{
    const string Salutation = @"(?:hello|hi|hey|hallo|salut|bonjour|hola|olá)";
    public const string Greeting = "^" + Salutation + " agronomy manager$";
    // Without a greeting, require punctuation so "Agronomy Manager settings" stays intact.
    const string AddressPause = @"[ \t]*[,.!?;:–—-][ \t]*";
    public const string AddressedInstruction = @"^\s*(?:" + Salutation
        + @"[\s,]+agronomy\s+manager(?:" + AddressPause + @"|\s+)|agronomy\s+manager" + AddressPause
        + @")(?<instruction>[\s\S]+?)\s*$";
    const string EnglishSignoffTime = @"(?: for (?:now|today))?";
    const string GermanSignoffTime = @"(?: für (?:jetzt|heute))?";
    public const string Ending =
        @"^(?:(?:ok|okay|all right|alright) )?(?:(?:thanks|thank you|please) )?(?:cancel|stop|never mind|nevermind|bye|goodbye|good bye|(?:done|all done)" + EnglishSignoffTime
        + @"|(?:thats|that is|thatll be|that will be) (?:all|enough|it|everything)" + EnglishSignoffTime
        + @"|(?:were|we are|im|i am) (?:done|all done|all set|finished)" + EnglishSignoffTime
        + @"|(?:(?:you can|can you|could you) (?:please )?)?(?:stop(?: listening| recording)?|(?:cancel|stop|end|finish|exit|leave|close) (?:(?:the|this) )?(?:dialog(?:ue)?(?: mode)?|conversation|chat|voice mode))(?: now)?)(?: (?:thanks|thank you|please|bye|goodbye))?$"
        + @"|^(?:(?:ok|okay|alles klar) )?(?:danke |bitte )?(?:abbrechen|stopp|tschüss?|auf wiedersehen|(?:(?:ich bin |wir sind )?fertig|das wars|das ist alles|das reicht)" + GermanSignoffTime
        + @"|dialog(?:modus)? beenden|(?:(?:das|dieses) )?gespräch beenden|beende (?:bitte )?(?:(?:den )?(?:dialog(?:modus)?|chat)|(?:das |dieses )?gespräch)"
        + @"|hör (?:bitte )?(?:jetzt )?auf(?: zuzuhören)?|(?:du kannst|kannst du) (?:bitte )?(?:jetzt )?(?:aufhören|(?:den (?:dialog(?:modus)?|chat)|das gespräch) beenden))(?: danke| bitte)?$"
        + @"|^(?:merci )?(?:annuler|stop|terminé|cest tout(?: pour le moment| pour aujourdhui)?|arrête le dialogue|au revoir)(?: merci)?$"
        + @"|^(?:gracias )?(?:cancelar|listo|eso es todo(?: por ahora| por hoy)?|termina el diálogo|adiós)(?: gracias)?$"
        + @"|^(?:obrigad[oa] )?(?:cancelar|pronto|é tudo(?: por agora| por hoje)?|encerra o diálogo|tchau)(?: obrigad[oa])?$";

    public static AssistantDialogCommand Read(string? transcript)
    {
        if (string.IsNullOrWhiteSpace(transcript) || transcript.Length > AssistantVoicePolicy.MaximumTranscriptCharacters)
            return AssistantDialogCommand.None;
        var words = Regex.Replace(transcript.ToLowerInvariant().Replace("'", "").Replace("’", ""),
            @"[^\p{L}\p{N}]+", " ").Trim();
        if (Regex.IsMatch(words, Greeting, RegexOptions.CultureInvariant)) return AssistantDialogCommand.Greet;
        return Regex.IsMatch(words, Ending, RegexOptions.CultureInvariant) ? AssistantDialogCommand.End : AssistantDialogCommand.None;
    }

    public static string? ReadAddressedInstruction(string? transcript)
    {
        if (string.IsNullOrWhiteSpace(transcript) || transcript.Length > AssistantVoicePolicy.MaximumTranscriptCharacters)
            return null;
        var instruction = Regex.Match(transcript, AddressedInstruction,
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)).Groups["instruction"].Value.Trim();
        return instruction.Any(char.IsLetterOrDigit) ? instruction : null;
    }
}

public static class AssistantVoicePolicy
{
    public const int MaximumBytes = 4 * 1024 * 1024;
    public const int MaximumJsonRequestBytes = ((MaximumBytes + 2) / 3) * 4 + 8192;
    public const int MaximumCaptureSeconds = 90;
    public const int MaximumTranscriptCharacters = 2000;

    public static bool TryDecode(AssistantAudioDto? input, out byte[] audio, out string extension, out string contentType)
    {
        audio = []; extension = ""; contentType = "";
        if (input is null || string.IsNullOrWhiteSpace(input.Base64)
            || input.Base64.Length > ((MaximumBytes + 2) / 3) * 4) return false;
        contentType = input.ContentType?.Split(';')[0].Trim().ToLowerInvariant() ?? "";
        if (contentType is not ("audio/webm" or "audio/mp4" or "audio/wav" or "audio/x-wav")) return false;
        try { audio = Convert.FromBase64String(input.Base64); }
        catch (FormatException) { return false; }
        if (audio.Length is < 16 or > MaximumBytes) return false;
        extension = contentType switch {
            "audio/webm" when audio.AsSpan(0, 4).SequenceEqual(new byte[] { 0x1a, 0x45, 0xdf, 0xa3 }) => "webm",
            "audio/mp4" when audio.AsSpan(4, 4).SequenceEqual("ftyp"u8) => "m4a",
            "audio/wav" or "audio/x-wav" when audio.Length >= 44 && audio.AsSpan(0, 4).SequenceEqual("RIFF"u8)
                && audio.AsSpan(8, 4).SequenceEqual("WAVE"u8) => "wav",
            _ => ""
        };
        return extension.Length > 0;
    }
}
