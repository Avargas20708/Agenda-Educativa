using System.Globalization;
using System.Text;

namespace CasoPractico2_VargasAnaCarolina.Services;
public static class Busqueda
{
    public static string Normalizar(string value) => new string (value.Trim().Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).Normalize(NormalizationForm.FormC).ToUpperInvariant();
}
