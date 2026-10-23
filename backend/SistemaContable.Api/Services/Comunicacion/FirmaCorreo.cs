using System.Net;
using MimeKit;
using MimeKit.Utils;
using SistemaContable.Api.Models.Entities;
namespace SistemaContable.Api.Services.Comunicacion;

public static class FirmaCorreo
{
    public static byte[]? Validar(string? texto, string? base64, string? tipo)
    {
        if ((texto?.Length ?? 0) > 3000) throw new ArgumentException("La firma admite hasta 3000 caracteres.");
        if (string.IsNullOrEmpty(base64)) return null;
        if (base64.Length > 700000) throw new ArgumentException("La imagen de firma admite hasta 500 KB.");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(base64); } catch (FormatException) { throw new ArgumentException("La imagen de firma no es vÃ¡lida."); }
        if (bytes.Length > 512000 || bytes.Length < 12) throw new ArgumentException("La imagen de firma debe ser GIF, PNG o JPG de hasta 500 KB.");
        var valida = tipo switch {
            "image/gif" => bytes.AsSpan(0,6).SequenceEqual("GIF87a"u8) || bytes.AsSpan(0,6).SequenceEqual("GIF89a"u8),
            "image/png" => bytes.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),
            "image/jpeg" => bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255,
            _ => false
        };
        if (!valida) throw new ArgumentException("La imagen de firma debe ser GIF, PNG o JPG.");
        return bytes;
    }
    public static void Aplicar(BodyBuilder body, CuentaCorreo cuenta, string mensaje)
    {
        var texto = cuenta.FirmaTexto ?? "";
        var imagen = Validar(texto, cuenta.FirmaImagenBase64, cuenta.FirmaImagenTipo);
        body.TextBody = mensaje + (texto.Length > 0 ? "\n\n" + texto : "");
        if (texto.Length == 0 && imagen == null) return;
        static string Html(string valor) => WebUtility.HtmlEncode(valor).Replace("\r\n", "\n").Replace("\n", "<br>");
        var html = "<div>" + Html(mensaje) + "</div><div style=\"margin-top:20px\">";
        if (texto.Length > 0) html += "<p>" + Html(texto) + "</p>";
        if (imagen != null) {
            var extension = cuenta.FirmaImagenTipo == "image/gif" ? "gif" : cuenta.FirmaImagenTipo == "image/png" ? "png" : "jpg";
            var recurso = body.LinkedResources.Add("firma." + extension, imagen, ContentType.Parse(cuenta.FirmaImagenTipo!));
            recurso.ContentId = MimeUtils.GenerateMessageId();
            html += "<img src=\"cid:" + recurso.ContentId + "\" alt=\"Firma\" style=\"max-width:480px;height:auto\">";
        }
        body.HtmlBody = html + "</div>";
    }
}
