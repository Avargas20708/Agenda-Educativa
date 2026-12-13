using System.ComponentModel.DataAnnotations;
using System.Globalization;
using CasoPractico2_VargasAnaCarolina.Services;

namespace CasoPractico2_VargasAnaCarolina.Validation;
public class FechaNoPasadaAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) => value is string text && DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha) && fecha >= Calendario.Hoy;
    public FechaNoPasadaAttribute()
    {
        ErrorMessage = "Indique una fecha válida (AAAA-MM-DD), igual o posterior al día actual en Costa Rica.";
    }
}
