using System.Globalization;
using System.Text;
namespace SistemaContable.Api.Services.Seguridad;
public static class CodigoInstitucion
{
    public static string Normalizar(string? valor) {
        if (string.IsNullOrWhiteSpace(valor) || valor.Length > 200) return "";
        var s = new StringBuilder();
        foreach (var c in valor.Trim().Normalize(NormalizationForm.FormD).ToUpperInvariant()) {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (c is >= 'A' and <= 'Z' or >= '0' and <= '9') s.Append(c);
            else if (s.Length > 0 && s[^1] != '-') s.Append('-');
        }
        return s.ToString().Trim('-');
    }
    public static bool Valido(string valor) => valor.Length is >= 2 and <= 64 && valor == Normalizar(valor);
}
