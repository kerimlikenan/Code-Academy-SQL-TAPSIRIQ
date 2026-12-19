using System.Text.RegularExpressions;

namespace _2._Application.Services;

public static class NameValidator
{
    public static string Normalize(string? value) =>
        string.Join(" ", (value ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static string? Validate(string? value)
    {
        string name = Normalize(value);
        if (name.Length == 0) return "Ad və soyad boş ola bilməz.";
        if (name.Length > 200) return "Ad və soyad ən çox 200 simvol ola bilər.";
        if (!name.Contains(' ')) return "Həm ad, həm də soyad daxil edin.";
        if (!Regex.IsMatch(name, @"\A\p{L}+(?:[ '’\-]\p{L}+)*\z"))
            return "Ad və soyadda yalnız hərflər, boşluq, defis və apostrof ola bilər.";
        return null;
    }
}
