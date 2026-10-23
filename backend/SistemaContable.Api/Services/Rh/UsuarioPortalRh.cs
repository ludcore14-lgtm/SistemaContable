using System.Globalization;
using System.Text;
namespace SistemaContable.Api.Services.Rh;
public static class UsuarioPortalRh{
 public static string Base(string primerNombre,string primerApellido){
  static string Limpiar(string texto)=>new string((texto??"").Normalize(NormalizationForm.FormD).Where(c=>CharUnicodeInfo.GetUnicodeCategory(c)!=UnicodeCategory.NonSpacingMark&&c<128&&char.IsLetter(c)).ToArray()).ToLowerInvariant();
  if(string.IsNullOrWhiteSpace(primerNombre)||string.IsNullOrWhiteSpace(primerApellido)||primerNombre.Length>100||primerApellido.Length>100)throw new ArgumentException("Indica el primer nombre y el primer apellido del empleado.");
  var nombre=Limpiar(primerNombre);var apellido=Limpiar(primerApellido);if(nombre.Length==0||apellido.Length==0)throw new ArgumentException("El nombre y apellido deben contener letras válidas.");return nombre[..Math.Min(19,nombre.Length)]+"."+apellido[..Math.Min(20,apellido.Length)];
 }
}
