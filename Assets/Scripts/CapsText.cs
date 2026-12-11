using System.Text;
using UnityEngine.UI;

// Exocet's lowercase letters are decorative (the "t" looks like a "+"),
// so every UI text is shown in capitals. Rich text tags like <color=...> are kept as they are.
public class CapsText : Text
{
    public override string text
    {
        get => base.text;
        set => base.text = ToCaps(value);
    }

    public static string ToCaps(string value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        StringBuilder sb = new StringBuilder(value.Length);
        bool inTag = false;
        foreach (char c in value)
        {
            if (c == '<') inTag = true;
            sb.Append(inTag ? c : char.ToUpperInvariant(c));
            if (c == '>') inTag = false;
        }
        return sb.ToString();
    }
}
