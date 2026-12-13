using System.ComponentModel.DataAnnotations;

namespace CasoPractico2_VargasAnaCarolina.Validation;
public static class Validacion
{
    public static Dictionary<string, string[]> Revisar(object input)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input), errors, true);
        return errors.SelectMany(e => e.MemberNames.DefaultIfEmpty("datos").Select(m => new { Campo = m, Mensaje = e.ErrorMessage ?? "Valor inválido." })).GroupBy(x => x.Campo).ToDictionary(g => g.Key, g => g.Select(x => x.Mensaje).Distinct().ToArray());
    }
}
