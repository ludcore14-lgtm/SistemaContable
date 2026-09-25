using System.Globalization;
using System.Text;
namespace SistemaContable.Api.Services.Seguridad;

public static class IdentidadLocal
{
    public static string BaseUsuario(string nombres, string apellidos)
    {
        var words = (nombres + " " + apellidos).Normalize(NormalizationForm.FormD)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => new string(w.Where(c => c <= 127 && char.IsLetter(c)).ToArray()).ToLowerInvariant())
            .Where(w => w.Length > 0).ToArray();
        var initials = string.Concat(words.Select(w => w[0]));
        var rest = string.Concat(words.Select(w => w[1..]));
        return (initials + rest + "xxxx")[..4];
    }
    public static bool PasswordValida(string value) => value.EnumerateRunes().Count() >= 10 &&
        value.EnumerateRunes().Any(Rune.IsUpper) &&
        value.EnumerateRunes().Any(r => Rune.IsPunctuation(r) || Rune.IsSymbol(r));
}
